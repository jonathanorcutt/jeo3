using System.Text;
using System.Text.RegularExpressions;
using JEO3.Core;
using JEO3.Extensions;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Schema;

namespace JEO3.Code
{
    public sealed class TableCodeGenerator
    {
        #region Properties
        private Dictionary<(string Schema, string Name), string> tableAliases { get; set; } = [];
        private ITable _table;
        private CodeGenerationSettings _settings;
        private IDatabaseContext _ctx;
        #endregion

        #region Initialization
        public TableCodeGenerator(IDatabaseContext context, ITable table, CodeGenerationSettings settings)
        {
            _ctx = context;
            _settings = settings;
            _table = table;
        }
        #endregion

        #region Generate - TODO: Consolidate Overlap Between This And ContectCodeGenerator.cs

        public string GenerateTableCode(QueryGenerationResult result)
        {
            try
            {
                tableAliases = _ctx.Tables
                    .ToDictionary(t => (t.SchemaName, t.Name), t => t.Columns.Any(c => c.Name == t.Name) ? t.Name.Replace(".", "_") + "Entity" : t.Name.Replace(".", "_"));
                string replaceBad(string s) { return s.Replace(new string[] { ".", "-" }, "_"); }
                string StripIdSuffix(string name)
                {
                    if (name.EndsWith("ID", StringComparison.OrdinalIgnoreCase))
                        return name[..^2];

                    return name;
                }

                string GetUniqueName(string name, HashSet<string> taken)
                {
                    var candidate = name;
                    if (taken.Contains(candidate))
                    {
                        candidate += "Nav";
                        var suffix = 2;
                        while (taken.Contains(candidate))
                            candidate = name + "Nav" + suffix++;
                    }

                    taken.Add(candidate);
                    return candidate;
                }

                var usings = GetUsings(_table);
                var nsDeclaration = GetNamespaceProperty(_table);
                var cls = GetTableProperty(_table, result);
                var columns = _table.Columns.Select(v => GetColumnProperty(v)).ToList();

                var sb = new StringBuilder();

                // Namespace
                sb.Append($"{nsDeclaration}\r\n{{\r\n");

                // Usings
                sb.Append(Indent($"using {_settings.Namespace};", 1, true)).Append("\r\n");

                if (!string.IsNullOrWhiteSpace(usings))
                {
                    sb.Append(Indent(usings, 1, true)).Append("\r\n\r\n");
                }

                // Class and columns
                sb.Append($"{Indent(cls, 1, true).TrimEnd('\t')}").Append(Indent(string.Join("\r\n", columns), 2, true)).Append("\r\n\r\n");

                var takenNames = new HashSet<string>(_table.Columns.Select(c => c.Name));

                // Parent navigation properties. One navigation per FK relationship. ParentTable = PK side. ReferencedTable = FK-holding side.
                if (_settings.IncludeParentNavigationProperties)
                {
                    var parentRelations = _table.ParentRelations;

                    var parentNavLines = parentRelations.Where(v => v.ParentTable != null).Select(v =>
                        {
                            var parent = v.ParentTable!;
                            var typeName = tableAliases[(parent.SchemaName, parent.Name)];
                            var propName = typeName;

                            // Multiple FKs to the same parent table must have distinct navigation names.
                            var multipleRelations = parentRelations.Count(x =>
                                x.ParentTable != null &&
                                x.ParentTable.SchemaName == parent.SchemaName &&
                                x.ParentTable.Name == parent.Name) > 1;

                            if (multipleRelations)
                            {
                                // ReferencedColumnName is the local FK column
                                var localColumnName = v.ColumnPairs.FirstOrDefault()?.ReferencedColumnName;

                                if (!string.IsNullOrWhiteSpace(localColumnName))
                                    propName = replaceBad(StripIdSuffix(localColumnName));
                            }

                            propName = GetUniqueName(propName, takenNames);
                            return $"public virtual {_settings.Namespace}.{parent.SchemaName}.{typeName} {propName} {{ get; set; }}";
                        }).ToList();

                    if (_settings.IncludeParentNavigationPropertyAttribute && parentNavLines.Count > 0)
                    {
                        sb.Append(Indent("[JeoParent]", 2, true)).Append("\r\n");
                    }

                    sb.Append(Indent(string.Join("\r\n", parentNavLines), 2, true)).Append("\r\n");
                }

                // Child navigation properties One collection per FK relationship. Do NOT SelectMany(ColumnPairs): composite FKs represent one relationship, not multiple relationships.
                var childRelations = _table.ChildRelations;
                var childNavLines = childRelations.Where(v => v.ReferencedTable != null)
                    .Select(v =>
                    {
                        try
                        {
                            var child = v.ReferencedTable!;
                            var typeName = tableAliases[(child.SchemaName, child.Name)];

                            var propName = replaceBad(child.Name) + "s";
                            var multipleRelations = childRelations.Count(x =>
                                x.ReferencedTable != null &&
                                x.ReferencedTable.SchemaName == child.SchemaName &&
                                x.ReferencedTable.Name == child.Name) > 1;

                            if (multipleRelations)
                            {
                                var localColumnName = v.ColumnPairs.FirstOrDefault()?.ReferencedColumnName;

                                if (!string.IsNullOrWhiteSpace(localColumnName))
                                {
                                    propName =
                                        replaceBad(StripIdSuffix(localColumnName)) +
                                        replaceBad(child.Name) + "s";
                                }
                            }

                            propName = GetUniqueName(propName, takenNames);

                            return $"public virtual ICollection<{_settings.Namespace}.{child.SchemaName}.{typeName}> {propName} {{ get; set; }}";
                        }
                        catch (Exception ex)
                        {
                            return "// SKIPPING: Likely UDT Issue: " + ex.Message;
                        }
                    }).ToList();

                sb.Append(Indent(string.Join("\r\n", childNavLines), 2, true)).Append(Indent("\r\n}", 1, true).TrimEnd('\n')).Append("\r\n}".TrimEnd('\n'));

                var code = string.Join("\r\n", sb.ToString().Split('\n').Select(v => v.TrimEnd()).Where(v => v != string.Empty)) + "\r\n\r\n";
                return code;
            }
            catch (Exception ex)
            {
                return $" EXCEPTION: {_table.Name}: {ex}";
            }
        }

