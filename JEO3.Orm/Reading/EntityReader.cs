using System.Collections.Concurrent;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using JEO3.Providers;

namespace JEO3.Orm
{
    // Read-only retrieval + hydration of an entity graph to N depth. Per call: query the requested rows, then walk outwards one level at a time, issuing one batched
    // "WHERE key IN (...)" query per relation per level (never per entity), sharing instances through a per-call identity map. Nothing is tracked afterwards.
    public sealed class EntityReader
    {
        private readonly IDatabaseProvider _provider;
        private readonly OrmModel _model;
        private readonly OrmOptions _options;
        private readonly SqlDialect _dialect;
        private readonly ConcurrentDictionary<TableMetadata, string> _selectLists = new();

        public EntityReader(IDatabaseProvider provider, OrmModel model, OrmOptions? options = null)
        {
            _provider = provider; _model = model; _options = options ?? new OrmOptions();
            _dialect = _options.Dialect ?? SqlDialect.For(provider.Connection.ProviderType);
        }

        #region Public API
        public async Task<IReadOnlyList<T>> GetAll<T>(LoadOptions? options = null) where T : class
        {
            var table = _model.GetTable<T>();
            return Cast<T>(await Load(table, new[] { await Query(table, null) }, options ?? new()));
        }

        public async Task<T?> GetById<T, K>(K id, LoadOptions? options = null) where T : class
            => (await GetByIds<T, K>(new[] { id }, options)).FirstOrDefault();

        public async Task<IReadOnlyList<T>> GetByIds<T, K>(IEnumerable<K> ids, LoadOptions? options = null) where T : class
        {
            var table = _model.GetTable<T>();
            if (table.PrimaryKey.Count != 1) throw new InvalidOperationException($"{table.ClrType.Name} has a composite primary key; use GetByCompositeKey.");
            var keys = ids.Select(i => new object?[] { i }).ToList();
            return keys.Count == 0 ? Array.Empty<T>() : Cast<T>(await Load(table, await QueryByKeys(table, table.PrimaryKey, keys), options ?? new()));
        }

        // Existing convention from JEO3.Providers.Extensions: pass an entity whose primary key properties are filled in
        public async Task<T?> GetByCompositeKey<T>(T criteria, LoadOptions? options = null) where T : class
        {
            var table = _model.GetTable<T>();
            var keys = new List<object?[]> { table.PrimaryKey.Select(c => c.Getter(criteria)).ToArray() };
            return Cast<T>(await Load(table, await QueryByKeys(table, table.PrimaryKey, keys), options ?? new())).FirstOrDefault();
        }

        public Task<IReadOnlyList<T>> GetByForeignKey<T, TValue>(Expression<Func<T, TValue>> fk, TValue value, LoadOptions? options = null) where T : class
            => GetByForeignKeys(fk, new[] { value }, options);

        public async Task<IReadOnlyList<T>> GetByForeignKeys<T, TValue>(Expression<Func<T, TValue>> fk, IEnumerable<TValue> values, LoadOptions? options = null) where T : class
        {
            var table = _model.GetTable<T>(); var column = ColumnFor(table, fk);
            var keys = values.Select(v => new object?[] { v }).ToList();
            if (keys.Any(k => k[0] is null)) throw new ArgumentException("NULL is not a valid foreign key value to look up.", nameof(values));
            return keys.Count == 0 ? Array.Empty<T>() : Cast<T>(await Load(table, await QueryByKeys(table, new[] { column }, keys), options ?? new()));
        }
        #endregion

        #region Graph loading
        private async Task<List<object>> Load(TableMetadata table, IEnumerable<DataTable> rootTables, LoadOptions options)
        {
            var scope = new HydrationScope(options.MaxEntities); var rows = new List<(object Entity, bool IsNew)>();
            foreach (var dt in rootTables) rows.AddRange(EntityHydrator.Hydrate(dt, table, scope));

            var roots = rows.Select(r => r.Entity).Distinct(ReferenceEqualityComparer.Instance).ToList();
            var frontier = new Dictionary<TableMetadata, List<object>> { [table] = roots };

            // Each entity is expanded once, at the shallowest depth it was reached
            for (int depth = 0; depth < options.MaxDepth && frontier.Count > 0; depth++)
            {
                var next = new Dictionary<TableMetadata, List<object>>();
                foreach (var (t, entities) in frontier)
                {
                    foreach (var rel in t.ParentRelations) if (rel.ParentSetter != null && options.Allows(rel, OrmTraversal.Parents)) await LoadParents(rel, entities, scope, next);
                    foreach (var rel in t.ChildRelations) if (rel.ChildrenAssigner != null && options.Allows(rel, OrmTraversal.Children)) await LoadChildren(rel, entities, scope, next);
                }
                frontier = next;
            }
            return roots;
        }

        // entities are children: fetch the parents they point at that are not loaded yet, then assign the reference
        private async Task LoadParents(RelationMetadata rel, List<object> entities, HydrationScope scope, Dictionary<TableMetadata, List<object>> next)
        {
            var wanted = new Dictionary<EntityKey, object?[]>(); var owners = new List<(object Entity, EntityKey Key)>(entities.Count);
            foreach (var e in entities)
            {
                var raw = Values(e, rel.ChildKeyColumns); var key = EntityKey.From(raw);
                if (key == null) continue;
                owners.Add((e, key));
                if (!scope.Contains(rel.Parent, key)) wanted.TryAdd(key, raw);
            }

            if (wanted.Count > 0) await Fetch(rel.Parent, rel.ParentKeyColumns, wanted.Values.ToList(), scope, next);
            foreach (var (e, key) in owners) if (scope.TryGet(rel.Parent, key, out var parent)) rel.ParentSetter!(e, parent);
        }

