using System.Text;
using JEO3.Schema;

namespace JEO3.Generation.DDL
{
    /// <summary>Scripts CREATE TYPE for user-defined types: alias types (FROM base type), table types (AS TABLE) and CLR types (comment only, they need an assembly).</summary>
    public static class SqlUdtGenerator
    {
        /// <summary>sys.types.max_length / sys.columns.max_length are in BYTES, so nchar/nvarchar report 2x their character length. Set to false if the loader already converts.</summary>
        public static bool MaxLengthIsBytes { get; set; } = true;

        // Order matters: alias types first (table types can use them), then table types, then CLR.
        private enum Kind { Alias = 0, Table = 1, Clr = 2 }

        #region Collect
        /// <summary>Distinct user types used by the tables' columns plus any extra ones (e.g. the database's full type list), aliases first.</summary>
        public static IReadOnlyList<IUserDefinedType> Collect(IEnumerable<ITable> tables, IEnumerable<IUserDefinedType>? additional = null)
        {
            var found = new Dictionary<string, IUserDefinedType>(StringComparer.OrdinalIgnoreCase);
            var all = tables.SelectMany(t => t.Columns).Select(c => c.UDT).Concat(additional ?? Enumerable.Empty<IUserDefinedType>());
            foreach (var udt in all)
            {
                if (udt == null || string.IsNullOrWhiteSpace(udt.Name) || udt.IsSystemObject) continue;
                found.TryAdd($"{SchemaOf(udt)}.{udt.Name}", udt);
            }
            return found.Values.OrderBy(u => (int)GetKind(u)).ThenBy(u => SchemaOf(u), StringComparer.OrdinalIgnoreCase).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static IEnumerable<string> GetSchemas(IEnumerable<IUserDefinedType> types) => types.Select(SchemaOf);
        #endregion

        #region Script
        public static string ScriptCreateTypes(IReadOnlyList<IUserDefinedType> types)
        {
            var sb = new StringBuilder();
            var aliasSchemas = types.Where(t => GetKind(t) == Kind.Alias).GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => SchemaOf(g.First()), StringComparer.OrdinalIgnoreCase);
            foreach (var udt in types)
            {
                sb.AppendLine(ScriptCreateType(udt, aliasSchemas));
                sb.AppendLine("GO");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public static string ScriptCreateType(IUserDefinedType udt, IReadOnlyDictionary<string, string>? aliasSchemas = null)
        {
            var schema = SchemaOf(udt);
            var full = $"{Id(schema)}.{Id(udt.Name)}";
            var guard = $"IF NOT EXISTS (SELECT 1 FROM sys.types t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name = N'{Lit(schema)}' AND t.name = N'{Lit(udt.Name)}')";
            var nl = Environment.NewLine;

            // A stored definition wins, but only if it really is a CREATE TYPE statement.
            var definition = udt.Definition?.Trim();
            if (!string.IsNullOrWhiteSpace(definition) && definition.StartsWith("CREATE TYPE", StringComparison.OrdinalIgnoreCase)) return $"{guard}{nl}{definition}";

            switch (GetKind(udt))
            {
                case Kind.Table:
                    var columns = udt.Columns.OrderBy(c => c.OrdinalPosition).Select(c => "    " + FormatTableTypeColumn(c, aliasSchemas)).ToList();
                    if (columns.Count == 0) return $"-- SKIPPED table type {full}: no columns were loaded.";
                    return $"{guard}{nl}    CREATE TYPE {full} AS TABLE{nl}    ({nl}{string.Join("," + nl, columns.Select(c => "    " + c))}{nl}    );";
                case Kind.Clr:
                    return $"-- SKIPPED CLR type {full}: it needs its assembly (CREATE ASSEMBLY) before CREATE TYPE ... EXTERNAL NAME.";
                default:
                    if (string.IsNullOrWhiteSpace(udt.BaseType)) return $"-- SKIPPED alias type {full}: BaseType was not loaded.";
                    return $"{guard}{nl}    CREATE TYPE {full} FROM {FormatSystemType(udt.BaseType, udt.MaxLength, udt.Precision, udt.Scale)} {(udt.IsNullable ? "NULL" : "NOT NULL")};";
            }
        }

        public static string ScriptDropType(IUserDefinedType udt) => $"DROP TYPE IF EXISTS {Id(SchemaOf(udt))}.{Id(udt.Name)};";
        #endregion

        #region Helpers
        private static Kind GetKind(IUserDefinedType udt)
        {
            var kind = udt.TypeKind.ToString();
            if (kind.Contains("Table", StringComparison.OrdinalIgnoreCase) || (udt.Columns.Count > 0 && string.IsNullOrWhiteSpace(udt.BaseType))) return Kind.Table;
            if (kind.Contains("Clr", StringComparison.OrdinalIgnoreCase) || kind.Contains("Assembly", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(udt.BaseType)) return Kind.Clr;
            return Kind.Alias;
        }

        private static string FormatTableTypeColumn(IUserDefinedTypeColumn c, IReadOnlyDictionary<string, string>? aliasSchemas)
        {
            var raw = (c.DataType ?? c.ProviderDataType ?? "sql_variant").Trim();
            var bare = raw.Trim('[', ']');
            var type = aliasSchemas != null && aliasSchemas.TryGetValue(bare, out var aliasSchema) ? $"{Id(aliasSchema)}.{Id(bare)}" : FormatSystemType(raw, c.MaximumLength, c.Precision, c.Scale);
            var defaultValue = string.IsNullOrWhiteSpace(c.DefaultValue) ? string.Empty : $" DEFAULT {c.DefaultValue.Trim()}";
            return $"{Id(c.Name)} {type} {(c.IsNullable ? "NULL" : "NOT NULL")}{defaultValue}";
        }

        /// <summary>Base system type plus its size, e.g. nvarchar(50), decimal(18, 2), datetime2(3). Names that already carry a size are kept as is.</summary>
        public static string FormatSystemType(string name, int? maxLength, int? precision, int? scale)
        {
            var type = name.Trim().Trim('[', ']');
            if (type.Contains('(')) return type;
            type = type.ToLowerInvariant();
            var size = type switch
            {
                "varchar" or "varbinary" => maxLength is null or <= 0 ? "(max)" : $"({maxLength})",
                "char" or "binary" => maxLength is null or 0 ? string.Empty : maxLength < 0 ? "(max)" : $"({maxLength})",
                "nvarchar" => maxLength is null or <= 0 ? "(max)" : $"({Chars(maxLength.Value)})",
                "nchar" => maxLength is null or 0 ? string.Empty : maxLength < 0 ? "(max)" : $"({Chars(maxLength.Value)})",
                "decimal" or "numeric" => $"({precision ?? 18}, {scale ?? 0})",
                "datetime2" or "datetimeoffset" or "time" => scale.HasValue ? $"({scale})" : string.Empty,
                "float" => precision is > 0 and < 53 ? $"({precision})" : string.Empty,
                _ => string.Empty
            };
            return type + size;
        }

        private static int Chars(int length) => MaxLengthIsBytes ? length / 2 : length;
        private static string SchemaOf(IUserDefinedType udt) => string.IsNullOrWhiteSpace(udt.SchemaName) ? "dbo" : udt.SchemaName;
        private static string Id(string? identifier) => string.IsNullOrWhiteSpace(identifier) ? "[]" : $"[{identifier.Replace("]", "]]")}]";
        private static string Lit(string value) => value.Replace("'", "''");
        #endregion
    }
}
