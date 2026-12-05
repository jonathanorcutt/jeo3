using System.Text;
using JEO3.Core;
using JEO3.Extensions;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Schema;

namespace JEO3.Code;

/// <summary>The single owner of per-table C# generation. ContextCodeGenerator (files) and CodeContextGenerator (one-file bundle) both delegate here.</summary>
public sealed class TableCodeGenerator
{
    #region Constants
    private const string NewLine = CodeNaming.NewLine;
    private const string Accessor = "{ get; set; }";
    // Verify these three against CodeAttributes.Get*AttributeClass so generated code references attributes that actually exist.
    private const string TableAttribute = "JeoTable";
    private const string KeyAttribute = "JeoKey";
    private const string ParentAttribute = "JeoParent";
    #endregion

    #region State
    private readonly IDatabaseContext _ctx;
    private readonly ITable _table;
    private readonly List<QueryGenerationResult> _results;
    private readonly CodeGenerationSettings _settings;
    private readonly IReadOnlyDictionary<(string Schema, string Name), string> _aliases;
    #endregion

    #region Initialization
    public TableCodeGenerator(IDatabaseContext context, ITable table, List<QueryGenerationResult> results, CodeGenerationSettings settings) : this(context, table, results, settings, CodeNaming.BuildTableAliases(context.Tables)) { }
    /// <summary>Preferred: build the alias map once with CodeNaming.BuildTableAliases and share it across tables.</summary>
    public TableCodeGenerator(IDatabaseContext context, ITable table, List<QueryGenerationResult> results, CodeGenerationSettings settings, IReadOnlyDictionary<(string Schema, string Name), string> aliases)
    {
        _ctx = context;
        _table = table;
        _results = results;
        _settings = settings;
        _aliases = aliases;
    }
    #endregion

    #region Entry Points
    public string GenerateTableCode(QueryGenerationResult result)
    {
        try
        {
            var typeName = TypeNameOf(_table);
            // Navigation names must not collide with scalar properties or with the enclosing class name (CS0542).
            var taken = new HashSet<string>(_table.Columns.Select(c => CodeNaming.SanitizeIdentifier(c.Name)), StringComparer.OrdinalIgnoreCase) { typeName };
            var parents = _settings.IncludeParentNavigationProperties ? BuildParentNavigation(taken) : new List<ParentEntity>();
            var children = BuildChildNavigation(taken);
            var parentsOnBottom = _settings.ParentNavigationPropertyPosition == CodePlacementPosition.Bottom;

            var sb = new StringBuilder();
            sb.Append($"namespace {CodeNaming.QualifiedNamespace(_settings.Namespace, _table.SchemaName)}{NewLine}{{{NewLine}");
            AppendBlock(sb, string.Join(NewLine, GetUsings(_table).Prepend(_settings.Namespace).Select(u => $"using {u};")), 1);
            AppendBlock(sb, GetTableProperty(_table, result), 1);
            AppendBlock(sb, string.Join(NewLine, _table.Columns.Select(v => GetColumnProperty(v, parents))), 2);
            if (!parentsOnBottom) AppendBlock(sb, string.Join(NewLine, parents.Select(v => v.Definition)), 2);
            AppendBlock(sb, string.Join(NewLine, children), 2);
            if (parentsOnBottom) AppendBlock(sb, string.Join(NewLine, parents.Select(v => v.Definition)), 2);
            AppendBlock(sb, "}", 1);
            sb.Append('}').Append(NewLine).Append(NewLine);
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"// GENERATION ERROR: {_table.SchemaName}.{_table.Name}{NewLine}" + string.Join(NewLine, ex.ToString().Split('\n').Select(line => "// " + line.TrimEnd('\r'))) + NewLine;
        }
    }

    public GeneratedClassCode GenerateTableModule(QueryGenerationResult result)
    {
        var code = GenerateTableCode(result);
        var namespaceName = CodeNaming.QualifiedNamespace(_settings.Namespace, _table.SchemaName);
        var usingNamespaces = GetUsings(_table).Prepend(_settings.Namespace).Distinct().ToList();
        return new GeneratedClassCode(namespaceName, TypeNameOf(_table), usingNamespaces, code);
    }

    public GeneratedNamespaceCode GenerateTableNamespaceModule(QueryGenerationResult result)
    {
        var module = GenerateTableModule(result);
        return new GeneratedNamespaceCode(module.Namespace, module.UsingNamespaces, [module]);
    }

