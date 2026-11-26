using System.Data;
using System.Reflection;

namespace JEO3.Orm
{
    public sealed class ColumnMetadata
    {
        public required string PropertyName { get; init; }
        public required string ColumnName { get; init; }
        public required Type ClrType { get; init; }
        public required Type UnderlyingType { get; init; }
        public required PropertyInfo Property { get; init; }
        public int Index { get; init; }
        public bool IsNullable { get; init; }
        public bool IsPrimaryKey { get; init; }
        public bool IsForeignKey { get; init; }
        public bool IsDbGenerated { get; init; }
        public SqlDbType? SqlType { get; init; }
        internal Func<object, object?> Getter { get; init; } = default!;
        internal Action<object, object?> Setter { get; init; } = default!;
        public override string ToString() => $"{ColumnName} ({UnderlyingType.Name}{(IsPrimaryKey ? ", PK" : "")}{(IsForeignKey ? ", FK" : "")})";
    }
}
