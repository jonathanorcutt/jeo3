using System.Reflection;
using JEO3.Core;

namespace JEO3.Orm
{
    /// <summary>
    /// Builds an <see cref="OrmModel"/> from CLR entity types annotated with JEO3 ORM attributes
    /// (<c>[JeoTable]</c>, <c>[JeoKey]</c>, <c>[JeoParent]</c>). Performs breadth-first type
    /// discovery, column extraction, and foreign-key resolution from navigation properties.
    /// Internal — models are created via <see cref="OrmModel.FromTypes"/> and friends.
    /// </summary>
    internal sealed class OrmModelBuilder
    {
        private sealed record PendingNav(TableMetadata Owner, PropertyInfo Property, Type Target);

        private readonly NullabilityInfoContext _nullability = new();
        private readonly Dictionary<Type, TableMetadata> _tables = new();
        private readonly List<PendingNav> _references = new();
        private readonly List<PendingNav> _collections = new();
        private readonly List<RelationMetadata> _relations = new();

        /// <summary>
        /// Discovers all entity types reachable from <paramref name="seeds"/>, builds table and
        /// column metadata, resolves foreign keys, and returns the completed <see cref="OrmModel"/>.
        /// </summary>
        internal OrmModel Build(IEnumerable<Type> seeds)
        {
            foreach (var type in Discover(seeds)) _tables[type] = BuildTable(type, _tables.Count + 1);
            foreach (var r in _references) BuildReferenceRelation(r);
            foreach (var c in _collections) BindCollection(c);

            foreach (var rel in _relations) { rel.Child.AddParentRelation(rel); rel.Parent.AddChildRelation(rel); }
            return new OrmModel(_tables.Values.ToList(), _relations);
        }

        #region Discovery
        // Breadth-first so ordinals follow shallowest discovery, like the CLR scanner. Non-entity roots (a context type) are walked once but never become tables.
        private static List<Type> Discover(IEnumerable<Type> seeds)
        {
            var queue = new Queue<Type>(seeds); var seen = new HashSet<Type>(); var entities = new List<Type>();
            while (queue.Count > 0)
            {
                var type = queue.Dequeue();
                if (!seen.Add(type)) continue;
                if (AttributeReader.IsEntity(type)) entities.Add(type);
                foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    var (target, _) = Unwrap(p.PropertyType);
                    if (AttributeReader.IsEntity(target) && !seen.Contains(target)) queue.Enqueue(target);
                }
            }
            return entities;
        }

