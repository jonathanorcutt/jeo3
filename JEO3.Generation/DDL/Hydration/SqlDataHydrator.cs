using System.Globalization;
using System.Text;
using JEO3.Schema;

namespace JEO3.Generation.Hydration
{
    /// <summary>
    /// Emits INSERT statements of deterministic filler for empty tables.
    /// Every cell is a pure function of (seed, table, column, row index), so there is no key pool: a child resolves its FK values by
    /// recomputing the parent's cell for the chosen parent row. Parents are filled first (Kahn order over non-self FKs),
    /// self references point only at earlier rows (row 0 gets NULL), and FK columns are claimed per FK so composite and overlapping FKs stay consistent.
    /// </summary>
    public static class SqlDataHydrator
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly DateTime Epoch = new(2020, 1, 1);

        private sealed class Group { public ITable Parent = null!; public string[] Child = Array.Empty<string>(); public string[] ParentCols = Array.Empty<string>(); public bool Self, Nullable; }
        private sealed class Plan { public ITable Table = null!; public int Rows; public List<IColumn> Cols = new(); public List<Group> Groups = new(); public Dictionary<string, Group> Claim = new(StringComparer.OrdinalIgnoreCase); public HashSet<string> Unique = new(StringComparer.OrdinalIgnoreCase); public List<Group> KeyGroups = new(); public long Capacity = 1, Stride = 1; }
        private sealed class Ctx { public Dictionary<string, Plan> Plans = new(StringComparer.OrdinalIgnoreCase); public Dictionary<IColumn, TypeInfo> Types = new(); public int Seed; }
        private readonly record struct TypeInfo(string Base, int Len, int Prec, int Scale);

        #region Public API
        public static string ScriptHydrateDatabase(IDatabase database, HydrationOptions? options = null) => ScriptHydrate(database.Schemas.SelectMany(s => s.Tables), options);

        public static string ScriptHydrate(IEnumerable<ITable> tables, HydrationOptions? options = null)
        {
            var o = options ?? new HydrationOptions();
            var rowCounts = new Dictionary<string, int>(o.RowCounts, StringComparer.OrdinalIgnoreCase);
            var sorted = Sort(tables.Where(t => !t.IsView && !t.IsSystemObject).ToList());
            var x = new Ctx { Seed = o.Seed };
            var warnings = new List<string>();
            foreach (var t in sorted) x.Plans[Key(t)] = BuildPlan(t, x, rowCounts.TryGetValue(Key(t), out var rc) ? rc : o.DefaultRows, warnings);

            var batch = Math.Clamp(o.BatchSize, 1, 1000);
            var sb = new StringBuilder();
            foreach (var w in warnings) sb.AppendLine("-- WARNING: " + w);
            if (warnings.Count > 0) sb.AppendLine();
            foreach (var t in sorted)
            {
                var p = x.Plans[Key(t)];
                if (p.Rows == 0 || p.Cols.Count == 0) continue;
                var full = $"{Esc(t.SchemaName ?? "dbo")}.{Esc(t.Name)}";
                var identity = p.Cols.Any(c => c.IsIdentity);
                sb.AppendLine($"-- Hydrate {full} ({p.Rows} rows)");
                if (identity) sb.AppendLine($"SET IDENTITY_INSERT {full} ON;");
                var head = $"INSERT INTO {full} ({string.Join(", ", p.Cols.Select(c => Esc(c.Name)))}) VALUES";
                for (var start = 0; start < p.Rows; start += batch)
                {
                    sb.AppendLine(head);
                    var rows = Enumerable.Range(start, Math.Min(batch, p.Rows - start)).Select(i => "    (" + string.Join(", ", p.Cols.Select(c => Lit(x, p, c, i))) + ")");
                    sb.AppendLine(string.Join(",\r\n", rows) + ";");
                }
                if (identity) sb.AppendLine($"SET IDENTITY_INSERT {full} OFF;");
                //sb.AppendLine("GO");
                sb.AppendLine();
            }
            return sb.ToString().TrimEnd();
        }
        #endregion

