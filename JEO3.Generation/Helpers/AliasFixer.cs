using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;


namespace JEO3.Generation.Helpers
{
    public sealed record AliasRename(int Pass, string From, string To);
    public sealed record PermutationResult(string Query, int Passes, List<AliasRename> Renames, List<string> Moves, List<string> Unanswered);

    public static class AliasFixer
    {
        private static readonly Regex FromRx = new(@"^\s*FROM\s+\S+\s+(?<a>\[?\w+\]?)\s*$", RegexOptions.IgnoreCase);
        private static readonly Regex JoinRx = new(@"^(?<pre>\s*(?:LEFT\s+|INNER\s+|RIGHT\s+)?JOIN\s+\S+\s+(?<a>\[?\w+\]?)\s+ON\s+)(?<on>.*)$", RegexOptions.IgnoreCase);
        private static readonly Regex RefRx = new(@"(?<![\w\]\.])(?<a>\[?[A-Za-z_]\w*\]?)\.(?=\[?\w)");
        private static readonly Regex DigitsRx = new(@"\d+$");

        private static string Key(string a) => a.Trim('[', ']');
        private static string Stem(string a) => DigitsRx.Replace(Key(a), "");

        private static List<(int Line, string Alias)> Declared(string[] lines)
        {
            var list = new List<(int Line, string Alias)>();
            for (var i = 0; i < lines.Length; i++) { var m = FromRx.Match(lines[i]); if (!m.Success) m = JoinRx.Match(lines[i]); if (m.Success) list.Add((i, m.Groups["a"].Value)); }
            return list;
        }

        public static PermutationResult Resolve(string query, int maxPasses = 5)
        {
            var nl = query.Contains("\r\n") ? "\r\n" : "\n";
            var lines = query.Replace("\r\n", "\n").Split('\n');
            var renames = new List<AliasRename>();
            var moves = new List<string>();
            var pass = 0;

            while (pass < maxPasses)
            {
                pass++;
                var moved = Reorder(ref lines, moves);
                var renamed = Rename(lines, renames, pass);
                if (!moved && !renamed) break;
            }

            return new PermutationResult(string.Join(nl, lines), pass, renames, moves.Distinct().ToList(), Validate(lines));
        }

        // stable topological pass over the contiguous JOIN block: a join is emitted once every in-block alias its ON clause references is declared
        private static bool Reorder(ref string[] lines, List<string> moves)
        {
            var from = Array.FindIndex(lines, l => FromRx.IsMatch(l));
            if (from < 0) return false;
            var end = from + 1;
            while (end < lines.Length && JoinRx.IsMatch(lines[end])) end++;

            var declared = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Key(FromRx.Match(lines[from]).Groups["a"].Value) };
            var inBlock = new HashSet<string>(declared, StringComparer.OrdinalIgnoreCase);
            var pending = new List<(string Line, string Alias, string[] Refs)>();
            for (var i = from + 1; i < end; i++)
            {
                var m = JoinRx.Match(lines[i]);
                var self = Key(m.Groups["a"].Value);
                inBlock.Add(self);
                var refs = RefRx.Matches(m.Groups["on"].Value).Select(r => Key(r.Groups["a"].Value)).Where(r => !r.Equals(self, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                pending.Add((lines[i], self, refs));
            }

            var ordered = new List<string>();
            while (pending.Count > 0)
            {
                var idx = pending.FindIndex(j => j.Refs.All(r => !inBlock.Contains(r) || declared.Contains(r)));
                if (idx < 0) { ordered.AddRange(pending.Select(j => j.Line)); break; }
                for (var k = 0; k < idx; k++) moves.Add($"{pending[k].Alias} deferred until {pending[idx].Alias}");
                ordered.Add(pending[idx].Line);
                declared.Add(pending[idx].Alias);
                pending.RemoveAt(idx);
            }

            var before = lines.Skip(from + 1).Take(end - from - 1);
            if (before.SequenceEqual(ordered)) return false;
            var result = new List<string>(lines.Take(from + 1));
            result.AddRange(ordered);
            result.AddRange(lines.Skip(end));
            lines = result.ToArray();
            return true;
        }

        // rewrite undeclared aliases in ON clauses to the same-stem alias declared closest above
        private static bool Rename(string[] lines, List<AliasRename> renames, int pass)
        {
            var declared = Declared(lines);
            var known = declared.Select(d => Key(d.Alias)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var changed = false;
            for (var i = 0; i < lines.Length; i++)
            {
                var jm = JoinRx.Match(lines[i]);
                if (!jm.Success) continue;
                var line = i;
                var fixedOn = RefRx.Replace(jm.Groups["on"].Value, r =>
                {
                    var bad = r.Groups["a"].Value;
                    if (known.Contains(Key(bad))) return r.Value;
                    var all = declared.Where(d => Stem(d.Alias).Equals(Stem(bad), StringComparison.OrdinalIgnoreCase)).ToList();
                    var target = all.LastOrDefault(d => d.Line < line).Alias ?? all.FirstOrDefault().Alias;
                    if (target is null) return r.Value;
                    renames.Add(new AliasRename(pass, bad, target));
                    changed = true;
                    return target + ".";
                });
                if (fixedOn != jm.Groups["on"].Value) lines[i] = jm.Groups["pre"].Value + fixedOn;
            }
            return changed;
        }

        // whatever is still wrong after the loop settles
        private static List<string> Validate(string[] lines)
        {
            var unanswered = new List<string>();
            var firstLine = Declared(lines).GroupBy(d => Key(d.Alias), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Line, StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < lines.Length; i++)
            {
                var jm = JoinRx.Match(lines[i]);
                if (!jm.Success) continue;
                foreach (Match r in RefRx.Matches(jm.Groups["on"].Value))
                {
                    var a = Key(r.Groups["a"].Value);
                    if (!firstLine.TryGetValue(a, out var at)) unanswered.Add($"line {i + 1}: {a} is not declared");
                    else if (at > i) unanswered.Add($"line {i + 1}: {a} is declared later on line {at + 1}");
                }
            }
            return unanswered.Distinct().ToList();
        }
    }
}