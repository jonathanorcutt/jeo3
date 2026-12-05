using System.Text;
using JEO3.Generation.Models;
using JEO3.Schema;

namespace JEO3.Code;

/// <summary>Produces one string containing the attribute classes, a GeneratedDbContext and every entity. Entity code comes from TableCodeGenerator.</summary>
public class CodeContextGenerator
{
    private const string NewLine = CodeNaming.NewLine;
    private readonly IDatabaseContext _ctx;
    private readonly List<QueryGenerationResult> _results;
    private readonly CodeGenerationSettings _settings;

    public CodeContextGenerator(IDatabaseContext ctx, List<QueryGenerationResult> results) : this(ctx, results, new CodeGenerationSettings()) { }
    public CodeContextGenerator(IDatabaseContext ctx, List<QueryGenerationResult> results, CodeGenerationSettings settings)
    {
        _ctx = ctx;
        _results = results;
        _settings = settings;
    }

    /// <summary>_results[i] must be the result for _ctx.Tables[i].</summary>
    public string Generate()
    {
        var tables = _ctx.Tables.ToList();
        if (_results.Count != tables.Count) throw new ArgumentException($"Expected one QueryGenerationResult per table ({tables.Count}) in the same order as the context's tables, but got {_results.Count}.");

        var aliases = CodeNaming.BuildTableAliases(tables);
        var allClasses = new List<string>();
        if (_settings.IncludeParentNavigationPropertyAttribute) allClasses.Add(CodeAttributes.GetParentAttributeClass(_settings.Namespace));
        if (_settings.IncludeTableKeyAttributes)
        {
            allClasses.Add(CodeAttributes.GetTableAttributeClass(_settings.Namespace));
            allClasses.Add(CodeAttributes.GetKeyAttributeClass(_settings.Namespace));
        }

        var entries = new List<(string PropertyName, string TypeName, string SchemaName)>();
        var takenProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < tables.Count; i++)
        {
            var table = tables[i];
            var typeName = aliases[(table.SchemaName, table.Name)];
            allClasses.Add(new TableCodeGenerator(_ctx, table, _results, _settings, aliases).GenerateTableCode(_results[i]));

            // Same table name in two schemas would otherwise produce two identically named DbContext properties.
            var property = CodeNaming.Pluralize(typeName);
            if (takenProperties.Contains(property) && !string.IsNullOrWhiteSpace(table.SchemaName)) property = CodeNaming.SanitizeIdentifier(table.SchemaName) + property;
            entries.Add((CodeNaming.MakeUniqueName(property, takenProperties), typeName, table.SchemaName));
        }

        // Each entity block carries its own usings, so the file header only needs what the context class itself uses.
        var sb = new StringBuilder();
        sb.Append("using System;").Append(NewLine).Append("using System.Collections.Generic;").Append(NewLine).Append(NewLine);
        sb.Append(GenerateContextClass(entries));
        foreach (var item in allClasses) sb.Append(item).Append(NewLine);
        return sb.ToString();
    }

    private string GenerateContextClass(List<(string PropertyName, string TypeName, string SchemaName)> entries)
    {
        var sb = new StringBuilder();
        sb.Append($"namespace {_settings.Namespace}{NewLine}{{{NewLine}");
        sb.Append($"\tpublic class GeneratedDbContext{NewLine}\t{{{NewLine}");
        foreach (var entry in entries) sb.Append($"\t\tpublic virtual ICollection<{CodeNaming.QualifiedNamespace(_settings.Namespace, entry.SchemaName)}.{entry.TypeName}> {entry.PropertyName} {{ get; set; }}{NewLine}");
        sb.Append($"\t}}{NewLine}}}{NewLine}");
        return sb.ToString();
    }

    // Kept so existing callers of the old public statics keep compiling.
    public static Dictionary<(string Schema, string Name), string> BuildTableAliases(IEnumerable<ITable> tables) => CodeNaming.BuildTableAliases(tables);
    public static string Pluralize(string name) => CodeNaming.Pluralize(name);
}