    public string GenerateTableAnnotationOnly(QueryGenerationResult result, string prefix = "// ")
    {
        try { return GetTableAnnotations(_table, result, prefix); }
        catch (Exception ex) { return $"{prefix}Error generating table annotation: {ex.Message.ReplaceLineEndings(" ")}"; }
    }
    #endregion

    #region Header
    public string GetTableProperty(ITable tbl, QueryGenerationResult result, bool isCode = true)
    {
        var lines = new List<string>();
        if (_settings.IncludeTableMetadata) lines.Add(GetTableAnnotations(tbl, result));
        if (isCode)
        {
            // The attribute class is only generated when IncludeTableKeyAttributes is on, so only reference it then.
            if (_settings.IncludeTableKeyAttributes) lines.Add($"[{TableAttribute}(Schema = \"{Literal(tbl.SchemaName)}\", Name = \"{Literal(tbl.Name)}\")]");
            lines.Add($"public class {TypeNameOf(tbl)}");
            lines.Add("{");
        }
        return string.Join(NewLine, lines);
    }

    public string GetTableAnnotations(ITable tbl, QueryGenerationResult result, string prefix = "// ")
    {
        const int padding = 20;
        var coverage = CoverageCalculator.CalculateCoverage(tbl, _ctx.Tables, _ctx.Relations);
        var lines = new List<string>
        {
            $"{prefix}{tbl.SchemaName}.{tbl.Name}",
            $"{prefix}{"Created Date:".PadRight(padding)}{tbl.CreatedDate}  -  Last Modified: {tbl.DateLastModified}",
            $"{prefix}Columns: {tbl.Columns.Count}" + "".PadRight(Math.Max(1, 11 - tbl.Columns.Count.ToString().Length)) + $"Rows:{tbl.Rows}"
        };
        void AddList(string label, IEnumerable<string> items) { var values = items.ToList(); if (values.Count > 0) lines.Add($"{prefix}{label.PadRight(padding)}{string.Join(", ", values)}"); }
        string Group(IEnumerable<string> parts) => "(" + string.Join(", ", parts) + ")";

        AddList("Parents:", tbl.ParentRelations.Select(r => Group(r.ColumnPairs.Select(p => $"{p.ParentTableName}.{p.ParentColumnName}"))));
        AddList("Children:", tbl.ChildRelations.Select(r => Group(r.ColumnPairs.Select(p => $"{p.ReferencingTableName}.{p.ReferencingColumnName}"))));
        AddList("Foreign Keys:", tbl.ForeignKeys.Select(k => Group(k.ColumnPairs.Select(p => p.ReferencingColumnName))));
        AddList("Indexes:", tbl.Indexes.Select(i => Group(i.KeyColumns.Select(c => c.Name))));
        AddList("Missing Indexes:", tbl.MissingIndexes.Select(m => $"({m.SuggestedKeyColumns}, {m.IncludedColumns})"));

        if (result.Metrics.AverageTraversalDepth > 1) lines.Add($"{prefix}{"Average Depth:".PadRight(padding)}{Math.Round(result.Metrics.AverageTraversalDepth, 5)}");
        var joinCount = result.Tracker.Nodes?.Count ?? 0;
        if (joinCount >= 2) lines.Add($"{prefix}Linear Unique Table Join Count: {joinCount}  -  Total Reach: {coverage.ReachableTableCount}  ({coverage.ReachablePercentage}%)");
        lines.Add($"{prefix}{"Connected Tables:".PadRight(padding)}{coverage.ReachableTables.Count}  -  Disconnected Tables: {coverage.DisconnectedTables.Count}");
        return string.Join(NewLine, lines);
    }
    #endregion

