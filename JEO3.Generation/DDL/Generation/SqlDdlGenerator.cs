using System.Text;
using JEO3.Generation.Models;
using JEO3.Schema;

namespace JEO3.Generation.DDL
{
    public static class SqlDdlGenerator
    {
        private static readonly HashSet<string> BuiltInSchemas = new(StringComparer.OrdinalIgnoreCase)
        {
            "dbo", "guest", "INFORMATION_SCHEMA", "sys",
            "db_owner", "db_accessadmin", "db_securityadmin", "db_ddladmin",
            "db_backupoperator", "db_datareader", "db_datawriter",
            "db_denydatareader", "db_denydatawriter"
        };

        #region Database & Schema Scripts
        public static string ScriptCreateDatabase(IDatabase database)
        {
            var schemaNames = database.Schemas.Select(s => s.Name).ToList();
            var allTables = database.Schemas
                .SelectMany(s => s.Tables)
                .Where(t => !t.IsView && !t.IsSystemObject)
                .ToList();

            return ScriptCreateTables(allTables, schemaNames, null, ProgrammableObjects.From(database.Schemas));
        }
        public static string ScriptDropAndCreateDatabase(IDatabase database)
        {
            var schemaNames = database.Schemas.Select(s => s.Name).ToList();
            var allTables = database.Schemas
                .SelectMany(s => s.Tables)
                .Where(t => !t.IsView && !t.IsSystemObject)
                .ToList();

            return ScriptDropAndCreateTables(allTables, schemaNames, null, ProgrammableObjects.From(database.Schemas));
        }
        public static string ScriptCreateSchema(ISchema schema)
        {
            var tables = schema.Tables
                .Where(t => !t.IsView && !t.IsSystemObject)
                .ToList();

            return ScriptCreateTables(tables, new[] { schema.Name }, null, ProgrammableObjects.From(new[] { schema }));
        }
        public static string ScriptDropAndCreateSchema(ISchema schema)
        {
            var tables = schema.Tables
                .Where(t => !t.IsView && !t.IsSystemObject)
                .ToList();

            return ScriptDropAndCreateTables(tables, new[] { schema.Name }, null, ProgrammableObjects.From(new[] { schema }));
        }
        public static string ScriptCreateTables(IEnumerable<ITable> tables, IEnumerable<string>? schemaNames = null, IEnumerable<IUserDefinedType>? userDefinedTypes = null, ProgrammableObjects? programmables = null)
        {
            var tableList = TopologicalSortTables(tables.ToList());
            var udts = SqlUdtGenerator.Collect(tableList, userDefinedTypes);
            var plan = SqlProgrammabilityGenerator.Plan(tableList, programmables);
            var sb = new StringBuilder();

            // 1. Custom Schemas
            var schemasToCreate = (schemaNames ?? tableList.Select(t => t.SchemaName)).Concat(SqlUdtGenerator.GetSchemas(udts))
                .Where(s => !string.IsNullOrWhiteSpace(s) && !BuiltInSchemas.Contains(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s);

            foreach (var schemaName in schemasToCreate)
            {
                var escaped = EscapeId(schemaName);
                sb.AppendLine($"IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schemaName.Replace("'", "''")}')");
                sb.AppendLine($"    EXEC(N'CREATE SCHEMA {escaped}');");
                sb.AppendLine("GO");
                sb.AppendLine();
            }

            // User-defined types (alias, table and CLR) must exist before the tables that use them.
            sb.Append(SqlUdtGenerator.ScriptCreateTypes(udts));
            // Functions used by computed columns, defaults and checks must exist before CREATE TABLE.
            sb.Append(SqlProgrammabilityGenerator.ScriptCreate(plan.BeforeTables, "Functions used by table definitions"));

            // 2. Tables, Defaults, Check Constraints, and Indexes
            foreach (var table in tableList)
            {
                sb.AppendLine($"-- ========================================================");
                sb.AppendLine($"-- Table: [{table.SchemaName}].[{table.Name}]");
                sb.AppendLine($"-- ========================================================");
                sb.AppendLine(ScriptCreateTable(table, includeIndexes: true, includeForeignKeys: false, includeTriggers: false));
                sb.AppendLine();
            }

            // 3. Foreign Keys (Deferred to prevent circular/cross-schema dependency errors)
            var allFks = tableList
                .SelectMany(t => t.ForeignKeys)
                .DistinctBy(fk => FkKey(fk), StringComparer.OrdinalIgnoreCase)
                .OrderBy(fk => fk.ReferencingTable?.SchemaName)
                .ThenBy(fk => fk.ReferencingTable?.Name)
                .ThenBy(fk => fk.Name)
                .ToList();

            if (allFks.Count > 0)
            {
                sb.AppendLine("-- ========================================================");
                sb.AppendLine("-- Foreign Keys");
                sb.AppendLine("-- ========================================================");

                foreach (var fk in allFks)
                {
                    sb.AppendLine(ScriptCreateForeignKey(fk));
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }
            }

            // Views, remaining functions and procedures need the tables (and each other) in place.
            sb.Append(SqlProgrammabilityGenerator.ScriptCreate(plan.AfterTables, "Views, Functions and Procedures"));

            // 4. Triggers
            var allTriggers = tableList
                .SelectMany(t => t.Triggers)
                .DistinctBy(trg => $"{trg.SchemaName}.{trg.Name}", StringComparer.OrdinalIgnoreCase)
                .OrderBy(trg => trg.SchemaName)
                .ThenBy(trg => trg.Name)
                .ToList();

            if (allTriggers.Count > 0)
            {
                sb.AppendLine("-- ========================================================");
                sb.AppendLine("-- Triggers");
                sb.AppendLine("-- ========================================================");

                foreach (var trg in allTriggers)
                {
                    var sql = trg.Definition?.Trim();
                    if (!string.IsNullOrWhiteSpace(sql))
                    {
                        sb.AppendLine(SqlProgrammabilityGenerator.ToCreateOrAlter(sql));
                        sb.AppendLine("GO");
                        sb.AppendLine();
                    }
                }
            }

            return sb.ToString().TrimEnd();
        }
        public static string ScriptDropAndCreateTables(IEnumerable<ITable> tables, IEnumerable<string>? schemaNames = null, IEnumerable<IUserDefinedType>? userDefinedTypes = null, ProgrammableObjects? programmables = null)
        {
            var sortedTables = TopologicalSortTables(tables.ToList());
            var plan = SqlProgrammabilityGenerator.Plan(sortedTables, programmables);
            var sb = new StringBuilder();

            // Views, procedures and the functions that are not part of a table definition go first (a schema-bound view or function blocks DROP TABLE).
            if (plan.AfterTables.Count > 0) { sb.AppendLine("-- Drop Views, Functions and Procedures"); sb.Append(SqlProgrammabilityGenerator.ScriptDrop(plan.AfterTables)); sb.AppendLine(); }

            // 1. Drop All Foreign Keys First
            var allFks = sortedTables
                .SelectMany(t => t.ForeignKeys)
                .DistinctBy(fk => FkKey(fk), StringComparer.OrdinalIgnoreCase)
                .OrderBy(fk => fk.ReferencingTable?.SchemaName)
                .ThenBy(fk => fk.ReferencingTable?.Name)
                .ThenBy(fk => fk.Name)
                .ToList();

            if (allFks.Count > 0)
            {
                sb.AppendLine("-- ========================================================");
                sb.AppendLine("-- Drop Foreign Keys");
                sb.AppendLine("-- ========================================================");

                foreach (var fk in allFks)
                {
                    if (fk.ReferencingTable == null) continue;

                    sb.Append(ScriptDropForeignKey(fk));
                }

                sb.AppendLine();
            }

            // 2. Drop All Tables in Reverse Dependency Order
            sb.AppendLine("-- ========================================================");
            sb.AppendLine("-- Drop Tables");
            sb.AppendLine("-- ========================================================");

            foreach (var table in Enumerable.Reverse(sortedTables))
            {
                var fullTable = $"{EscapeId(table.SchemaName ?? "dbo")}.{EscapeId(table.Name)}";
                sb.AppendLine($"DROP TABLE IF EXISTS {fullTable};");
                sb.AppendLine("GO");
            }

            sb.AppendLine();

            // Functions that tables depended on can only be dropped once the tables are gone.
            if (plan.BeforeTables.Count > 0) { sb.Append(SqlProgrammabilityGenerator.ScriptDrop(plan.BeforeTables)); sb.AppendLine(); }

            // 3. Recreate Everything in Forward Dependency Order
            sb.Append(ScriptCreateTables(sortedTables, schemaNames, userDefinedTypes, programmables));

            return sb.ToString().TrimEnd();
        }

        #endregion

        #region Procedures
        public static string ScriptTableProceduresBundle(ITable table, DatabaseContext context, QueryGenerationResult queryResult)
        {
            var sb = new StringBuilder();
            sb.AppendLine("-- Generated Procedures:");
            sb.AppendLine(ProcedureCodeGenerator.GenerateProcedures(table));
            sb.AppendLine("-- Generated Query:");
            sb.AppendLine(queryResult.GeneratedQuery);
            sb.AppendLine("-- Missing Indexes:");
            sb.AppendLine(IndexCodeStringGenerator.GetDatabaseMissingIndexesSql(context, queryResult));
            return sb.ToString();
        }
        #endregion

        #region Table, Index, Foreign Key & Query Scripts

        public static string ScriptSelectTop1000(ITable table)
        {
            const string t = "\t";
            const string br = "\r\n";
            return $"SELECT TOP 1000{br}{t}"
                + string.Join("," + br + t, table.Columns.Select(v => EscapeId(v.Name)))
                + $"{br}FROM {EscapeId(table.SchemaName ?? "dbo")}.{EscapeId(table.Name)};";
        }
        public static string ScriptCreateTable(ITable table, bool includeIndexes = true, bool includeForeignKeys = true, bool includeTriggers = true)
        {
            var fullTableName = $"{EscapeId(table.SchemaName ?? "dbo")}.{EscapeId(table.Name)}";
            var sb = new StringBuilder();
            sb.AppendLine($"CREATE TABLE {fullTableName}");
            sb.AppendLine("(");

            var bodyLines = new List<string>();
            var orderedColumns = table.Columns
                .OrderBy(c => c.OrdinalPosition ?? int.MaxValue)
                .ToList();

            foreach (var col in orderedColumns)
            {
                bodyLines.Add("    " + FormatColumnDefinition(col));
            }

            if (table.IsTemporal)
            {
                var startCol = orderedColumns.FirstOrDefault(c => c.GeneratedAlwaysType == 1);
                var endCol = orderedColumns.FirstOrDefault(c => c.GeneratedAlwaysType == 2);

                if (startCol != null && endCol != null)
                {
                    bodyLines.Add($"    PERIOD FOR SYSTEM_TIME ({EscapeId(startCol.Name)}, {EscapeId(endCol.Name)})");
                }
            }

            var keyConstraints = table.Indexes
                .Where(i => i.IsPrimaryKey || i.IsUniqueConstraint || i.Name.StartsWith("PK_", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(i => i.IsPrimaryKey || i.Name.StartsWith("PK_", StringComparison.OrdinalIgnoreCase))
                .ThenBy(i => i.Name)
                .ToList();

            foreach (var kc in keyConstraints)
            {
                bodyLines.Add("    " + FormatTableKeyConstraint(kc));
            }
            sb.AppendLine(string.Join(",\r\n", bodyLines));
            sb.Append(")");
            var withOptions = new List<string>();
            if (table.IsMemoryOptimized)
            {
                var durability = string.IsNullOrWhiteSpace(table.DurabilityDescription)
                ? "SCHEMA_AND_DATA"
                : table.DurabilityDescription.ToUpperInvariant();
                withOptions.Add($"MEMORY_OPTIMIZED = ON, DURABILITY = {durability}");
            }
            if (table.IsTemporal)
            {
                withOptions.Add("SYSTEM_VERSIONING = ON");
            }
            if (withOptions.Count > 0)
            {
                sb.AppendLine();
                sb.Append($"WITH ({string.Join(", ", withOptions)})");
            }
            sb.AppendLine(";");
            sb.AppendLine("GO");
            foreach (var col in orderedColumns.Where(c => !c.IsComputed && !string.IsNullOrWhiteSpace(c.DefaultValue ?? c.ColumnDefault)))
            {
                var defExpr = (col.DefaultValue ?? col.ColumnDefault)!.Trim();
                var dfName = EscapeId($"DF_{table.Name}_{col.Name}");
                sb.AppendLine();
                sb.AppendLine($"ALTER TABLE {fullTableName} ADD CONSTRAINT {dfName} DEFAULT {defExpr} FOR {EscapeId(col.Name)};");
                sb.AppendLine("GO");
            }
            foreach (var chk in table.CheckConstraints.OrderBy(c => c.Name))
            {
                var chkName = EscapeId(chk.Name);
                var checkMode = chk.IsNotTrusted ? "WITH NOCHECK " : "WITH CHECK ";
                sb.AppendLine();
                sb.AppendLine($"ALTER TABLE {fullTableName} {checkMode}ADD CONSTRAINT {chkName} CHECK {chk.Definition};");
                sb.AppendLine("GO");
                var enforceCmd = chk.IsDisabled ? "NOCHECK" : "CHECK";
                sb.AppendLine($"ALTER TABLE {fullTableName} {enforceCmd} CONSTRAINT {chkName};");
                sb.AppendLine("GO");
            }
            if (includeIndexes)
            {
                var standaloneIndexes = table.Indexes
                .Where(i => !i.IsPrimaryKey && !i.IsUniqueConstraint && !i.Name.StartsWith("PK_", StringComparison.OrdinalIgnoreCase))
                .OrderBy(i => IndexScriptOrder(i)).ThenBy(i => i.Name)
                .ToList();
                foreach (var idx in standaloneIndexes)
                {
                    sb.AppendLine();
                    sb.AppendLine(ScriptCreateIndex(idx));
                    sb.AppendLine("GO");
                }
            }
            if (includeForeignKeys)
            {
                var outgoingFks = table.ForeignKeys
                .DistinctBy(fk => FkKey(fk), StringComparer.OrdinalIgnoreCase)
                .OrderBy(fk => fk.Name)
                .ToList();
                foreach (var fk in outgoingFks)
                {
                    sb.AppendLine();
                    sb.AppendLine(ScriptCreateForeignKey(fk));
                    sb.AppendLine("GO");
                }
            }
            if (includeTriggers && table.Triggers.Count > 0)
            {
                foreach (var trg in table.Triggers.OrderBy(t => t.Name))
                {
                    var trgSql = trg.Definition?.Trim();
                    if (!string.IsNullOrWhiteSpace(trgSql))
                    {
                        sb.AppendLine();
                        sb.AppendLine(SqlProgrammabilityGenerator.ToCreateOrAlter(trgSql));
                        sb.AppendLine("GO");
                    }
                }
            }
            return sb.ToString().TrimEnd();
        }
        public static string ScriptDropAndCreateTable(ITable table, bool includeIndexes = true, bool includeForeignKeys = true, bool includeTriggers = true)
        {
            var fullTable = $"{EscapeId(table.SchemaName ?? "dbo")}.{EscapeId(table.Name)}";
            var sb = new StringBuilder();
            foreach (var incomingFk in table.ReferencedByForeignKeys.DistinctBy(fk => FkKey(fk), StringComparer.OrdinalIgnoreCase))
            {
                if (incomingFk.ReferencingTable == null) continue;
                sb.Append(ScriptDropForeignKey(incomingFk));
            }
            sb.AppendLine($"DROP TABLE IF EXISTS {fullTable};");
            sb.AppendLine("GO");
            sb.AppendLine();
            sb.Append(ScriptCreateTable(table, includeIndexes, includeForeignKeys, includeTriggers));
            return sb.ToString();
        }
        public static string ScriptCreateIndex(IIndex index)
        {
            if (index.Table is null) throw new InvalidOperationException($"Index '{index.Name}' has no parent Table reference.");
            var fullTableName = $"{EscapeId(index.Table.SchemaName ?? "dbo")}.{EscapeId(index.Table.Name)}";
            var indexName = EscapeId(index.Name);
            if (IsXmlIndex(index)) return ScriptCreateXmlIndex(index, fullTableName, indexName);

            // DistinctBy: a column can only appear once in an index, so repeats mean the loader joined too many rows.
            var keyCols = index.Columns.Where(c => c.IsKeyColumn && !c.IsIncluded).DistinctBy(c => c.ColumnName ?? c.Column?.Name, StringComparer.OrdinalIgnoreCase).OrderBy(c => c.Ordinal).Select(c => $"{EscapeId(c.ColumnName ?? c.Column?.Name)} {(c.IsDescending ? "DESC" : "ASC")}").ToList();
            var includeCols = index.Columns.Where(c => c.IsIncluded).DistinctBy(c => c.ColumnName ?? c.Column?.Name, StringComparer.OrdinalIgnoreCase).OrderBy(c => c.Ordinal).Select(c => EscapeId(c.ColumnName ?? c.Column?.Name)).ToList();
            if (keyCols.Count == 0) return $"-- SKIPPED index {indexName} on {fullTableName}: no key columns were loaded (columnstore / spatial / other index types are not scripted).";

            var sb = new StringBuilder();
            var clusteredKeyword = index.IsClustered ? "CLUSTERED" : "NONCLUSTERED";
            if (index.IsPrimaryKey || index.IsUniqueConstraint)
            {
                sb.AppendLine($"ALTER TABLE {fullTableName}");
                sb.AppendLine($"ADD CONSTRAINT {indexName} {(index.IsPrimaryKey ? "PRIMARY KEY" : "UNIQUE")} {clusteredKeyword}");
                sb.AppendLine("(");
                sb.AppendLine("    " + string.Join(",\r\n    ", keyCols));
                sb.Append(");");
            }
            else
            {
                sb.AppendLine($"CREATE {(index.IsUnique ? "UNIQUE " : string.Empty)}{clusteredKeyword} INDEX {indexName}");
                sb.AppendLine($"ON {fullTableName}");
                sb.AppendLine("(");
                sb.AppendLine("    " + string.Join(",\r\n    ", keyCols));
                sb.Append(")");
                if (includeCols.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("INCLUDE");
                    sb.AppendLine("(");
                    sb.AppendLine("    " + string.Join(",\r\n    ", includeCols));
                    sb.Append(")");
                }
                if (index.IsFiltered && !string.IsNullOrWhiteSpace(index.FilterDefinition))
                {
                    sb.AppendLine();
                    sb.Append($"WHERE {index.FilterDefinition}");
                }
                sb.Append(";");
            }
            if (index.IsDisabled && !index.IsPrimaryKey)
            {
                sb.AppendLine();
                sb.AppendLine("GO");
                sb.Append($"ALTER INDEX {indexName} ON {fullTableName} DISABLE;");
            }
            return sb.ToString();
        }

        private static bool IsXmlIndex(IIndex index) => index.IndexType == IndexType.XmlPrimary || index.IndexType == IndexType.XmlSecondary;
        // Plain indexes first, then primary XML indexes, then secondary ones (they reference a primary).
        private static int IndexScriptOrder(IIndex index) => !IsXmlIndex(index) ? 0 : string.IsNullOrWhiteSpace(index.XmlUsingIndexName) ? 1 : 2;
        private static string? FirstColumnName(IIndex index) => index.Columns.OrderBy(c => c.Ordinal).Select(c => c.ColumnName ?? c.Column?.Name).FirstOrDefault();

        private static string ScriptCreateXmlIndex(IIndex index, string fullTableName, string indexName)
        {
            var column = FirstColumnName(index);
            if (string.IsNullOrEmpty(column)) throw new InvalidOperationException($"XML index '{index.Name}' has no column.");
            var xmlCol = EscapeId(column);

            if (string.IsNullOrWhiteSpace(index.XmlUsingIndexName))
            {
                // Not recorded as secondary. A column can have only one PRIMARY XML index and it is created first, so only the lowest IndexId can be it.
                var isFirstOnColumn = !index.Table!.Indexes.Any(o => o.IndexId != index.IndexId && IsXmlIndex(o) && o.IndexId < index.IndexId && string.Equals(FirstColumnName(o), column, StringComparison.OrdinalIgnoreCase));
                if (!isFirstOnColumn) return $"-- SKIPPED secondary XML index {indexName} on {fullTableName}: XmlUsingIndexName / XmlIndexTypeDesc were not loaded.";
                return $"CREATE PRIMARY XML INDEX {indexName}{Environment.NewLine}ON {fullTableName} ({xmlCol});";
            }

            var secondaryType = index.XmlIndexTypeDesc?.Trim().ToUpperInvariant();
            if (secondaryType is not ("PATH" or "VALUE" or "PROPERTY")) return $"-- SKIPPED secondary XML index {indexName} on {fullTableName}: XmlIndexTypeDesc '{index.XmlIndexTypeDesc}' is not PATH, VALUE or PROPERTY.";
            return $"CREATE XML INDEX {indexName}{Environment.NewLine}ON {fullTableName} ({xmlCol}){Environment.NewLine}USING XML INDEX {EscapeId(index.XmlUsingIndexName)}{Environment.NewLine}FOR {secondaryType};";
        }

        private static string FkKey(IForeignKey fk) => $"{fk.ReferencingTable?.SchemaName}.{(!string.IsNullOrWhiteSpace(fk.Name) ? fk.Name : fk.KeyName)}";
        /// <summary>OBJECT_ID for a constraint takes schema.constraint (NOT table.constraint, which always returns NULL and silently skips the drop).</summary>
        public static string ScriptDropForeignKey(IForeignKey fk)
        {
            var child = fk.ReferencingTable ?? throw new InvalidOperationException($"Foreign key '{fk.Name}' is missing ReferencingTable.");
            var schema = EscapeId(child.SchemaName ?? "dbo");
            var name = EscapeId(!string.IsNullOrWhiteSpace(fk.Name) ? fk.Name : fk.KeyName);
            var sb = new StringBuilder();
            sb.AppendLine($"IF OBJECT_ID(N'{($"{schema}.{name}").Replace("'", "''")}', N'F') IS NOT NULL");
            sb.AppendLine($"    ALTER TABLE {schema}.{EscapeId(child.Name)} DROP CONSTRAINT {name};");
            sb.AppendLine("GO");
            return sb.ToString();
        }
        public static string ScriptCreateForeignKey(IForeignKey fk)
        {
            var childTable = fk.ReferencingTable
            ?? throw new InvalidOperationException($"Foreign key '{fk.Name}' is missing ReferencingTable.");
            var principalTable = fk.ParentTable
            ?? throw new InvalidOperationException($"Foreign key '{fk.Name}' is missing ParentTable.");
            var childTableName = $"{EscapeId(childTable.SchemaName ?? "dbo")}.{EscapeId(childTable.Name)}";
            var principalTableName = $"{EscapeId(principalTable.SchemaName ?? "dbo")}.{EscapeId(principalTable.Name)}";
            var constraintName = EscapeId(!string.IsNullOrWhiteSpace(fk.Name) ? fk.Name : fk.KeyName);
            var orderedPairs = fk.ColumnPairs
                .OrderBy(p => fk.ParentTable.Columns
                    .FirstOrDefault(c => string.Equals(c.Name, p.ParentColumn?.Name ?? p.ParentColumnName, StringComparison.OrdinalIgnoreCase))
                    ?.OrdinalPosition ?? p.Ordinal)
                .ToList();
            var childCols = orderedPairs.Select(p => EscapeId(p.ReferencingColumn?.Name ?? p.ReferencingColumnName));
            var principalCols = orderedPairs.Select(p => EscapeId(p.ParentColumn?.Name ?? p.ParentColumnName));
            var sb = new StringBuilder();
            var checkClause = fk.IsNotTrusted ? "WITH NOCHECK " : "WITH CHECK ";
            sb.AppendLine($"ALTER TABLE {childTableName}");
            sb.AppendLine($"{checkClause}ADD CONSTRAINT {constraintName}");
            sb.AppendLine($"FOREIGN KEY ({string.Join(", ", childCols)})");
            sb.Append($"REFERENCES {principalTableName} ({string.Join(", ", principalCols)})");
            AppendReferentialAction(sb, "ON DELETE", fk.DeleteAction);
            AppendReferentialAction(sb, "ON UPDATE", fk.UpdateAction);
            sb.Append(";");
            if (fk.IsDisabled)
            {
                sb.AppendLine();
                sb.AppendLine("GO");
                sb.Append($"ALTER TABLE {childTableName} NOCHECK CONSTRAINT {constraintName};");
            }
            else if (!fk.IsNotTrusted)
            {
                sb.AppendLine();
                sb.AppendLine("GO");
                sb.Append($"ALTER TABLE {childTableName} CHECK CONSTRAINT {constraintName};");
            }
            return sb.ToString();
        }
        #endregion

        #region Helpers
        private static List<ITable> TopologicalSortTables(List<ITable> tables)
        {
            var tableSet = tables.ToDictionary(t => $"{t.SchemaName}.{t.Name}", StringComparer.OrdinalIgnoreCase);
            var inDegree = tableSet.Keys.ToDictionary(k => k, _ => 0, StringComparer.OrdinalIgnoreCase);
            var dependents = tableSet.Keys.ToDictionary(k => k, _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
            foreach (var table in tables)
            {
                var childKey = $"{table.SchemaName}.{table.Name}";
                foreach (var fk in table.ForeignKeys)
                {
                    if (fk.ParentTable == null) continue;
                    var parentKey = $"{fk.ParentTable.SchemaName}.{fk.ParentTable.Name}";
                    if (string.Equals(parentKey, childKey, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!tableSet.ContainsKey(parentKey)) continue;
                    if (dependents[parentKey].Add(childKey))
                    {
                        inDegree[childKey]++;
                    }
                }
            }
            var queue = new PriorityQueue<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in inDegree.Where(x => x.Value == 0))
            {
                queue.Enqueue(kvp.Key, kvp.Key);
            }
            var sorted = new List<ITable>(tables.Count);
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (queue.Count > 0)
            {
                var currentKey = queue.Dequeue();
                if (!visited.Add(currentKey)) continue;
                sorted.Add(tableSet[currentKey]);
                foreach (var depKey in dependents[currentKey])
                {
                    inDegree[depKey]--;
                    if (inDegree[depKey] == 0)
                    {
                        queue.Enqueue(depKey, depKey);
                    }
                }
            }
            foreach (var remaining in tables.OrderBy(t => t.SchemaName).ThenBy(t => t.Name))
            {
                var key = $"{remaining.SchemaName}.{remaining.Name}";
                if (visited.Add(key))
                {
                    sorted.Add(remaining);
                }
            }
            return sorted;
        }
        private static string FormatColumnDefinition(IColumn col)
        {
            var colName = EscapeId(col.Name);
            if (col.IsComputed)
            {
                var expr = !string.IsNullOrWhiteSpace(col.ComputedDefinition)
                ? col.ComputedDefinition
                : col.ComputedExpression ?? "NULL";
                var persisted = col.IsPersisted ? " PERSISTED" : string.Empty;
                var computedNull = col.IsPersisted && !col.IsNullable ? " NOT NULL" : string.Empty;
                return $"{colName} AS {expr}{persisted}{computedNull}";
            }
            var parts = new List<string> { colName, FormatDataType(col) };
            if (col.IsFileStream) parts.Add("FILESTREAM");
            if (col.IsSparse) parts.Add("SPARSE");
            if (col.IsColumnSet) parts.Add("COLUMN_SET FOR ALL_SPARSE_COLUMNS");
            if (col.IsIdentity)
            {
                var seed = col.IdentitySeed ?? 1;
                var inc = col.IdentityIncrement ?? 1;
                var nfr = col.IsIdentityNotForReplication ? " NOT FOR REPLICATION" : string.Empty;
                parts.Add($"IDENTITY({seed:0},{inc:0}){nfr}");
            }
            if (col.IsRowGuid) parts.Add("ROWGUIDCOL");
            if (col.GeneratedAlwaysType == 1) parts.Add("GENERATED ALWAYS AS ROW START");
            else if (col.GeneratedAlwaysType == 2) parts.Add("GENERATED ALWAYS AS ROW END");
            if (col.IsHidden) parts.Add("HIDDEN");
            parts.Add(col.IsNullable ? "NULL" : "NOT NULL");
            return string.Join(" ", parts);
        }
        private static string FormatDataType(IColumn col)
        {
            if (col.UDT != null && !string.IsNullOrWhiteSpace(col.UDT.Name))
            {
                var udtSchema = EscapeId(col.UDT.SchemaName ?? "dbo");
                return $"{udtSchema}.{EscapeId(col.UDT.Name)}";
            }

            var rawType = (col.DataType ?? col.SystemDataType ?? col.ProviderDataType ?? "sql_variant").Trim();
            var lowerType = rawType.ToLowerInvariant();

            // If DataType already contains length/precision like "varchar(128)", preserve it
            var parenIdx = rawType.IndexOf('(');
            if (parenIdx > 0)
            {
                var baseName = rawType[..parenIdx].Trim();
                var suffix = rawType[parenIdx..];
                return $"[{baseName}]{suffix}";
            }

            if (lowerType is "varchar" or "char" or "nvarchar" or "nchar" or "varbinary" or "binary")
            {
                var len = col.MaximumLength is null or < 0 ? "max" : col.MaximumLength.Value.ToString();
                return $"[{rawType}]({len})";
            }

            if (lowerType is "decimal" or "numeric")
            {
                var p = col.Precision ?? 18;
                var s = col.Scale ?? 0;
                return $"[{rawType}]({p}, {s})";
            }

            if (lowerType is "datetime2" or "datetimeoffset" or "time")
            {
                return col.Scale.HasValue ? $"[{rawType}]({col.Scale.Value})" : $"[{rawType}]";
            }

            return $"[{rawType}]";
        }
        private static string FormatTableKeyConstraint(IIndex index)
        {
            var constraintName = EscapeId(index.Name);
            var isPk = index.IsPrimaryKey || index.Name.StartsWith("PK_", StringComparison.OrdinalIgnoreCase);
            var constraintType = isPk ? "PRIMARY KEY" : "UNIQUE";
            var clustered = index.IsClustered ? "CLUSTERED" : "NONCLUSTERED";
            var keyCols = index.Columns
            .Where(c => c.IsKeyColumn && !c.IsIncluded)
            .DistinctBy(c => c.ColumnName ?? c.Column?.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c.Ordinal)
            .Select(c => $"{EscapeId(c.ColumnName ?? c.Column?.Name)} {(c.IsDescending ? "DESC" : "ASC")}");
            return $"CONSTRAINT {constraintName} {constraintType} {clustered} ({string.Join(", ", keyCols)})";
        }
        private static void AppendReferentialAction(StringBuilder sb, string clause, string? action)
        {
            if (string.IsNullOrWhiteSpace(action)) return;
            var normalized = action.Replace("_", " ").Trim().ToUpperInvariant();
            if (normalized is "NO ACTION" or "NOACTION" or "NONE") return;
            sb.AppendLine();
            sb.Append($"{clause} {normalized}");
        }
        internal static string EscapeId(string? identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return "[]";
            return $"[{identifier.Replace("]", "]]")}]";
        }

        #endregion
    }
}