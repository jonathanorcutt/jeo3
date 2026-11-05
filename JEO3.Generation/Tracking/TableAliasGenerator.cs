namespace JEO3.Generation
{
    public sealed class TableAliasGenerator
    {
        #region Properties
        private readonly Dictionary<string, string> _aliasByTable = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _tableByAlias = new(StringComparer.OrdinalIgnoreCase);
        #endregion

        #region Functions
        internal string Next(string schema, string name)
        {
            var key = $"{schema}.{name}";
            if (_aliasByTable.TryGetValue(key, out var existing)) return existing;
            var stem = new string(name.Where(char.IsUpper).ToArray());
            if (string.IsNullOrWhiteSpace(stem)) stem = name.Length >= 3 ? name[..3].ToUpperInvariant() : name.ToUpperInvariant();
            var lowers = name.Where(char.IsLower).Select(char.ToUpperInvariant).ToArray();
            var alias = stem;
            for (var k = 0; _tableByAlias.ContainsKey(alias) && k < lowers.Length; k++) alias = stem + new string(lowers, 0, k + 1);
            for (var n = 2; _tableByAlias.ContainsKey(alias); n++) alias = stem + "_" + n;
            _aliasByTable[key] = alias;
            _tableByAlias[alias] = key;
            return alias;
        }

        internal string? TableFor(string alias) => _tableByAlias.GetValueOrDefault(alias);
        #endregion
    }
    //public sealed class TableAliasGenerator
    //{
    //    #region Properties

    //   private readonly Dictionary<string, int> _counts = [];

    //    #endregion

    //    #region Functions

    //    internal string Next(string table)
    //    {
    //        var alias = new string(table.Where(char.IsUpper).ToArray());
    //        if (string.IsNullOrWhiteSpace(alias))
    //            alias = table.Length >= 3 ? table[..3].ToUpperInvariant() : table.ToUpperInvariant();

    //        if (_counts.TryGetValue(alias, out var c))
    //        {
    //            _counts[alias] = ++c;
    //            return alias + c;
    //        }

    //        _counts[alias] = 1;
    //        return alias;
    //    }

    //    #endregion
    //}
}