        public GeneratedClassCode GenerateTableModule(QueryGenerationResult result)
        {
            var code = GenerateTableCode(result);
            var namespaceName = $"{_settings.Namespace}.{_table.SchemaName}";
            var properTableName = _table.Columns.Any(v => v.Name == _table.Name) ? _table.Name + "Entity" : _table.Name;
            var className = properTableName.Replace(".", "_");

            var usingNamespaces = new List<string>
            {
                _settings.Namespace
            };

            usingNamespaces.AddRange(
                GetUsings(_table)
                    .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
                    .Select(v => v.Trim())
                    .Where(v => v.StartsWith("using ", StringComparison.Ordinal))
                    .Select(v => v.Substring(6).TrimEnd(';').Trim()));

            usingNamespaces = usingNamespaces.Distinct().ToList();

            return new GeneratedClassCode(namespaceName, className, usingNamespaces, code);
        }

        public GeneratedNamespaceCode GenerateTableNamespaceModule(QueryGenerationResult result)
        {
            var module = GenerateTableModule(result);

            return new GeneratedNamespaceCode(module.Namespace, module.UsingNamespaces, [module]);
        }

        public string GenerateTableAnnotationOnly(QueryGenerationResult result, string prefix = "// ")
        {
            try
            {
                tableAliases = _ctx.Tables.ToDictionary(
                    t => (t.SchemaName, t.Name),
                    t => t.Columns.Any(c => c.Name == t.Name) ? t.Name.Replace(".", "_") + "Entity" : t.Name.Replace(".", "_"));

                var usings = GetUsings(_table, prefix);
                return GetTableAnnotations(_table, result, prefix);
            }
            catch (Exception ex)
            {
                return "Error Generating Table Annotation";
            }
        }

