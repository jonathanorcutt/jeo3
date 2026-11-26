using System.Text.RegularExpressions;
using JEO3.Core;
using JEO3.Schema;

namespace JEO3.Code;

/// <summary>Naming and formatting rules shared by every code generator. Keep the rules here so the generators cannot drift apart again.</summary>
public static class CodeNaming
{
    public const string NewLine = "\r\n";
    private static readonly HashSet<string> UninflectedWords = new(StringComparer.OrdinalIgnoreCase) { "Data", "Series", "Species", "Equipment", "Information" };

    #region Identifiers
    public static string SanitizeIdentifier(string? name)
    {
        var clean = Regex.Replace(name ?? string.Empty, @"[^A-Za-z0-9_]", "_");
        if (clean.Length == 0) return "_";
        if (char.IsDigit(clean[0])) clean = "_" + clean;
        if (CSharpReservedKeywords.CSharpKeywords.Contains(clean)) clean = "@" + clean;
        return clean;
    }

    public static string SanitizeFileName(string name) => string.Concat(name.Select(c => c == '.' || c == '-' || Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c));

    /// <summary>Class name for a table. Gets an "Entity" suffix when a column has the same name as the table (a member cannot share its type's name).</summary>
    public static string GetTypeName(ITable table)
    {
        var clean = SanitizeIdentifier(table.Name);
        return table.Columns.Any(c => c.Name == table.Name) ? clean + "Entity" : clean;
    }

    /// <summary>One alias per table, unique within its schema (so "My-Table" and "My_Table" cannot collapse into the same class).</summary>
    public static Dictionary<(string Schema, string Name), string> BuildTableAliases(IEnumerable<ITable> tables)
    {
        var aliases = new Dictionary<(string Schema, string Name), string>();
        var takenBySchema = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var table in tables)
        {
            var schema = table.SchemaName ?? string.Empty;
            if (!takenBySchema.TryGetValue(schema, out var taken)) takenBySchema[schema] = taken = new HashSet<string>(StringComparer.Ordinal);
            aliases[(table.SchemaName!, table.Name)] = MakeUniqueName(GetTypeName(table), taken);
        }
        return aliases;
    }

    public static string QualifiedNamespace(string root, string? schema) => string.IsNullOrWhiteSpace(schema) ? root : $"{root}.{SanitizeIdentifier(schema)}";

    /// <summary>"ManagerID" / "ManagerId" / "manager_id" become "Manager". Does not touch words that merely end in "id" (Paid, Valid) or "GUID".</summary>
    public static string StripIdSuffix(string name)
    {
        if (name.Length <= 2) return name;
        if (name.Length > 3 && name.EndsWith("_id", StringComparison.OrdinalIgnoreCase)) return name[..^3];
        if (name.EndsWith("Id", StringComparison.Ordinal)) return name[..^2];
        if (name.EndsWith("ID", StringComparison.Ordinal) && !char.IsUpper(name[^3])) return name[..^2];
        return name;
    }

    public static string MakeUniqueName(string name, ISet<string> takenNames)
    {
        name = string.IsNullOrWhiteSpace(name) ? "Navigation" : name;
        var candidate = name;
        var suffix = 2;
        while (!takenNames.Add(candidate)) candidate = $"{name}{suffix++}";
        return candidate;
    }
    #endregion

    #region Pluralization
    public static string Pluralize(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        if (UninflectedWords.Contains(name)) return name;
        if (name.EndsWith("y", StringComparison.OrdinalIgnoreCase) && name.Length > 1 && !IsVowel(name[^2])) return name[..^1] + "ies";
        if (name.EndsWith("s", StringComparison.OrdinalIgnoreCase) || name.EndsWith("x", StringComparison.OrdinalIgnoreCase) || name.EndsWith("z", StringComparison.OrdinalIgnoreCase) || name.EndsWith("ch", StringComparison.OrdinalIgnoreCase) || name.EndsWith("sh", StringComparison.OrdinalIgnoreCase)) return name + "es";
        if (name.EndsWith("f", StringComparison.OrdinalIgnoreCase)) return name[..^1] + "ves";
        if (name.EndsWith("fe", StringComparison.OrdinalIgnoreCase)) return name[..^2] + "ves";
        return name + "s";
    }
    private static bool IsVowel(char c) => "aeiouAEIOU".IndexOf(c) >= 0;
    #endregion

    #region Formatting
    /// <summary>Tab-indents every non-blank line, trims trailing whitespace and drops blank lines (so no stray tab-only lines).</summary>
    public static string Indent(string code, int depth)
    {
        var prefix = new string('\t', depth);
        return string.Join(NewLine, code.Split('\n').Select(line => line.TrimEnd('\r', ' ', '\t')).Where(line => line.Length > 0).Select(line => prefix + line));
    }
    #endregion
}