        // Collection of T / T[] -> (T, true); Nullable<T> -> (T, false)
        private static (Type Target, bool IsCollection) Unwrap(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(string) || type == typeof(byte[])) return (type, false);
            if (type.IsArray) return (type.GetElementType()!, true);
            var enumerable = new[] { type }.Concat(type.GetInterfaces()).FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
            return enumerable != null ? (enumerable.GetGenericArguments()[0], true) : (type, false);
        }
        #endregion

        #region Tables and columns
        private TableMetadata BuildTable(Type type, int ordinal)
        {
            var info = AttributeReader.ReadTable(type)!;
            var columns = new List<ColumnMetadata>(); var navs = new List<(PropertyInfo P, Type Target, bool IsCollection)>();

            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0 || p.GetMethod == null || AttributeReader.IsNotMapped(p)) continue;
                var (target, isCollection) = Unwrap(p.PropertyType);
                if (AttributeReader.IsEntity(target)) { navs.Add((p, target, isCollection)); continue; }
                if (isCollection || p.SetMethod == null) continue; // collection of non-entities, or a computed/read-only property: not hydratable
                columns.Add(BuildColumn(p, columns.Count));
            }

            if (!columns.Any(c => c.IsPrimaryKey)) throw new InvalidOperationException($"Type {type.Name} must define at least one Primary Key ([JeoKey(IsPrimaryKey = true)]).");
            var table = new TableMetadata(type, info.Schema, string.IsNullOrWhiteSpace(info.Name) ? type.Name : info.Name!, ordinal, columns);
            foreach (var n in navs) (n.IsCollection ? _collections : _references).Add(new PendingNav(table, n.P, n.Target));
            return table;
        }

        private ColumnMetadata BuildColumn(PropertyInfo p, int index)
        {
            var key = AttributeReader.ReadKey(p); var underlying = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
            bool nullable = Nullable.GetUnderlyingType(p.PropertyType) != null || (!p.PropertyType.IsValueType && _nullability.Create(p).ReadState != NullabilityState.NotNull);
            return new ColumnMetadata
            {
                PropertyName = p.Name, ColumnName = string.IsNullOrWhiteSpace(key?.Name) ? p.Name : key!.Name!, ClrType = p.PropertyType, UnderlyingType = underlying, Property = p, Index = index,
                IsNullable = nullable, IsPrimaryKey = key?.IsPrimaryKey ?? false, IsForeignKey = key?.IsForeignKey ?? false, IsDbGenerated = key?.IsDbGenerated ?? false,
                SqlType = TryMapSqlType(underlying), Getter = Accessors.Getter(p), Setter = Accessors.Setter(p)
            };
        }

        private static System.Data.SqlDbType? TryMapSqlType(Type type)
        {
            try { return SQLTypeMapper.ToSqlDbType(type); } catch (ArgumentException) { return null; }
        }
        #endregion

        #region Relations
        // A reference navigation ([JeoParent]) on the child names the parent table; the FK columns are resolved from the child's JeoKey(IsForeignKey) columns
        private void BuildReferenceRelation(PendingNav nav)
        {
            var child = nav.Owner; var parent = _tables[nav.Target];
            var fk = ResolveForeignKey(child, parent, nav.Property.Name, AttributeReader.ReadParentForeignKey(nav.Property), nav.Property);
            var rel = NewRelation(parent, child, fk, nav.Property.Name);
            rel.BindParent(nav.Property);
        }

        // A collection navigation on the parent pairs with the reference-edge between the same two tables that has no collection yet. Name affinity decides between several
        // edges (BillTo/ShipTo), then declaration order. If the child has no reference navigation at all the FK is resolved from its FK columns instead.
        private void BindCollection(PendingNav nav)
        {
            var parent = nav.Owner; var child = _tables[nav.Target];
            var open = _relations.Where(r => r.Parent == parent && r.Child == child && r.ChildrenProperty == null).ToList();
            RelationMetadata? rel = null;

            if (open.Count == 1) rel = open[0];
            else if (open.Count > 1) rel = open.OrderByDescending(r => NameAffinity(nav.Property.Name, r.ParentProperty?.Name)).ThenBy(r => r.ParentProperty?.MetadataToken ?? int.MaxValue).First();
            else
            {
                var taken = _relations.Where(r => r.Parent == parent && r.Child == child).SelectMany(r => r.ChildKeyColumns).ToHashSet();
                rel = NewRelation(parent, child, ResolveForeignKey(child, parent, parent.ClrType.Name, null, nav.Property, taken), nav.Property.Name);
            }
            rel.BindChildren(nav.Property, nav.Target);
        }

        private RelationMetadata NewRelation(TableMetadata parent, TableMetadata child, IReadOnlyList<ColumnMetadata> fk, string navName)
        {
            var rel = new RelationMetadata { UniqueName = $"{parent.ClrType.Name}_{navName}_{child.ClrType.Name}", Parent = parent, Child = child, ParentKeyColumns = parent.PrimaryKey, ChildKeyColumns = fk };
            _relations.Add(rel);
            return rel;
        }

        private static int NameAffinity(string collectionName, string? refName) => refName != null && collectionName.Contains(refName, StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        // Attributes only say "this column is a foreign key", not to what. Candidates are the child's FK columns whose type fits the parent's PK column; the best name match
        // wins (Product -> ProductID, BillToAddress -> BillToAddressID), and anything still ambiguous is an error rather than a guess.
        private static IReadOnlyList<ColumnMetadata> ResolveForeignKey(TableMetadata child, TableMetadata parent, string navName, string? explicitFk, PropertyInfo source, ISet<ColumnMetadata>? exclude = null)
        {
            var pks = parent.PrimaryKey;
            if (!string.IsNullOrWhiteSpace(explicitFk))
            {
                var named = explicitFk.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => child.FindColumnByProperty(n) ?? child.FindColumn(n) ?? throw new InvalidOperationException($"[JeoParent(ForeignKey = \"{explicitFk}\")] on {child.ClrType.Name}.{source.Name}: no column '{n}'.")).ToList();
                return named.Count == pks.Count ? named : throw new InvalidOperationException($"{child.ClrType.Name}.{source.Name}: ForeignKey lists {named.Count} column(s) but {parent.ClrType.Name} has {pks.Count} primary key column(s).");
            }

            var pool = child.ForeignKeyColumns.Where(c => exclude == null || !exclude.Contains(c)).ToList(); var chosen = new List<ColumnMetadata>();
            foreach (var pk in pks)
            {
                var scored = pool.Select(c => (Column: c, Score: Score(c, pk, navName))).Where(s => s.Score >= 0).OrderByDescending(s => s.Score).ToList();
                if (scored.Count == 0 || (scored.Count > 1 && scored[0].Score == scored[1].Score))
                    throw new InvalidOperationException($"Cannot tell which foreign key links {child.ClrType.Name} to {parent.ClrType.Name} for '{source.DeclaringType!.Name}.{source.Name}' (parent key {pk.PropertyName}). Name the FK column after the navigation property (e.g. {navName}{pk.PropertyName}) or put [JeoParent(ForeignKey = \"...\")] on the property.");
                chosen.Add(scored[0].Column); pool.Remove(scored[0].Column);
            }
            return chosen;
        }

        private static int Score(ColumnMetadata fk, ColumnMetadata pk, string nav)
        {
            if (Kind(fk.UnderlyingType) != Kind(pk.UnderlyingType)) return -1;
            var f = fk.PropertyName; bool Is(string other) => f.Equals(other, StringComparison.OrdinalIgnoreCase);
            if (Is(nav + pk.PropertyName)) return 100;
            if (Is(nav + "ID") || Is(nav + "Key")) return 95;
            if (Is(pk.PropertyName)) return 90;
            if (nav.Length > 0 && f.StartsWith(nav, StringComparison.OrdinalIgnoreCase)) return 60;
            if (f.EndsWith(pk.PropertyName, StringComparison.OrdinalIgnoreCase)) return 30;
            return 1;
        }

        private static Type Kind(Type t) => t == typeof(sbyte) || t == typeof(byte) || t == typeof(short) || t == typeof(ushort) || t == typeof(int) || t == typeof(uint) || t == typeof(long) ? typeof(long) : t;
        #endregion
    }
}
