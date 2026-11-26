using System.Globalization;
using System.Text;

namespace JEO3.Orm
{
    internal static class ValueConverter
    {
        // raw is never DBNull here. Failures throw with table/column context instead of leaving the property silently unset.
        internal static object? Convert(object raw, ColumnMetadata column, TableMetadata table)
        {
            try { return ConvertCore(raw, column.UnderlyingType); }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                throw new InvalidOperationException($"Cannot convert {raw.GetType().Name} '{raw}' to {column.UnderlyingType.Name} for {table.Schema}.{table.Name}.{column.ColumnName} (property {column.PropertyName}).", ex);
            }
        }

        private static object? ConvertCore(object raw, Type target)
        {
            if (target.IsInstanceOfType(raw)) return raw; // SqlHierarchyId / SqlGeography / SqlGeometry etc. pass straight through
            if (target == typeof(string)) return raw.ToString();
            if (target.IsEnum) return raw is string es ? Enum.Parse(target, es, true) : Enum.ToObject(target, raw);
            if (target == typeof(bool)) return raw is string bs ? bs.Trim().ToUpperInvariant() is "1" or "Y" or "YES" or "TRUE" : System.Convert.ToBoolean(raw, CultureInfo.InvariantCulture);
            if (target == typeof(Guid)) return raw is string gs ? Guid.Parse(gs) : raw is byte[] gb ? new Guid(gb) : throw new InvalidCastException();
            if (target == typeof(TimeSpan)) return raw is string ts ? TimeSpan.Parse(ts, CultureInfo.InvariantCulture) : throw new InvalidCastException();
            if (target == typeof(DateTimeOffset)) return raw is DateTime dt ? new DateTimeOffset(dt) : throw new InvalidCastException();
            if (target == typeof(DateOnly)) return raw is DateTime d ? DateOnly.FromDateTime(d) : throw new InvalidCastException();
            if (target == typeof(TimeOnly)) return raw is TimeSpan t ? TimeOnly.FromTimeSpan(t) : raw is DateTime dtt ? TimeOnly.FromDateTime(dtt) : throw new InvalidCastException();
            if (target == typeof(char)) return raw is string cs && cs.Length > 0 ? cs[0] : System.Convert.ToChar(raw, CultureInfo.InvariantCulture);
            // JEO3.Providers' GetDataTable hands byte[] columns back as ASCII text, so this mirrors that decode (lossy above 0x7F)
            if (target == typeof(byte[])) return raw is string bytes ? Encoding.ASCII.GetBytes(bytes) : throw new InvalidCastException();
            return System.Convert.ChangeType(raw, target, CultureInfo.InvariantCulture);
        }
    }
}
