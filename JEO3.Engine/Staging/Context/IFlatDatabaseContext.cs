using JEO3.Engine.Entities;
using JEO3.Engine.Models;
using JEO3.Schema;

namespace JEO3.Engine
{
    /// <summary>
    /// Container for raw, provider-specific metadata DTOs retrieved from the database via schema queries.
    /// This is the "flat" layer: unstructured, provider-optimized collections of metadata entities
    /// that have been retrieved directly from provider-specific schema queries but not yet normalized.
    /// The flat layer is consumed and transformed by <see cref="DatabaseContextFactory"/> into the normalized <see cref="DatabaseContext"/> domain model.
    /// </summary>
    public interface IFlatDatabaseContext
    {
        /// <summary>
        /// Gets the connection string used to retrieve this metadata.
        /// </summary>
        string? ConnectionString { get; }

        /// <summary>
        /// Gets the database name for which this context was populated.
        /// </summary>
        string? DatabaseName { get; }

        /// <summary>
        /// Gets the ADO.NET provider name (e.g., "System.Data.SqlClient").
        /// </summary>
        string? ProviderName { get; }

        /// <summary>
        /// Gets the collection of database metadata.
        /// </summary>
        IReadOnlyList<Database> Databases { get; }

        /// <summary>
        /// Gets the collection of schema/owner definitions.
        /// </summary>
        IReadOnlyList<JEO3.Schema.Schema> Schemas { get; }

        /// <summary>
        /// Gets the collection of table definition metadata.
        /// </summary>
        IReadOnlyList<Table> Tables { get; }

        /// <summary>
        /// Gets the collection of column metadata (including type, nullability, constraints).
        /// </summary>
        IReadOnlyList<Column> Columns { get; }

        /// <summary>
        /// Gets the collection of view definitions.
        /// </summary>
        IReadOnlyList<FlatView> Views { get; }

        /// <summary>
        /// Gets the collection of stored procedure definitions.
        /// </summary>
        IReadOnlyList<FlatStoredProcedure> Procedures { get; }

        /// <summary>
        /// Gets the collection of function definitions.
        /// </summary>
        IReadOnlyList<FlatFunction> Functions { get; }

        /// <summary>
        /// Gets the collection of user-defined type definitions.
        /// </summary>
        IReadOnlyList<FlatUserDefinedType> UserDefinedTypes { get; }

        /// <summary>
        /// Gets the collection of foreign key relationships between tables.
        /// </summary>
        IReadOnlyList<FlatRelation> Relations { get; }

        /// <summary>
        /// Gets the collection of foreign key constraint definitions.
        /// </summary>
        IReadOnlyList<ForeignKey> ForeignKeys { get; }

        /// <summary>
        /// Gets the collection of index definitions.
        /// </summary>
        IReadOnlyList<FlatIndex> Indexes { get; }

        /// <summary>
        /// Gets the collection of column-index associations (which columns are included in which indexes).
        /// </summary>
        IReadOnlyList<ColumnIndexLink> ColumnIndexLinks { get; }

        /// <summary>
        /// Gets the collection of check constraint definitions.
        /// </summary>
        IReadOnlyList<CheckConstraint> CheckConstraints { get; }

        /// <summary>
        /// Gets the collection of extended properties/annotations (metadata about metadata).
        /// </summary>
        IReadOnlyList<ExtendedProperty> ExtendedProperties { get; }

        /// <summary>
        /// Gets the collection of index and table statistics.
        /// </summary>
        IReadOnlyList<Statistic> Statistics { get; }

        /// <summary>
        /// Gets the collection of missing index recommendations and analysis.
        /// </summary>
        IReadOnlyList<MissingIndex> MissingIndexes { get; }

        /// <summary>
        /// Gets the collection of trigger definitions.
        /// </summary>
        IReadOnlyList<Trigger> Triggers { get; }

        /// <summary>
        /// Gets the collection of synonym definitions.
        /// </summary>
        IReadOnlyList<Synonym> Synonyms { get; }

        /// <summary>
        /// Gets the collection of database principals (users, roles, logins).
        /// </summary>
        IReadOnlyList<FlatDatabasePrincipal> Principals { get; }

        /// <summary>
        /// Gets the collection of database object permissions.
        /// </summary>
        IReadOnlyList<FlatDatabasePermission> Permissions { get; }
    }
}
