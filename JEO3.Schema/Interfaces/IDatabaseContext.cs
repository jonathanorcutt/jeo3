using JEO3.Providers;

namespace JEO3.Schema
{
    /// <summary>
    /// Provider-agnostic snapshot of normalized database metadata and schema information.
    /// Acts as the primary aggregate root for schema analysis, metadata traversal, query generation, and database comparison.
    /// 
    /// The context provides unified access to all database objects (tables, views, procedures, etc.) and their relationships,
    /// including columns, indexes, constraints, foreign keys, and security principals.
    /// All data is normalized and cross-referenced during construction by <see cref="JEO3.Engine.DatabaseContextFactory"/>.
    /// </summary>
    public interface IDatabaseContext
    {
        /// <summary>
        /// Gets the database provider that was used to retrieve this metadata.
        /// </summary>
        IDatabaseProvider Provider { get; }

        /// <summary>
        /// Gets the root database metadata (name, version, compatibility level, etc.).
        /// </summary>
        IDatabase Database { get; }

        /// <summary>
        /// Gets all schemas (owners/namespaces) in the database.
        /// </summary>
        IReadOnlyList<ISchema> Schemas { get; }

        /// <summary>
        /// Gets all tables in the database (shortcut for flattening Schemas.SelectMany(s => s.Tables)).
        /// </summary>
        IReadOnlyList<ITable> Tables { get; }

        /// <summary>
        /// Gets all columns across all tables (shortcut for flattening all table columns).
        /// </summary>
        IReadOnlyList<IColumn> Columns { get; }

        /// <summary>
        /// Gets all views in the database.
        /// </summary>
        IReadOnlyList<IView> Views { get; }

        /// <summary>
        /// Gets all stored procedures in the database.
        /// </summary>
        IReadOnlyList<IProcedure> Procedures { get; }

        /// <summary>
        /// Gets all functions in the database.
        /// </summary>
        IReadOnlyList<IFunction> Functions { get; }

        /// <summary>
        /// Gets all user-defined types (e.g., SQL Server structured types).
        /// </summary>
        IReadOnlyList<IUserDefinedType> UserDefinedTypes { get; }

        /// <summary>
        /// Gets all foreign key relationships in the database.
        /// </summary>
        IReadOnlyList<IRelation> Relations { get; }

        /// <summary>
        /// Gets all foreign key constraint definitions.
        /// </summary>
        IReadOnlyList<IForeignKey> ForeignKeys { get; }

        /// <summary>
        /// Gets all indexes in the database.
        /// </summary>
        IReadOnlyList<IIndex> Indexes { get; }

        /// <summary>
        /// Gets all column-index memberships (which columns belong to which indexes).
        /// </summary>
        IReadOnlyList<IColumnIndexLink> ColumnIndexLinks { get; }

        /// <summary>
        /// Gets all check constraint definitions.
        /// </summary>
        IReadOnlyList<ICheckConstraint> CheckConstraints { get; }

        /// <summary>
        /// Gets all extended properties/annotations (database metadata annotations).
        /// </summary>
        IReadOnlyList<IExtendedProperty> ExtendedProperties { get; }

        /// <summary>
        /// Gets all table and index statistics (row counts, fragment levels, update tracking).
        /// </summary>
        IReadOnlyList<IStatistic> Statistics { get; }

        /// <summary>
        /// Gets all missing index recommendations from the query optimizer.
        /// </summary>
        IReadOnlyList<IMissingIndex> MissingIndexes { get; }

        /// <summary>
        /// Gets all database principals (users, roles, logins).
        /// </summary>
        IReadOnlyList<IDatabasePrincipal> Principals { get; }

        /// <summary>
        /// Gets all database users.
        /// </summary>
        IReadOnlyList<DatabaseUser> Users { get; }

        /// <summary>
        /// Gets all database roles.
        /// </summary>
        IReadOnlyList<DatabaseRole> Roles { get; }

        /// <summary>
        /// Gets all application roles (SQL Server ApplicationRole type).
        /// </summary>
        IReadOnlyList<ApplicationRole> ApplicationRoles { get; }

        /// <summary>
        /// Gets all triggers in the database.
        /// </summary>
        IReadOnlyList<ITrigger> Triggers { get; }

        /// <summary>
        /// Gets all synonyms in the database.
        /// </summary>
        IReadOnlyList<ISynonym> Synonyms { get; }
    }
}