        // entities are parents: fetch all their children in one batched query per chunk, group by FK, assign the collections
        private async Task LoadChildren(RelationMetadata rel, List<object> entities, HydrationScope scope, Dictionary<TableMetadata, List<object>> next)
        {
            var wanted = new Dictionary<EntityKey, object?[]>(); var owners = new List<(object Entity, EntityKey Key)>(entities.Count);
            foreach (var e in entities)
            {
                var raw = Values(e, rel.ParentKeyColumns); var key = EntityKey.From(raw);
                if (key == null) continue;
                owners.Add((e, key)); wanted.TryAdd(key, raw);
            }
            if (owners.Count == 0) return;

            var children = await Fetch(rel.Child, rel.ChildKeyColumns, wanted.Values.ToList(), scope, next);
            var groups = new Dictionary<EntityKey, List<object>>();
            foreach (var child in children)
            {
                var key = EntityKey.From(Values(child, rel.ChildKeyColumns));
                if (key == null) continue;
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new();
                list.Add(child);
            }

            var empty = new List<object>();
            foreach (var (parent, key) in owners)
            {
                var list = groups.GetValueOrDefault(key) ?? empty;
                rel.ChildrenAssigner!.Assign(parent, list);
                // The parent is known for free, so give each child its back-reference without another query
                if (rel.ParentSetter != null) foreach (var child in list) if (rel.ParentGetter!(child) is null) rel.ParentSetter(child, parent);
            }
        }

        // Runs the keyed query, hydrates into the scope, queues genuinely new entities for expansion, returns every row's entity (new or already loaded)
        private async Task<List<object>> Fetch(TableMetadata table, IReadOnlyList<ColumnMetadata> keyColumns, List<object?[]> keys, HydrationScope scope, Dictionary<TableMetadata, List<object>> next)
        {
            var all = new List<object>();
            foreach (var dt in await QueryByKeys(table, keyColumns, keys))
                foreach (var (entity, isNew) in EntityHydrator.Hydrate(dt, table, scope))
                {
                    all.Add(entity);
                    if (!isNew) continue;
                    if (!next.TryGetValue(table, out var list)) next[table] = list = new();
                    list.Add(entity);
                }
            return all;
        }
        #endregion

        #region SQL
        private async Task<DataTable> Query(TableMetadata table, string? where)
        {
            var sql = $"SELECT {SelectList(table)} FROM {_dialect.FullTableName(table, _options.SchemaOverride)}{(where == null ? string.Empty : " WHERE " + where)}";
            return await _provider.GetDataTable(sql);
        }

        private async Task<List<DataTable>> QueryByKeys(TableMetadata table, IReadOnlyList<ColumnMetadata> keyColumns, IReadOnlyList<object?[]> keys)
        {
            var results = new List<DataTable>(); bool single = keyColumns.Count == 1;
            foreach (var chunk in keys.Chunk(single ? _dialect.MaxInListSize : _dialect.MaxCompositeKeysPerQuery))
            {
                var where = single
                    ? $"{_dialect.QuoteIdentifier(keyColumns[0].ColumnName)} IN ({string.Join(", ", chunk.Select(k => _dialect.Literal(k[0])))})"
                    : string.Join(" OR ", chunk.Select(k => "(" + string.Join(" AND ", keyColumns.Select((c, i) => $"{_dialect.QuoteIdentifier(c.ColumnName)} = {_dialect.Literal(k[i])}")) + ")"));
                results.Add(await Query(table, where));
            }
            return results;
        }

        private string SelectList(TableMetadata table) => _selectLists.GetOrAdd(table, t => string.Join(", ", t.Columns.Select(c => _dialect.QuoteIdentifier(c.ColumnName))));
        #endregion

        #region Helpers
        private static object?[] Values(object entity, IReadOnlyList<ColumnMetadata> columns)
        {
            var values = new object?[columns.Count];
            for (int i = 0; i < values.Length; i++) values[i] = columns[i].Getter(entity);
            return values;
        }

        private static ColumnMetadata ColumnFor<T, TValue>(TableMetadata table, Expression<Func<T, TValue>> selector)
        {
            var body = selector.Body is UnaryExpression u ? u.Operand : selector.Body;
            if (body is not MemberExpression { Member: PropertyInfo prop }) throw new ArgumentException("Selector must point directly at a property.", nameof(selector));
            return table.FindColumnByProperty(prop.Name) ?? throw new ArgumentException($"{prop.Name} is not a mapped column of {table.ClrType.Name}.", nameof(selector));
        }

        private static IReadOnlyList<T> Cast<T>(List<object> entities) => entities.Cast<T>().ToList();
        #endregion
    }

    public static class OrmProviderExtensions
    {
        public static EntityReader Orm(this IDatabaseProvider provider, OrmModel model, OrmOptions? options = null) => new(provider, model, options);
    }
}
