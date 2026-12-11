using System.Data;

namespace JEO3.Orm
{
    /// <summary>
    /// Per-load identity map keyed by table and primary-key value. Exists so cycles and shared
    /// parents resolve to a single object instance during hydration; discarded when the load
    /// completes, so there is no long-lived tracking.
    /// </summary>
    internal sealed class HydrationScope
    {
        private readonly Dictionary<TableMetadata, Dictionary<EntityKey, object>> _maps = new();
        internal int Count { get; private set; }
        internal int MaxEntities { get; }
        internal HydrationScope(int maxEntities) => MaxEntities = maxEntities;

        internal bool TryGet(TableMetadata table, EntityKey key, out object entity)
        {
            if (_maps.TryGetValue(table, out var map) && map.TryGetValue(key, out entity!)) return true;
            entity = null!; return false;
        }

        internal bool Contains(TableMetadata table, EntityKey key) => TryGet(table, key, out _);

        internal void Add(TableMetadata table, EntityKey key, object entity)
        {
            if (!_maps.TryGetValue(table, out var map)) _maps[table] = map = new();
            map[key] = entity;
            if (++Count > MaxEntities) throw new InvalidOperationException($"Load aborted: more than {MaxEntities} entities were reached. Lower MaxDepth, restrict the traversal direction/Include filter, or raise LoadOptions.MaxEntities.");
        }
    }

    /// <summary>
    /// Materializes entity objects from <see cref="DataTable"/> rows using <see cref="OrmModel"/>
    /// metadata: maps columns by name, converts values via <see cref="ValueConverter"/>, and
    /// deduplicates rows through the <see cref="HydrationScope"/> identity map.
    /// </summary>
    internal static class EntityHydrator
    {
        /// <summary>
        /// Hydrates rows of <paramref name="table"/> into entity instances. Rows whose primary key
        /// already exists in <paramref name="scope"/> return the existing instance marked
        /// <c>IsNew = false</c>; new rows are constructed and populated.
        /// </summary>
        internal static List<(object Entity, bool IsNew)> Hydrate(DataTable dt, TableMetadata table, HydrationScope scope)
        {
            var cols = table.Columns; var ordinals = new int[cols.Count];
            for (int i = 0; i < cols.Count; i++) ordinals[i] = dt.Columns.IndexOf(cols[i].ColumnName) is var o and >= 0 ? o : throw new InvalidOperationException($"Result for {table} has no column '{cols[i].ColumnName}'.");

            var pk = table.PrimaryKey; var result = new List<(object, bool)>(dt.Rows.Count); var keyValues = new object?[pk.Count];
            foreach (DataRow row in dt.Rows)
            {
                for (int k = 0; k < pk.Count; k++) keyValues[k] = row[ordinals[pk[k].Index]];
                var key = EntityKey.From(keyValues) ?? throw new InvalidOperationException($"A row of {table} has a NULL primary key.");
                if (scope.TryGet(table, key, out var existing)) { result.Add((existing, false)); continue; }

                var entity = table.Factory();
                for (int i = 0; i < cols.Count; i++)
                {
                    var raw = row[ordinals[i]];
                    if (raw is DBNull) continue;
                    cols[i].Setter(entity, ValueConverter.Convert(raw, cols[i], table));
                }
                scope.Add(table, key, entity); result.Add((entity, true));
            }
            return result;
        }
    }
}