        private string GenerateTableHeaderCode(QueryGenerationResult result, bool includeUsings = true, string prefix = "// ")
        {
            try
            {
                tableAliases = _ctx.Tables.ToDictionary(
                    t => (t.SchemaName, t.Name),
                    t => t.Columns.Any(c => c.Name == t.Name) ? t.Name.Replace(".", "_") + "Entity" : t.Name.Replace(".", "_"));

                var usings = includeUsings ? GetUsings(_table) : string.Empty;
                var ns = $"{usings}\r\n\r\n{GetNamespaceProperty(_table)}";
                return $"{ns}\r\n{GetTableProperty(_table, result)}";
            }
            catch (Exception ex)
            {
                return "Error Generating Table Annotation";
            }
        }

        private string GetUsings(ITable tbl, string prefix = "")
        {
            var usings = tbl.ChildRelations
                .Select(v => $"{prefix}using {_settings.Namespace}.{v.ColumnPairs.First().ReferencedColumn?.SchemaName};")
                .Concat(tbl.ParentRelations.Select(v => $"{prefix}using {_settings.Namespace}.{v.ColumnPairs.First().ParentColumn?.SchemaName};"))
                .Distinct()
                .Where(v => v != $"{prefix}using {_settings.Namespace}.{tbl.SchemaName};");

            return string.Join("\r\n", usings);
        }

        private string GetNamespaceProperty(ITable tbl)
        {
            return $"namespace {_settings.Namespace}.{tbl.SchemaName}";
        }

        public string GetTableProperty(ITable tbl, QueryGenerationResult result, bool isCode = true)
        {
            var properTableName = tbl.Columns.Any(v => v.Name == tbl.Name) ? tbl.Name + "Entity" : tbl.Name;
            var cls = (_settings.IncludeTableMetadata ? $"{GetTableAnnotations(tbl, result)}" : string.Empty) + "\r\n";
            if (_settings.IncludeTableKeyAttributes)
            {
                cls += $"[JeoTable(Schema = \"{tbl.SchemaName}\", Name = \"{tbl.Name}\")]\r\npublic class {properTableName.Replace(".", "_")}\r\n{{\r\n";
            }
            else if (isCode)
            {
                cls += $"public class {properTableName.Replace(".", "_")}\r\n{{\r\n";
            }
            return cls;
        }

        public string GetTableAnnotations(ITable tbl, QueryGenerationResult result, string prefix = "// ")
        {
            var coverage = CoverageCalculator.CalculateCoverage(tbl, _ctx.Tables, _ctx.Relations);
            const int padding = 20;
            var properTableName = tbl.Columns.Any(v => v.Name == tbl.Name) ? tbl.Name + "Entity" : tbl.Name;

            var sb = new StringBuilder();
            var tblName = $"{prefix}{tbl.SchemaName}.{tbl.Name}";
            sb.Append($"{tblName}\r\n"); // + "".PadRight(Math.Max(0, 23 - tblName.Length), ' ')+ $" (object_id = {tbl.ObjectId})\r\n");//
            sb.Append($"{prefix}{"Created Date:".PadRight(padding, ' ')}{tbl.CreatedDate.ToString()}  -  Last Modified: {tbl.DateLastModified.ToString()}\r\n");
            sb.Append($"{prefix}Columns: {tbl.Columns.Count}" + "".PadRight(11 - tbl.Columns.Count.ToString().Length, ' ') + $"Rows:{tbl.Rows}\r\n");//  -  Created Date: {tbl.CreatedDate.ToString()}  -  Last Modified: {tbl.DateLastModified.ToString()}\r\n");

            if (tbl.ParentRelations.Count > 0)
                sb.Append($"{prefix}{"Parents:".PadRight(padding, ' ')}{string.Join(", ", tbl.ParentRelations.Select(v => "(" + string.Join(", ", v.ColumnPairs.Select(x => (x.ParentTableName + "." + x.ParentColumnName) ?? string.Empty)) + ")"))}\r\n");

            if (tbl.ChildRelations.Count > 0)
                sb.Append($"{prefix}{"Children:".PadRight(padding, ' ')}{string.Join(", ", tbl.ChildRelations.Select(v => "(" + string.Join(", ", v.ColumnPairs.Select(x => (x.ReferencedTableName + "." + x.ReferencedColumnName) ?? string.Empty)) + ")"))}\r\n");

            if (tbl.ForeignKeys.Count > 0)
                sb.Append($"{prefix}{"Foreign Keys:".PadRight(padding, ' ')}{string.Join(", ", tbl.ForeignKeys.Select(v => "(" + string.Join(", ", v.ColumnPairs.Select(x => x.ReferencedColumnName)) + ")"))}\r\n");

            if (tbl.Indexes.Count > 0)
                sb.Append($"{prefix}{"Indexes:".PadRight(padding, ' ')}{string.Join(", ", tbl.Indexes.Select(v => "(" + string.Join(", ", v.KeyColumns.Select(x => x.Name)) + ")"))}\r\n");

            if (tbl.MissingIndexes.Count > 0)
                sb.Append($"{prefix}{"Missing Indexes:".PadRight(padding, ' ')}{string.Join(", ", tbl.MissingIndexes.Select(v => v.SuggestedKeyColumns + ", " + v.IncludedColumns) + ")")}\r\n");

