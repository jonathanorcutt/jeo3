using System.Reflection;

namespace JEO3.Orm
{
    // Table + column + relation metadata for a set of entity types: CLR relation discovery (what JEO3.Clr's GraphMetadataScanner does) merged with the per-column
    // scanning of JEO3.Providers.Extensions' EntityScanner. Immutable once built, so build it once and share it.
    public sealed class OrmModel
    {
        private readonly Dictionary<Type, TableMetadata> _byType;
        public IReadOnlyList<TableMetadata> Tables { get; }
        public IReadOnlyList<RelationMetadata> Relations { get; }

        internal OrmModel(IReadOnlyList<TableMetadata> tables, IReadOnlyList<RelationMetadata> relations)
        {
            Tables = tables; Relations = relations; _byType = tables.ToDictionary(t => t.ClrType);
        }

        // Roots may be entity types or a context type whose properties expose entities (ICollection<T>); every reachable entity type is discovered breadth-first
        public static OrmModel FromTypes(params Type[] roots) => new OrmModelBuilder().Build(roots);
        public static OrmModel FromContext(Type contextType) => new OrmModelBuilder().Build(new[] { contextType });
        public static OrmModel FromAssembly(Assembly assembly) => new OrmModelBuilder().Build(assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && AttributeReader.IsEntity(t)));

        public bool TryGetTable(Type type, out TableMetadata table) => _byType.TryGetValue(type, out table!);
        public TableMetadata GetTable(Type type) => _byType.TryGetValue(type, out var t) ? t : throw new InvalidOperationException($"{type.Name} is not part of this model (needs [JeoTable] and must be reachable from the roots the model was built from).");
        public TableMetadata GetTable<T>() => GetTable(typeof(T));
        public TableMetadata? FindTable(string schema, string name) => Tables.FirstOrDefault(t => string.Equals(t.Schema, schema, StringComparison.OrdinalIgnoreCase) && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