        #region Ordering
        // Kahn over non-self FKs, parents first. Unlike the DDL generator (which can append leftovers because its FKs are created last), inserts need real order, so a cycle throws.
        private static List<ITable> Sort(List<ITable> tables)
        {
            var byKey = tables.ToDictionary(Key, StringComparer.OrdinalIgnoreCase);
            var deps = tables.ToDictionary(Key, t => t.ForeignKeys.Where(f => f.ParentTable != null).Select(f => Key(f.ParentTable!)).Where(pk => byKey.ContainsKey(pk) && !pk.Equals(Key(t), StringComparison.OrdinalIgnoreCase)).ToHashSet(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
            var result = new List<ITable>(tables.Count);
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pending = new SortedSet<string>(byKey.Keys, StringComparer.OrdinalIgnoreCase);
            while (pending.Count > 0)
            {
                var ready = pending.Where(key => deps[key].All(done.Contains)).ToList();
                if (ready.Count == 0) throw new InvalidOperationException("Cross-table dependency cycle among: " + string.Join(", ", pending));
                foreach (var key in ready) { result.Add(byKey[key]); done.Add(key); pending.Remove(key); }
            }
            return result;
        }
        #endregion

        #region Planning
        private static Plan BuildPlan(ITable t, Ctx x, int rows, List<string> warnings)
        {
            var p = new Plan { Table = t, Rows = rows };
            var tk = Key(t);
            var all = t.Columns.OrderBy(c => c.OrdinalPosition ?? int.MaxValue).ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Composite FKs first so they claim their columns before single-column FKs that overlap them.
            foreach (var fk in t.ForeignKeys.Where(f => f.ParentTable != null).OrderByDescending(f => f.ColumnPairs.Count).ThenBy(f => f.Name))
            {
                var pairs = fk.ColumnPairs.OrderBy(q => q.Ordinal).ToList();
                var child = pairs.Select(q => q.ReferencingColumn?.Name ?? q.ReferencingColumnName ?? "").ToArray();
                var par = pairs.Select(q => q.ParentColumn?.Name ?? q.ParentColumnName ?? "").ToArray();
                var parent = fk.ParentTable!;
                var self = Key(parent).Equals(tk, StringComparison.OrdinalIgnoreCase);
                if (self && child.SequenceEqual(par, StringComparer.OrdinalIgnoreCase)) continue; // references its own columns, every row satisfies it
                if (!seen.Add($"{Key(parent)}|{string.Join(",", child)}|{string.Join(",", par)}")) continue; // same FK defined twice under different names
                if (!self && !x.Plans.ContainsKey(Key(parent))) { warnings.Add($"{tk}: FK '{fk.Name}' skipped, parent {Key(parent)} is not in the hydration set."); continue; }
                var g = new Group { Parent = parent, Child = child, ParentCols = par, Self = self, Nullable = child.All(cn => all.FirstOrDefault(a => a.Name.Equals(cn, StringComparison.OrdinalIgnoreCase))?.IsNullable == true) };
                if (g.Self && !g.Nullable) throw new NotSupportedException($"{tk}: required self reference '{fk.Name}' is not supported.");
                var claimed = child.Count(p.Claim.ContainsKey);
                if (claimed == child.Length) { if (!ShadowHolds(p, g)) warnings.Add($"{tk}: FK '{fk.Name}' shares all its columns with another FK and could not be verified, inserts may violate it."); continue; }
                if (claimed > 0) { warnings.Add($"{tk}: FK '{fk.Name}' partially overlaps another FK and is not satisfied."); continue; }
                foreach (var cn in child) p.Claim[cn] = g;
                p.Groups.Add(g);
            }

            p.Unique = UniqueCols(t);
            foreach (var c in all)
            {
                if (c.IsComputed || c.IsGenerated || c.GeneratedAlwaysType != 0) continue;
                if (Facets(c).Base is "timestamp" or "rowversion") continue;
                var isKey = c.IsIdentity || c.IsPrimaryKey || p.Unique.Contains(c.Name) || p.Claim.ContainsKey(c.Name);
                if (!isKey && !string.IsNullOrWhiteSpace(c.DefaultValue ?? c.ColumnDefault)) continue; // let the default fill it
                p.Cols.Add(c);
            }

            foreach (var gg in p.Groups.Where(gq => !gq.Self && !gq.Nullable)) if (x.Plans[Key(gg.Parent)].Rows == 0) { p.Rows = 0; warnings.Add($"{tk}: required parent {Key(gg.Parent)} has no rows, {tk} gets none."); }

            // A unique key made only of FK columns (junction tables) needs distinct parent combinations: walk the combination space with a stride coprime to its size.
            var uniqueIdx = t.Indexes.Where(i => !i.IsDisabled && (i.IsUnique || i.IsPrimaryKey || i.IsUniqueConstraint)).OrderByDescending(i => i.IsPrimaryKey).ToList();
            foreach (var idx in uniqueIdx)
            {
                var k = KeyCols(idx);
                if (k.Count == 0 || !k.All(p.Claim.ContainsKey)) continue;
                var gs = k.Select(z => p.Claim[z]).Distinct().ToList();
                if (p.KeyGroups.Count > 0 || gs.Any(w => w.Self || w.Child.Any(y => !k.Contains(y, StringComparer.OrdinalIgnoreCase)))) { warnings.Add($"{tk}: unique key '{idx.Name}' is made only of FK columns and is not guaranteed collision-free."); continue; }
                p.KeyGroups = gs;
                p.Capacity = gs.Aggregate(1L, (a, w) => Math.Min(a * x.Plans[Key(w.Parent)].Rows, int.MaxValue));
            }
            if (p.KeyGroups.Count > 0 && p.Capacity < p.Rows)
            {
                if (p.Capacity > 0) warnings.Add($"{tk}: capped at {p.Capacity} rows by the size of its key combination space.");
                p.Rows = (int)p.Capacity;
            }
            if (p.KeyGroups.Count > 0 && p.Capacity > 0)
            {
                var s = (long)(Hash(x.Seed, tk, "stride", 0) % (ulong)p.Capacity) + 1;
                while (Gcd(s, p.Capacity) != 1) s++;
                p.Stride = s;
            }
            return p;
        }

        // A shadow FK has all its columns supplied by another FK. It holds when that FK's parent table itself references the shadow's parent through the same column.
        private static bool ShadowHolds(Plan p, Group g)
        {
            for (var k = 0; k < g.Child.Length; k++)
            {
                var cg = p.Claim[g.Child[k]];
                var j = Array.FindIndex(cg.Child, nm => nm.Equals(g.Child[k], StringComparison.OrdinalIgnoreCase));
                var src = cg.ParentCols[j];
                if (Key(cg.Parent).Equals(Key(g.Parent), StringComparison.OrdinalIgnoreCase) && src.Equals(g.ParentCols[k], StringComparison.OrdinalIgnoreCase)) continue;
                var ok = cg.Parent.ForeignKeys.Any(f => f.ParentTable != null && Key(f.ParentTable).Equals(Key(g.Parent), StringComparison.OrdinalIgnoreCase) && f.ColumnPairs.Any(q => (q.ReferencingColumn?.Name ?? q.ReferencingColumnName ?? "").Equals(src, StringComparison.OrdinalIgnoreCase) && (q.ParentColumn?.Name ?? q.ParentColumnName ?? "").Equals(g.ParentCols[k], StringComparison.OrdinalIgnoreCase)));
                if (!ok) return false;
            }
            return true;
        }

        // Mirrors the DDL generator: repeats in IIndexColumn mean the loader joined too many rows, so DistinctBy.
        private static List<string> KeyCols(IIndex i) => i.Columns.Where(c => c.IsKeyColumn && !c.IsIncluded).DistinctBy(c => c.ColumnName ?? c.Column?.Name, StringComparer.OrdinalIgnoreCase).OrderBy(c => c.Ordinal).Select(c => c.ColumnName ?? c.Column?.Name ?? "").ToList();

        private static HashSet<string> UniqueCols(ITable t)
        {
            var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in t.Indexes.Where(i => !i.IsDisabled && (i.IsUnique || i.IsPrimaryKey || i.IsUniqueConstraint))) foreach (var cn in KeyCols(i)) s.Add(cn);
            foreach (var c in t.Columns.Where(c => c.IsUnique || c.IsPrimaryKey)) s.Add(c.Name);
            return s;
        }
        #endregion

        #region Values
        private static int? ParentRow(Ctx x, Plan p, Group g, int i)
        {
            var gk = string.Join(",", g.Child);
            if (g.Self) return i == 0 ? null : (int)(Hash(x.Seed, Key(p.Table), gk, i) % (ulong)i);
            var rows = x.Plans[Key(g.Parent)].Rows;
            if (rows == 0) return null;
            if (p.KeyGroups.Contains(g))
            {
                var idx = (long)i * p.Stride % p.Capacity;
                foreach (var kg in p.KeyGroups) { var r = x.Plans[Key(kg.Parent)].Rows; if (kg == g) return (int)(idx % r); idx /= r; }
            }
            return (int)(Hash(x.Seed, Key(p.Table), gk, i) % (ulong)rows);
        }

        private static string Lit(Ctx x, Plan p, IColumn c, int i)
        {
            if (p.Claim.TryGetValue(c.Name, out var g))
            {
                var r = ParentRow(x, p, g, i);
                if (r is null) return "NULL";
                var pp = x.Plans[Key(g.Parent)];
                var pcName = g.ParentCols[Array.FindIndex(g.Child, nm => nm.Equals(c.Name, StringComparison.OrdinalIgnoreCase))];
                return Lit(x, pp, pp.Table.Columns.First(pc => pc.Name.Equals(pcName, StringComparison.OrdinalIgnoreCase)), r.Value);
            }
            if (c.IsIdentity) return ((long)(c.IdentitySeed ?? 1) + (long)(c.IdentityIncrement ?? 1) * i).ToString(Inv);
            if (!x.Types.TryGetValue(c, out var ti)) x.Types[c] = ti = Facets(c);
            var h = Hash(x.Seed, Key(p.Table), c.Name, i);
            var counter = p.Unique.Contains(c.Name);
            long seq = i + 1, num = counter ? seq : (long)(h % 1000) + 1;
            switch (ti.Base)
            {
                case "tinyint": return ((num - 1) % 255 + 1).ToString(Inv);
                case "smallint": return ((num - 1) % 32767 + 1).ToString(Inv);
                case "int": case "bigint": return num.ToString(Inv);
                case "bit": return (num % 2).ToString(Inv);
                case "decimal": case "numeric": case "money": case "smallmoney": return Dec(ti, counter, seq, h);
                case "float": case "real": return ((h % 100000) / 100.0).ToString("0.##", Inv);
                case "date": return Q(Epoch.AddDays(counter ? seq : (double)(h % 2000)).ToString("yyyy-MM-dd", Inv));
                case "smalldatetime": case "datetime": case "datetime2": return Q(Stamp(counter, seq, h).ToString("yyyy-MM-dd HH:mm:ss", Inv));
                case "datetimeoffset": return Q(Stamp(counter, seq, h).ToString("yyyy-MM-dd HH:mm:ss", Inv) + " +00:00");
                case "time": return Q(Stamp(counter, seq, h).ToString("HH:mm:ss", Inv));
                case "uniqueidentifier": return Q(new Guid(BitConverter.GetBytes(h).Concat(BitConverter.GetBytes(counter ? (ulong)seq : Mix(h))).ToArray()).ToString());
                case "binary": case "varbinary": case "image": { var nb = ti.Len is > 0 and < 8 ? ti.Len : 8; return "0x" + (counter ? (ulong)seq : h).ToString("X16")[^(nb * 2)..]; }
                case "xml": return "'<r />'";
                case "char": case "varchar": case "text": return Str(c, ti, h, seq, counter, false);
                case "nchar": case "nvarchar": case "ntext": case "sysname": return Str(c, ti, h, seq, counter, true);
                default: if (c.IsNullable) return "NULL"; throw new NotSupportedException($"{Key(p.Table)}.{c.Name}: unsupported type '{ti.Base}'.");
            }
        }

        private static string Q(string s) => "'" + s + "'";
        private static DateTime Stamp(bool counter, long seq, ulong h) => counter ? Epoch.AddSeconds(seq) : Epoch.AddDays((double)(h % 2000)).AddSeconds((double)((h >> 20) % 86400));

        private static string Dec(TypeInfo ti, bool counter, long seq, ulong h)
        {
            var money = ti.Base is "money" or "smallmoney";
            var scale = money ? 4 : ti.Scale;
            var digits = Math.Clamp((money ? 10 : ti.Prec) - scale, 1, 6);
            var lim = (long)Math.Pow(10, digits);
            var whole = counter ? seq % lim : (long)(h % (ulong)lim);
            if (scale <= 0) return whole.ToString(Inv);
            var fd = Math.Min(scale, 9);
            var frac = (long)((h >> 20) % (ulong)Math.Pow(10, fd));
            return whole.ToString(Inv) + "." + frac.ToString(Inv).PadLeft(fd, '0');
        }

        private static string Str(IColumn c, TypeInfo ti, ulong h, long seq, bool counter, bool unicode)
        {
            var max = ti.Len <= 0 ? 50 : ti.Len;
            var num = counter ? seq : (long)(h % 1000) + 1;
            var name = c.Name.ToLowerInvariant();
            var s = name.Contains("email") ? $"user{num}@example.com" : name.Contains("phone") ? $"555-{num % 10000:D4}" : new string(c.Name.Where(char.IsLetterOrDigit).Take(6).ToArray()) + (counter ? num.ToString("D6", Inv) : num.ToString(Inv));
            if (s.Length > max) s = counter ? s[^max..] : s[..max]; // keep the tail when unique so the digits survive
            return (unicode ? "N'" : "'") + s.Replace("'", "''") + "'";
        }

        // DataType may already carry its facets ("varchar(30)", "decimal(18, 4)"), same as FormatDataType in the DDL generator, so parse those first and fall back to the column properties.
        private static TypeInfo Facets(IColumn c)
        {
            var raw = (new[] { c.DataType, c.SystemDataType, c.ProviderDataType }.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? "").Trim().ToLowerInvariant();
            var pi = raw.IndexOf('(');
            var b = (pi > 0 ? raw[..pi] : raw).Trim().Trim('[', ']');
            int len = c.MaximumLength ?? -1, prec = c.Precision ?? 18, scale = c.Scale ?? 0;
            if (pi > 0)
            {
                var args = raw[(pi + 1)..].TrimEnd(')', ' ').Split(',', StringSplitOptions.TrimEntries);
                if (args[0] == "max") len = -1;
                else if (int.TryParse(args[0], out var a)) { len = a; prec = a; scale = args.Length > 1 && int.TryParse(args[1], out var sc) ? sc : 0; }
            }
            return new TypeInfo(b, len, prec, scale);
        }
        #endregion

        #region Helpers
        private static string Key(ITable t) => $"{t.SchemaName}.{t.Name}";
        private static string Esc(string? id) => string.IsNullOrWhiteSpace(id) ? "[]" : $"[{id.Replace("]", "]]")}]";
        private static long Gcd(long a, long b) { while (b != 0) (a, b) = (b, a % b); return a; }
        // string.GetHashCode is randomized per process, so use FNV-1a to keep output reproducible for a given seed.
        private static ulong Fnv(string s) { unchecked { var h = 14695981039346656037UL; foreach (var ch in s) { h ^= ch; h *= 1099511628211UL; } return h; } }
        private static ulong Mix(ulong v) { unchecked { v += 0x9E3779B97F4A7C15UL; v = (v ^ (v >> 30)) * 0xBF58476D1CE4E5B9UL; v = (v ^ (v >> 27)) * 0x94D049BB133111EBUL; return v ^ (v >> 31); } }
        private static ulong Hash(int seed, string a, string b, long i) => Mix(Mix(Mix((ulong)seed) ^ Fnv(a)) ^ Fnv(b) ^ (ulong)i);
        #endregion
    }
}