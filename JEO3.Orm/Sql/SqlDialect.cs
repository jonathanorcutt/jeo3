using System.Globalization;
using JEO3.Providers;

namespace JEO3.Orm
{
    // IDatabaseProvider.GetDataTable only takes a SQL string (no parameter channel), so keys are rendered as strictly typed, escaped literals. Only numerics, bool, Guid,
    // DateTime(Offset), enums and strings are ever rendered; anything else throws. Strings are quote-doubled, numerics/dates use the invariant culture.
    public abstract class SqlDialect
    {
        public abstract string QuoteIdentifier(string identifier);
        public virtual int MaxInListSize => 1000;
        public virtual int MaxCompositeKeysPerQuery => 100;

        public string FullTableName(TableMetadata table, string? schemaOverride = null) => $"{QuoteIdentifier(string.IsNullOrEmpty(schemaOverride) ? table.Schema : schemaOverride)}.{QuoteIdentifier(table.Name)}";

        public string Literal(object? value)
        {
            switch (value)
            {
                case null: return "NULL";
                case string s: return StringLiteral(s);
                case char c: return StringLiteral(c.ToString());
                case bool b: return BoolLiteral(b);
                case sbyte or byte or short or ushort or int or uint or long or ulong: return Convert.ToString(value, CultureInfo.InvariantCulture)!;
                case decimal d: return d.ToString(CultureInfo.InvariantCulture);
                case float f when float.IsFinite(f): return f.ToString("R", CultureInfo.InvariantCulture);
                case double d when double.IsFinite(d): return d.ToString("R", CultureInfo.InvariantCulture);
                case Guid g: return GuidLiteral(g);
                case DateTime dt: return DateTimeLiteral(dt);
                case DateTimeOffset dto: return DateTimeOffsetLiteral(dto);
                case Enum e: return Convert.ToString(Convert.ChangeType(e, Enum.GetUnderlyingType(e.GetType())), CultureInfo.InvariantCulture)!;
                default: throw new NotSupportedException($"Cannot render a key of type {value.GetType().Name} as a SQL literal.");
            }
        }

        protected virtual string StringLiteral(string s) => $"'{s.Replace("'", "''")}'";
        protected virtual string BoolLiteral(bool b) => b ? "1" : "0";
        protected abstract string GuidLiteral(Guid g);
        protected abstract string DateTimeLiteral(DateTime dt);
        protected abstract string DateTimeOffsetLiteral(DateTimeOffset dto);

        public static SqlDialect For(DatabaseProviderType type) => type switch
        {
            DatabaseProviderType.MSSQL => SqlServerDialect.Instance,
            DatabaseProviderType.Postgres => PostgresDialect.Instance,
            DatabaseProviderType.Oracle => OracleDialect.Instance,
            _ => throw new NotSupportedException($"No SQL dialect for provider type '{type}'.")
        };
    }

    public sealed class SqlServerDialect : SqlDialect
    {
        public static readonly SqlServerDialect Instance = new();
        public override string QuoteIdentifier(string identifier) => $"[{identifier.Replace("]", "]]")}]";
        protected override string StringLiteral(string s) => $"N'{s.Replace("'", "''")}'";
        protected override string GuidLiteral(Guid g) => $"'{g:D}'";
        protected override string DateTimeLiteral(DateTime dt) => $"CAST('{dt:yyyy-MM-ddTHH:mm:ss.fffffff}' AS datetime2(7))";
        protected override string DateTimeOffsetLiteral(DateTimeOffset dto) => $"CAST('{dto:yyyy-MM-ddTHH:mm:ss.fffffffzzz}' AS datetimeoffset(7))";
    }

    public sealed class PostgresDialect : SqlDialect
    {
        public static readonly PostgresDialect Instance = new();
        public override string QuoteIdentifier(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
        protected override string BoolLiteral(bool b) => b ? "TRUE" : "FALSE";
        protected override string GuidLiteral(Guid g) => $"'{g:D}'::uuid";
        protected override string DateTimeLiteral(DateTime dt) => $"'{dt:yyyy-MM-dd HH:mm:ss.ffffff}'::timestamp";
        protected override string DateTimeOffsetLiteral(DateTimeOffset dto) => $"'{dto:yyyy-MM-dd HH:mm:ss.ffffffzzz}'::timestamptz";
    }

    public sealed class OracleDialect : SqlDialect
    {
        public static readonly OracleDialect Instance = new();
        public override string QuoteIdentifier(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
        // RAW(16) byte order differs from Guid.ToString(), so Guid keys are refused instead of silently matching nothing
        protected override string GuidLiteral(Guid g) => throw new NotSupportedException("Guid keys are not supported by the Oracle dialect.");
        protected override string DateTimeLiteral(DateTime dt) => $"TIMESTAMP '{dt:yyyy-MM-dd HH:mm:ss.fffffff}'";
        protected override string DateTimeOffsetLiteral(DateTimeOffset dto) => $"TIMESTAMP '{dto:yyyy-MM-dd HH:mm:ss.fffffffzzz}'";
    }
}