    #region Columns
    private string GetColumnProperty(IColumn column, List<ParentEntity> parents)
    {
        var isUDT = column.SystemTypeId != column.UserTypeId || column.SystemTypeId == 240;
        var isUnmappable = column.SystemDataType?.Length == 0 && isUDT;
        // if (isUnmappable) return $"// SKIPPED [UserDefined/Unmapped]: {column.Name} - UserTypeName={column.UserTypeName}, UserTypeId={column.UserTypeId}, SystemTypeId={column.SystemTypeId}, SystemDataType={column.SystemDataType}";
        var skipAnnotation = (!isUnmappable) ? string.Empty : $"// SKIPPED [UserDefined/Unmapped]: {column.Name} - UserTypeName={column.UserTypeName}, UserTypeId={column.UserTypeId}, SystemTypeId={column.SystemTypeId}, SystemDataType={column.SystemDataType}";

        var property = string.Empty;
        if (_settings.IncludeTableKeyAttributes && (column.IsPrimaryKey || column.IsForeignKey))
        {
            var attributes = new List<string>();
            if (column.IsPrimaryKey) attributes.Add("IsPrimaryKey=true");
            if (column.IsForeignKey)
            {
                var parent = column.ForeignKeys.Join(parents, fk => new { Schema = fk.ParentTable.SchemaName, Name = fk.ParentTable.Name }, p => new { Schema = p.Schema, Name = p.TableName }, (fk, p) => new { FK = fk, Parent = p }).FirstOrDefault();
                attributes.Add("IsForeignKey=true");
                if (parent != null)
                {
                    attributes.Add($"ParentPropertyName={parent.Parent.PropertyName}");
                }
            }
            if (column.IsIdentity) attributes.Add("IsDbGenerated=true");
            property += $"[{KeyAttribute}({string.Join(", ", attributes)})]{NewLine}";
        }

        var determinedCType = SQLTypeMapper.SqlTypeToClr(column.DataType, column.IsNullable);
        determinedCType = determinedCType == "object" ? SQLTypeMapper.SqlTypeToClr(column.SystemDataType, column.IsNullable) : determinedCType;
        var computed = column.IsComputed ? $"public {determinedCType} {CodeNaming.SanitizeIdentifier(column.Name)} " + "{ get { throw new NotSupportedException(\"Computed Columns Currently Unsupported\"); } } " + "// Computed Definition: " + column.ComputedDefinition + $"{(isUDT ? " - UDT Type: " + column.DataType : "")}" + "\r\n" : "";
        var normalProperty = $"public {determinedCType} {CodeNaming.SanitizeIdentifier(column.Name)} {Accessor} {(isUDT ? "// UDT Type: " + column.DataType : "")}";
        if (skipAnnotation.Length > 0)
        {
            property += $"public {determinedCType} {CodeNaming.SanitizeIdentifier(column.Name)} {{ get {{ throw new NotSupportedException(\"Computed Columns Currently Unsupported\"); }} }}" + skipAnnotation;
        }
        else if (computed.Length == 0)
        {
            property += normalProperty;
        }
        else
        {
            property += computed;
        }
        return property;
    }
    #endregion

    #region Navigation
    internal record ParentEntity(string Schema, string TableName, string TypeName, string PropertyName, string Definition);
    // ParentTable = PK side. ReferencingTable = FK-holding side. One navigation per relationship.
    private List<ParentEntity> BuildParentNavigation(ISet<string> taken)
    {
        var relations = _table.ParentRelations.Where(r => r.ParentTable != null).ToList();

        //var results = _results.Where(v => v.Tracker.Nodes.Any(x => x.TableObjectId == _table.ObjectId)).ToList();
        //var nodes = _results.SelectMany(v => v.Tracker.Nodes).ToList();
        //var objectId = new int?[] { _table.ObjectId };
        //var resultsNodes = nodes
        //    .Join(objectId, n => n.TableObjectId, o => o, (n, o) => n)
        //    .GroupBy(v => v.Relationship?.ParentTable?.Name ?? "").Select(v => new 
        //    { 
        //        ObjectId = v.FirstOrDefault()?.Table?.ObjectId ?? null, 
        //        Count = v.Count() 
        //    })
        //    .Where(v => v.ObjectId != null)
        //    .OrderByDescending(v => v.Count).ToList();
        //var parentNode = relations.FirstOrDefault(v => v.ObjectId == resultsNodes.FirstOrDefault()?.ObjectId);

        var lines = new List<ParentEntity>();
        //if (parentNode == null)
        //{
            foreach (var relation in relations)
            {
                var parent = relation.ParentTable!;
                var name = TypeNameOf(parent);
                // Several FKs to one parent, or a self-reference (property would equal the class name), need a name derived from the FK column.
                if (IsSameTable(parent, _table) || relations.Count(x => IsSameTable(x.ParentTable!, parent)) > 1)
                {
                    var local = relation.ColumnPairs.FirstOrDefault()?.ReferencingColumnName;
                    if (!string.IsNullOrWhiteSpace(local)) name = CodeNaming.SanitizeIdentifier(CodeNaming.StripIdSuffix(local));
                }
                var typeName = QualifiedTypeName(parent);
                var propertyName = CodeNaming.MakeUniqueName(name, taken);
                var declaration = $"public virtual {typeName} {propertyName} {Accessor}";
                // The attribute only applies to the member directly below it, so every parent property gets its own.
                lines.Add(new ParentEntity(parent.SchemaName, parent.Name, typeName, propertyName, _settings.IncludeParentNavigationPropertyAttribute ? $"[{ParentAttribute}]{NewLine}{declaration}" : declaration));
            }
        //}
        //else
        //{
        //    var relation = relations.FirstOrDefault(v => v.ObjectId == parentNode.ParentTable.ObjectId);
        //    var parent = relation.ParentTable;
        //    var name = TypeNameOf(parent);
        //    // Several FKs to one parent, or a self-reference (property would equal the class name), need a name derived from the FK column.
        //    if (IsSameTable(parent, _table) || relations.Count(x => IsSameTable(x.ParentTable!, parent)) > 1)
        //    {
        //        var local = relation.ColumnPairs.FirstOrDefault()?.ReferencingColumnName;
        //        if (!string.IsNullOrWhiteSpace(local)) name = CodeNaming.SanitizeIdentifier(CodeNaming.StripIdSuffix(local));
        //    }
        //    var typeName = QualifiedTypeName(parent);
        //    var propertyName = CodeNaming.MakeUniqueName(name, taken);
        //    var declaration = $"public virtual {typeName} {propertyName} {Accessor}";
        //    // The attribute only applies to the member directly below it, so every parent property gets its own.
        //    lines.Add(new ParentEntity(parent.SchemaName, parent.Name, typeName, propertyName, _settings.IncludeParentNavigationPropertyAttribute ? $"[{ParentAttribute}]{NewLine}{declaration}" : declaration));
        //}
        return lines;
    }

