namespace JEO3.Orm
{
    // Identity of an entity (or of an FK value) inside a single load. Integral types normalise to long so an int FK finds its long PK.
    internal sealed class EntityKey : IEquatable<EntityKey>
    {
        private readonly object[] _values;
        private readonly int _hash;

        private EntityKey(object[] values)
        {
            _values = values;
            var h = new HashCode(); foreach (var v in values) h.Add(v);
            _hash = h.ToHashCode();
        }

        // null when any part is NULL: a NULL FK points nowhere
        internal static EntityKey? From(object?[] raw)
        {
            var values = new object[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] is null or DBNull) return null;
                values[i] = Normalize(raw[i]!);
            }
            return new EntityKey(values);
        }

        private static object Normalize(object v) => v switch
        {
            sbyte or byte or short or ushort or int or uint or long => Convert.ToInt64(v),
            ulong u => u <= long.MaxValue ? (long)u : (decimal)u,
            byte[] b => Convert.ToHexString(b),
            _ => v
        };

        public bool Equals(EntityKey? other)
        {
            if (other is null || other._values.Length != _values.Length) return false;
            for (int i = 0; i < _values.Length; i++) if (!Equals(_values[i], other._values[i])) return false;
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as EntityKey);
        public override int GetHashCode() => _hash;
    }
}
