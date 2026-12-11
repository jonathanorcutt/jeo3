using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using JEO3.Schema;

namespace JEO3.Generation.DDL
{
    /// <summary>Functions, views and procedures to script alongside the tables.</summary>
    public sealed record ProgrammableObjects(IReadOnlyList<IFunction> Functions, IReadOnlyList<IView> Views, IReadOnlyList<IProcedure> Procedures)
    {
        public static ProgrammableObjects From(IEnumerable<ISchema> schemas)
        {
            var list = schemas.ToList();
            return new ProgrammableObjects(list.SelectMany(s => s.Functions).Where(f => !f.IsSystemObject).ToList(), list.SelectMany(s => s.Views).Where(v => !v.IsSystemObject).ToList(), list.SelectMany(s => s.Procedures).Where(p => !p.IsSystemObject).ToList());
        }
    }

    public enum ModuleKind { Function, View, Procedure }

    public sealed class SqlModule
    {
        public ModuleKind Kind { get; init; }
        public string Schema { get; init; } = "dbo";
        public string Name { get; init; } = string.Empty;
        public string? Definition { get; init; }
    }

    /// <summary>BeforeTables: functions the tables themselves use (computed columns, defaults, checks). AfterTables: everything else, dependency-sorted, procedures last.</summary>
    public sealed record ProgrammablePlan(IReadOnlyList<SqlModule> BeforeTables, IReadOnlyList<SqlModule> AfterTables)
    {
        public static readonly ProgrammablePlan Empty = new(Array.Empty<SqlModule>(), Array.Empty<SqlModule>());
    }

