using System.Text;
using JEO3.Core;
using JEO3.Schema;

namespace JEO3.Generation.DDL
{
    public static class ProcedureModelGenerator
    {
        public static async Task<string> GenerateProcedureModelsAsync(DatabaseContext context)
        {
            var sb = new StringBuilder();

            foreach (var procedure in context.Procedures)
            {
                if (procedure == null) continue;

                var procNameLower = (procedure.Name ?? string.Empty).Trim().ToLowerInvariant();
                bool isCrud = new[] { "insert", "update", "delete" }.Any(v => procNameLower.Contains(v));

                if (!isCrud)
                {
                    var paramList = string.Join(", ", procedure.Parameters.Select(v => $"{v.Name} = NULL"));
                    var query = $"EXEC sys.sp_describe_first_result_set N'EXEC {procedure.SchemaName}.{procedure.Name} {paramList}'";

                    procedure.OutputColumns = (await context.Provider.GetInstances<DescribeFirstResultSet>(query)).ToList();
                    procedure.OutputCSharpDefinition = GenerateDescriptor(procedure.Name, procedure.OutputColumns);

                    sb.AppendLine($"// Name: {procedure.SchemaName}.{procedure.Name}");
                    sb.AppendLine("// Parameters: " + string.Join(", ", procedure.Parameters.Select(v => $"{v.Name}({v.DataType})")));
                    sb.AppendLine("// Output Columns: " + string.Join(", ", procedure.OutputColumns.Select(v => $"{v.name}({v.system_type_name})")));
                    sb.AppendLine(procedure.OutputCSharpDefinition);
                }
                else if (new[] { "insert", "update" }.Any(v => procNameLower.Contains(v)) && procedure.Parameters.Any())
                {
                    var parameters = procedure.Parameters.Select(v => new DescribeFirstResultSet
                    {
                        name = v.Name.TrimStart('@'),
                        system_type_name = v.DataType,
                        column_ordinal = v.Ordinal,
                        is_nullable = v.IsNullable
                    }).ToList();

                    procedure.OutputCSharpDefinition = GenerateDescriptor(procedure.Name, parameters);

                    sb.AppendLine($"// Name: {procedure.SchemaName}.{procedure.Name}");
                    sb.AppendLine("// Parameters: " + string.Join(", ", procedure.Parameters.Select(v => $"{v.Name}({v.DataType}){(v.IsNullable ? " NULL" : string.Empty)}")));
                    sb.AppendLine("// Output Columns: " + string.Join(", ", parameters.Select(v => $"{v.name}({v.system_type_name})")));
                    sb.AppendLine(procedure.OutputCSharpDefinition);
                }
            }

            return sb.ToString();
        }

        public static string GenerateDescriptor(string className, IEnumerable<DescribeFirstResultSet> columns)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"public sealed class {className}");
            sb.AppendLine("{");

            foreach (var c in columns.OrderBy(x => x.column_ordinal))
            {
                var type = SQLTypeMapper.SqlTypeToClr(c.system_type_name, c.is_nullable.GetValueOrDefault());
                sb.AppendLine($"    public {type} {c.name} {{ get; init; }}");
            }

            sb.AppendLine("}");
            return sb.ToString();
        }
    }
}