            if (result.Metrics.AverageTraversalDepth > 1)
                sb.Append($"{prefix}Average Depth:      {Math.Round(result.Metrics.AverageTraversalDepth, 5)}\r\n");

            if (result.ExecutionNodes?.Count >= 2)
                sb.Append($"{prefix}Linear Unique Table Join Count: {result.ExecutionNodes?.Count}  -  Total Reach: {coverage.ReachableTableCount}  ({coverage.ReachablePercentage}%)\r\n");

            sb.Append($"{prefix}Connected Tables:   {coverage.ReachableTables.Count}  -  Disconnected Tables: {coverage.DisconnectedTables.Count}");
            return sb.ToString();
        }

        private string GetColumnProperty(IColumn col)
        {
            var isUDT = col.SystemTypeId != col.UserTypeId || col.SystemTypeId == 240;
            if (col.SystemDataType?.Length == 0 && (isUDT))
            {
                return $"// SKIPPED [UserDefined/Unmapped]: {col.Name} - UserTypeName={col.UserTypeName}, UserTypeId={col.UserTypeId}, SystemTypeId={col.SystemTypeId}, SystemDataType={col.SystemDataType}";
            }
            var determinedCType = SQLTypeMapper.SqlTypeToClr(col.DataType, col.IsNullable);
            determinedCType = determinedCType == "object" ? SQLTypeMapper.SqlTypeToClr(col.SystemDataType, col.IsNullable) : determinedCType;

            var prop = new StringBuilder();
            if (_settings.IncludeTableKeyAttributes)
            {
                var isKey = col.IsPrimaryKey || col.IsForeignKey;
                if (isKey)
                {
                    prop.Append("[JeoKey(").Append(col.IsPrimaryKey ? "IsPrimaryKey=true" : "IsForeignKey=true").Append(col.IsGenerated ? ", IsDbGenerated=true" : "").Append(")]\r\n");
                }
            }
            prop.Append($"public {determinedCType} {SanitizeIdentifier(col.Name)} {{ get; set; }} " + $"{(isUDT ? "// UDT Type: " + col.DataType : "")}"); return prop.ToString();
        }
        #endregion

        #region Helpers
        private string Indent(string code, int depth, bool trimEnd) { var lines = code.Split('\n').Select(v => v.Replace("\r", "")).ToList(); for (var i = 0; i < depth; i++) { for (var x = 0; x < lines.Count; x++) { lines[x] = "\t" + lines[x]; } } var val = string.Join("\r\n", lines); if (trimEnd) { val = val.Trim(' ', '\r', '\n'); } return val; }
        private string SanitizeIdentifier(string name) { var clean = Regex.Replace(name, @"[^A-Za-z0-9_]", ""); if (clean.Length > 0 && char.IsDigit(clean[0])) clean = "_" + clean; if (CSharpReservedKeywords.CSharpKeywords.Contains(clean)) clean = "@" + clean; return clean; }
        #endregion
    }
}