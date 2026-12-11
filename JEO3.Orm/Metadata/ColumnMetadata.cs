using System.Data;
using System.Reflection;

namespace JEO3.Orm
{
    /// <summary>
    /// Immutable metadata for a single entity property that maps to a database column.
    /// Captures type information, key constraints, nullability, and reflection-based accessors for hydration.
    /// Constructed by <see cref="OrmModelBuilder"/>; accessed via <see cref="TableMetadata.Columns"/>.
    /// </summary>
    public sealed class ColumnMetadata
    {
        /// <summary>
        /// Gets the property name on the CLR entity type.
        /// </summary>
        public required string PropertyName { get; init; }

        /// <summary>
        /// Gets the database column name (may differ from PropertyName).
        /// </summary>
        public required string ColumnName { get; init; }

        /// <summary>
        /// Gets the CLR type of the property (may be nullable).
        /// </summary>
        public required Type ClrType { get; init; }

        /// <summary>
        /// Gets the underlying non-nullable CLR type (e.g., int for int?).
        /// </summary>
        public required Type UnderlyingType { get; init; }

        /// <summary>
        /// Gets the reflection metadata for the property.
        /// </summary>
        public required PropertyInfo Property { get; init; }

        /// <summary>
        /// Gets the zero-based index of this column in its table's column list.
        /// </summary>
        public int Index { get; init; }

        /// <summary>
        /// Gets a value indicating whether this column accepts null values.
        /// </summary>
        public bool IsNullable { get; init; }

        /// <summary>
        /// Gets a value indicating whether this column is part of the table's primary key.
        /// </summary>
        public bool IsPrimaryKey { get; init; }

        /// <summary>
        /// Gets a value indicating whether this column is part of a foreign key constraint.
        /// </summary>
        public bool IsForeignKey { get; init; }

        /// <summary>
        /// Gets a value indicating whether this column is database-generated (identity, computed).
        /// </summary>
        public bool IsDbGenerated { get; init; }

        /// <summary>
        /// Gets the SQL database type, if known. May be null for types not mappable to SQL.
        /// </summary>
        public SqlDbType? SqlType { get; init; }

        /// <summary>
        /// Gets a compiled delegate to read this property value from an entity instance.
        /// </summary>
        internal Func<object, object?> Getter { get; init; } = default!;

        /// <summary>
        /// Gets a compiled delegate to set this property value on an entity instance.
        /// </summary>
        internal Action<object, object?> Setter { get; init; } = default!;

        /// <summary>
        /// Returns a formatted string representation of the column (name, type, constraints).
        /// </summary>
        public override string ToString() => $"{ColumnName} ({UnderlyingType.Name}{(IsPrimaryKey ? ", PK" : "")}{(IsForeignKey ? ", FK" : "")})";
    }
}
