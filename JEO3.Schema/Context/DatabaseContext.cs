using JEO3.Providers;

namespace JEO3.Schema
{
    /// <summary>
    /// Concrete, immutable implementation of <see cref="IDatabaseContext"/>.
    /// Holds normalized, provider-agnostic database metadata as nested read-only collections.
    /// Constructed exclusively by <see cref="JEO3.Engine.DatabaseContextFactory"/> after transformation of provider-specific flat metadata.
    /// 
    /// Properties are init-only to ensure immutability after construction.
    /// All collections are read-only, ensuring thread-safe access to metadata snapshots.
    /// </summary>
    public sealed class DatabaseContext : IDatabaseContext
    {
        /// <summary>
        /// Gets the database provider that was used to retrieve this metadata snapshot.
        /// </summary>
        public IDatabaseProvider Provider { get; internal init; }

        /// <summary>
        /// Gets the root database metadata (name, version, compatibility level).
        /// </summary>
        public IDatabase Database { get; internal init; }

        /// <summary>
        /// Gets all schemas in the database.
        /// </summary>
        public IReadOnlyList<ISchema> Schemas { get; internal init; } = Array.Empty<ISchema>();

        /// <summary>
        /// Gets all tables across all schemas (convenience shortcut).
        /// </summary>
        public IReadOnlyList<ITable> Tables => Schemas.SelectMany(v => v.Tables).ToList();

        /// <summary>
        /// Gets all columns from all tables (convenience shortcut).
        /// </summary>
        public IReadOnlyList<IColumn> Columns { get; internal init; } = Array.Empty<IColumn>();

        /// <summary>
        /// Gets all views across all schemas (convenience shortcut).
        /// </summary>
        public IReadOnlyList<IView> Views => Database.Schemas.SelectMany(v => v.Views).ToList();

        /// <summary>
        /// Gets all stored procedures across all schemas (convenience shortcut).
        /// </summary>
        public IReadOnlyList<IProcedure> Procedures => Database.Schemas.SelectMany(v => v.Procedures).ToList();

        /// <summary>
        /// Gets all functions across all schemas (convenience shortcut).
        /// </summary>
        public IReadOnlyList<IFunction> Functions => Database.Schemas.SelectMany(v => v.Functions).ToList();

        /// <summary>
        /// Gets all user-defined types.
        /// </summary>
        public IReadOnlyList<IUserDefinedType> UserDefinedTypes { get; internal init; } = Array.Empty<IUserDefinedType>();

        /// <summary>
        /// Gets all foreign key relationships in the database.
        /// </summary>
        public IReadOnlyList<IRelation> Relations { get; internal init; } = Array.Empty<IRelation>();

        /// <summary>
        /// Gets all foreign key constraint definitions.
        /// </summary>
        public IReadOnlyList<IForeignKey> ForeignKeys { get; internal init; } = Array.Empty<IForeignKey>();

        /// <summary>
        /// Gets all indexes.
        /// </summary>
        public IReadOnlyList<IIndex> Indexes { get; internal init; } = Array.Empty<IIndex>();

        /// <summary>
        /// Gets all column-index memberships.
        /// </summary>
        public IReadOnlyList<IColumnIndexLink> ColumnIndexLinks { get; internal init; } = Array.Empty<IColumnIndexLink>();

        /// <summary>
        /// Gets all check constraint definitions.
        /// </summary>
        public IReadOnlyList<ICheckConstraint> CheckConstraints { get; internal init; } = Array.Empty<ICheckConstraint>();

        /// <summary>
        /// Gets all extended properties.
        /// </summary>
        public IReadOnlyList<IExtendedProperty> ExtendedProperties { get; internal init; } = Array.Empty<IExtendedProperty>();

        /// <summary>
        /// Gets all statistics.
        /// </summary>
        public IReadOnlyList<IStatistic> Statistics { get; internal init; } = Array.Empty<IStatistic>();

        /// <summary>
        /// Gets all missing index recommendations.
        /// </summary>
        public IReadOnlyList<IMissingIndex> MissingIndexes { get; internal init; } = Array.Empty<IMissingIndex>();

        /// <summary>
        /// Gets all triggers.
        /// </summary>
        public IReadOnlyList<ITrigger> Triggers { get; internal init; } = Array.Empty<ITrigger>();

        /// <summary>
        /// Gets all synonyms.
        /// </summary>
        public IReadOnlyList<ISynonym> Synonyms { get; internal init; } = Array.Empty<ISynonym>();

        /// <summary>
        /// Gets all database object permissions.
        /// </summary>
        public IReadOnlyList<IPrincipalPermission> Permissions { get; internal init; } = Array.Empty<IPrincipalPermission>();

        /// <summary>
        /// Gets all database principals.
        /// </summary>
        public IReadOnlyList<IDatabasePrincipal> Principals { get; internal init; } = Array.Empty<IDatabasePrincipal>();

        /// <summary>
        /// Gets all database users.
        /// </summary>
        public IReadOnlyList<DatabaseUser> Users { get; internal init; } = Array.Empty<DatabaseUser>();

        /// <summary>
        /// Gets all database roles.
        /// </summary>
        public IReadOnlyList<DatabaseRole> Roles { get; internal init; } = Array.Empty<DatabaseRole>();

        /// <summary>
        /// Gets all application roles.
        /// </summary>
        public IReadOnlyList<ApplicationRole> ApplicationRoles { get; internal init; } = Array.Empty<ApplicationRole>();
    }
}