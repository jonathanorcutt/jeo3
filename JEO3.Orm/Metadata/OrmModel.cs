using System.Reflection;

namespace JEO3.Orm
{
    /// <summary>
    /// Immutable registry of ORM metadata built from CLR entity types and schema attributes.
    /// Provides a unified metamodel that combines CLR type structure ([JeoTable], [JeoKey], [JeoParent] attributes)
    /// with relational constraints (primary keys, foreign keys, navigations).
    /// 
    /// Constructed once via <see cref="OrmModelBuilder"/> and shared across the application for thread-safe metadata lookups.
    /// The model is used by <see cref="JEO3.Orm.EntityHydrator"/> to instantiate and populate entities from <see cref="System.Data.DataTable"/> rows.
    /// </summary>
    public sealed class OrmModel
    {
        private readonly Dictionary<Type, TableMetadata> _byType;

        /// <summary>
        /// Gets all table metadata in this model, indexed by ordinal of discovery.
        /// </summary>
        public IReadOnlyList<TableMetadata> Tables { get; }

        /// <summary>
        /// Gets all relation metadata (foreign key relationships) in this model.
        /// </summary>
        public IReadOnlyList<RelationMetadata> Relations { get; }

        /// <summary>
        /// Initializes a new ORM model with sets of table and relation metadata.
        /// </summary>
        /// <param name="tables">The set of table metadata to register</param>
        /// <param name="relations">The set of relation metadata to register</param>
        internal OrmModel(IReadOnlyList<TableMetadata> tables, IReadOnlyList<RelationMetadata> relations)
        {
            Tables = tables; Relations = relations; _byType = tables.ToDictionary(t => t.ClrType);
        }

        /// <summary>
        /// Creates an ORM model from seed entity types and all transitively referenced entity types.
        /// Performs breadth-first discovery starting from roots and following navigation properties.
        /// </summary>
        /// <param name="roots">The root entity types to start discovery from</param>
        /// <returns>An <see cref="OrmModel"/> containing all discovered entity types and their relationships</returns>
        public static OrmModel FromTypes(params Type[] roots) => new OrmModelBuilder().Build(roots);

        /// <summary>
        /// Creates an ORM model from a context type, discovering all entity types exposed as collection properties.
        /// </summary>
        /// <param name="contextType">A context type whose properties expose entity collections</param>
        /// <returns>An <see cref="OrmModel"/> containing all discovered entity types and their relationships</returns>
        public static OrmModel FromContext(Type contextType) => new OrmModelBuilder().Build(new[] { contextType });

        /// <summary>
        /// Creates an ORM model from all entity types in an assembly.
        /// </summary>
        /// <param name="assembly">The assembly to scan for entity types</param>
        /// <returns>An <see cref="OrmModel"/> containing all entity types found in the assembly</returns>
        public static OrmModel FromAssembly(Assembly assembly) => new OrmModelBuilder().Build(assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && AttributeReader.IsEntity(t)));

        /// <summary>
        /// Attempts to retrieve table metadata for a CLR type.
        /// </summary>
        /// <param name="type">The CLR type to lookup</param>
        /// <param name="table">The table metadata if found</param>
        /// <returns>True if the type is registered in this model; otherwise false</returns>
        public bool TryGetTable(Type type, out TableMetadata table) => _byType.TryGetValue(type, out table!);

        /// <summary>
        /// Retrieves table metadata for a CLR type.
        /// </summary>
        /// <param name="type">The CLR type to lookup</param>
        /// <returns>The table metadata associated with the type</returns>
        /// <exception cref="InvalidOperationException">Thrown if the type is not registered (requires [JeoTable] and reachability from model roots)</exception>
        public TableMetadata GetTable(Type type) => _byType.TryGetValue(type, out var t) ? t : throw new InvalidOperationException($"{type.Name} is not part of this model (needs [JeoTable] and must be reachable from the roots the model was built from).");

        /// <summary>
        /// Retrieves table metadata for a generic CLR type parameter.
        /// </summary>
        /// <typeparam name="T">The CLR type to lookup</typeparam>
        /// <returns>The table metadata associated with the type</returns>
        public TableMetadata GetTable<T>() => GetTable(typeof(T));

        /// <summary>
        /// Finds table metadata by schema name and table name (case-insensitive).
        /// </summary>
        /// <param name="schema">The schema name</param>
        /// <param name="name">The table name</param>
        /// <returns>The table metadata if found; otherwise null</returns>
        public TableMetadata? FindTable(string schema, string name) => Tables.FirstOrDefault(t => string.Equals(t.Schema, schema, StringComparison.OrdinalIgnoreCase) && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