    // One collection per FK relationship. Do NOT SelectMany(ColumnPairs): a composite FK is one relationship, not several.
    private List<string> BuildChildNavigation(ISet<string> taken)
    {
        var relations = _table.ChildRelations.Where(r => r.ReferencingTable != null).ToList();
        var lines = new List<string>();
        foreach (var relation in relations)
        {
            try
            {
                var child = relation.ReferencingTable!;
                var name = CodeNaming.SanitizeIdentifier(child.Name) + "s";
                if (relations.Count(x => IsSameTable(x.ReferencingTable!, child)) > 1)
                {
                    var local = relation.ColumnPairs.FirstOrDefault()?.ReferencingColumnName;
                    if (!string.IsNullOrWhiteSpace(local)) name = CodeNaming.SanitizeIdentifier(CodeNaming.StripIdSuffix(local)) + CodeNaming.SanitizeIdentifier(child.Name) + "s";
                }
                lines.Add($"public virtual ICollection<{QualifiedTypeName(child)}> {CodeNaming.MakeUniqueName(name, taken)} {Accessor}");
            }
            catch (Exception ex) { lines.Add("// SKIPPING: Likely UDT Issue: " + ex.Message.ReplaceLineEndings(" ")); }
        }
        return lines;
    }

    /// <summary>Namespaces (without the "using" keyword) for every schema this table's navigation properties point at, excluding its own.</summary>
    private List<string> GetUsings(ITable tbl)
    {
        var current = CodeNaming.QualifiedNamespace(_settings.Namespace, tbl.SchemaName);
        return tbl.ChildRelations.Select(r => r.ReferencingTable?.SchemaName)
            .Concat(tbl.ParentRelations.Select(r => r.ParentTable?.SchemaName))
            .Where(schema => !string.IsNullOrWhiteSpace(schema))
            .Select(schema => CodeNaming.QualifiedNamespace(_settings.Namespace, schema))
            .Where(ns => ns != current && ns != _settings.Namespace)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(ns => ns, StringComparer.Ordinal)
            .ToList();
    }
    #endregion

    #region Helpers
    private string TypeNameOf(ITable table) => _aliases.TryGetValue((table.SchemaName, table.Name), out var alias) ? alias : CodeNaming.GetTypeName(table);
    private string QualifiedTypeName(ITable table) => $"{CodeNaming.QualifiedNamespace(_settings.Namespace, table.SchemaName)}.{TypeNameOf(table)}";
    private static bool IsSameTable(ITable a, ITable b) => a.SchemaName == b.SchemaName && a.Name == b.Name;
    private static string Literal(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    private static void AppendBlock(StringBuilder sb, string block, int depth)
    {
        var indented = CodeNaming.Indent(block, depth);
        if (indented.Length > 0) sb.Append(indented).Append(NewLine);
    }
    #endregion
}