    /// <summary>Scripts the Definition of views, procedures and functions. Order comes from a text scan for object names (no sys.sql_expression_dependencies), so a false positive only adds an extra ordering constraint.</summary>
    public static class SqlProgrammabilityGenerator
    {
        private static readonly ConcurrentDictionary<string, Regex> NameRegexes = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Regex CreateRegex = new(@"CREATE\s+(?=(?:PROC(?:EDURE)?|VIEW|FUNCTION|TRIGGER)\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #region Plan
        public static ProgrammablePlan Plan(IReadOnlyList<ITable> tables, ProgrammableObjects? objects)
        {
            if (objects == null) return ProgrammablePlan.Empty;
            var functions = objects.Functions.Select(f => new SqlModule { Kind = ModuleKind.Function, Schema = f.SchemaName ?? "dbo", Name = f.Name, Definition = f.Definition }).ToList();
            var views = objects.Views.Select(v => new SqlModule { Kind = ModuleKind.View, Schema = v.SchemaName ?? "dbo", Name = v.Name, Definition = v.Definition }).ToList();
            var procedures = objects.Procedures.Select(p => new SqlModule { Kind = ModuleKind.Procedure, Schema = p.SchemaName ?? "dbo", Name = p.Name, Definition = p.Definition }).OrderBy(m => m.Schema, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

            // Functions a table needs at CREATE TABLE time (computed column, default, check), plus whatever those functions call.
            var tableText = string.Join("\n", tables.SelectMany(t => t.Columns.SelectMany(c => new[] { c.ComputedDefinition, c.ComputedExpression, c.DefaultValue, c.ColumnDefault }).Concat(t.CheckConstraints.Select(k => k.Definition))).Where(s => !string.IsNullOrWhiteSpace(s)));
            var before = functions.Where(f => References(tableText, f)).ToList();
            for (var grew = true; grew;)
            {
                grew = false;
                foreach (var f in functions.Where(f => !before.Contains(f)).ToList())
                {
                    if (before.Any(b => References(b.Definition, f))) { before.Add(f); grew = true; }
                }
            }
            var after = functions.Where(f => !before.Contains(f)).Concat(views).ToList();
            return new ProgrammablePlan(Sort(before), Sort(after).Concat(procedures).ToList());
        }

        private static List<SqlModule> Sort(List<SqlModule> modules)
        {
            var ordered = modules.OrderBy(m => m.Schema, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
            var deps = ordered.ToDictionary(m => m, m => ordered.Where(o => o != m && References(m.Definition, o)).ToHashSet());
            var done = new HashSet<SqlModule>();
            var sorted = new List<SqlModule>(ordered.Count);
            while (sorted.Count < ordered.Count)
            {
                // On a cycle (or a false-positive match) fall back to name order instead of looping forever.
                var next = ordered.FirstOrDefault(m => !done.Contains(m) && deps[m].All(done.Contains)) ?? ordered.First(m => !done.Contains(m));
                done.Add(next);
                sorted.Add(next);
            }
            return sorted;
        }

        private static bool References(string? text, SqlModule target) => !string.IsNullOrEmpty(text) && NameRegexes.GetOrAdd(target.Name, n => new Regex($@"(?<![\w@#$])\[?{Regex.Escape(n)}\]?(?![\w$])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).IsMatch(text);
        #endregion

        #region Script
        public static string ScriptCreate(IReadOnlyList<SqlModule> modules, string title)
        {
            if (modules.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            sb.AppendLine("-- ========================================================");
            sb.AppendLine($"-- {title}");
            sb.AppendLine("-- ========================================================");
            // Computed columns, indexed views and filtered indexes need these ON when the module is created.
            sb.AppendLine("SET ANSI_NULLS ON;");
            sb.AppendLine("GO");
            sb.AppendLine("SET QUOTED_IDENTIFIER ON;");
            sb.AppendLine("GO");
            sb.AppendLine();
            foreach (var m in modules)
            {
                if (string.IsNullOrWhiteSpace(m.Definition))
                {
                    sb.AppendLine($"-- SKIPPED {m.Kind.ToString().ToLowerInvariant()} {SqlDdlGenerator.EscapeId(m.Schema)}.{SqlDdlGenerator.EscapeId(m.Name)}: definition not available (encrypted or not loaded).");
                    sb.AppendLine();
                    continue;
                }
                sb.AppendLine(ToCreateOrAlter(m.Definition.Trim()));
                sb.AppendLine("GO");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public static string ScriptDrop(IEnumerable<SqlModule> modules)
        {
            var sb = new StringBuilder();
            foreach (var m in modules.Reverse())
            {
                var keyword = m.Kind switch { ModuleKind.Procedure => "PROCEDURE", ModuleKind.View => "VIEW", _ => "FUNCTION" };
                sb.AppendLine($"DROP {keyword} IF EXISTS {SqlDdlGenerator.EscapeId(m.Schema)}.{SqlDdlGenerator.EscapeId(m.Name)};");
                sb.AppendLine("GO");
            }
            return sb.ToString();
        }

        /// <summary>CREATE PROC/VIEW/FUNCTION/TRIGGER becomes CREATE OR ALTER so the script can be re-run (SQL Server 2016 SP1+). Leading comments are skipped; anything else is returned untouched.</summary>
        public static string ToCreateOrAlter(string definition)
        {
            var i = SkipLeadingTrivia(definition);
            var m = CreateRegex.Match(definition, i);
            return m.Success && m.Index == i ? definition[..i] + "CREATE OR ALTER " + definition[(i + m.Length)..] : definition;
        }

        private static int SkipLeadingTrivia(string s)
        {
            var i = 0;
            while (i < s.Length)
            {
                if (char.IsWhiteSpace(s[i])) i++;
                else if (string.CompareOrdinal(s, i, "--", 0, 2) == 0) { var end = s.IndexOf('\n', i); i = end < 0 ? s.Length : end + 1; }
                else if (string.CompareOrdinal(s, i, "/*", 0, 2) == 0) { var end = s.IndexOf("*/", i + 2, StringComparison.Ordinal); i = end < 0 ? s.Length : end + 2; }
                else break;
            }
            return i;
        }
        #endregion
    }
}
