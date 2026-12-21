using System.Diagnostics;
using JEO3.Core;
using JEO3.Logging;
using JEO3.Providers;
using JEO3.Providers.Extensions;

namespace JEO3.Monitor.Services.API
{
    internal class SqlInfrastructureBuilder
    {
        private const string MonitorDbName = "Monitor";
        private static readonly string[] Schemas = ["Dev", "Prod", "Configuration"];
        private static readonly string[] Environments = [EnvironmentResolver.DevelopmentPrefix, EnvironmentResolver.ProductionPrefix];

        private readonly MonitorSettings _settings;
        private readonly bool _installTestObjects;

        internal SqlInfrastructureBuilder(MonitorSettings settings, bool installTestObjects = true)
        {
            _settings = settings;
            _installTestObjects = installTestObjects;
        }

        private class DbEntry { public int Cnt { get; set; } }

        internal async Task Scaffold()
        {
            try
            {
                if (!await EnsureSchemaAsync()) { return; }
                await PurgeHistoricalData(MonitorCadence.RetentionHours);
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); }
        }

        public async Task<bool> PurgeHistoricalData(int hours)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                var provider = ProviderFor(_settings.ConnectionString);
                foreach (var env in Environments) { await provider.ExecuteNonQuery(string.Format(SqlScaffoldingQueries.PurgeDataQuery, env, hours)); }
                Trace.WriteLine($"PurgeHistoricalData - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
                return true;
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); return false; }
        }

        private async Task<bool> EnsureSchemaAsync()
        {
            if (!_settings.ConnectionString.Contains(MonitorDbName)) { throw new Exception($"Error: Monitor database {MonitorDbName} not found in connection string. Exiting.."); }

            var sw = Stopwatch.StartNew();
            var now = DateTime.UtcNow;
            _settings.TimestampLastActive = now;
            _settings.TimestampLastRegistered = now;

            var provider = ProviderFor(_settings.ConnectionString);
            var master = ProviderFor(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_settings.ConnectionString) { InitialCatalog = "master" }.ConnectionString);

            if (await DatabaseExistsAsync(master) && await TryRegisterInstanceAsync(provider))
            {
                Trace.WriteLine($"ImplementSchema - Exists - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
                return true;
            }

            try { await master.ExecuteNonQuery(string.Format(SqlScaffoldingQueries.CreateDatabaseQuery, MonitorDbName)); }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); return false; }

            if (!await RunScriptAsync(provider)) { return false; }
            Trace.WriteLine($"ImplementSchema - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
            return true;
        }

        // Checked against master: the Monitor connection cannot open at all when the database does not exist yet.
        private static async Task<bool> DatabaseExistsAsync(IDatabaseProvider master)
        {
            var existing = await master.GetInstances<DbEntry>($"SELECT COUNT(*) AS Cnt FROM sys.databases WHERE name = '{MonitorDbName}'");
            return existing != null && existing.Count > 0 && existing[0].Cnt > 0;
        }

        private async Task<bool> TryRegisterInstanceAsync(IDatabaseProvider provider)
        {
            try { await provider.ExecuteNonQuery(MonitorInstanceSql.Build(_settings)); return true; }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); return false; }
        }

        private async Task<bool> RunScriptAsync(IDatabaseProvider provider)
        {
            foreach (var query in BuildScript())
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    await provider.ExecuteNonQuery(query);
                    Trace.WriteLine($"{Preview(query)} - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
                }
                catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); return false; }
            }
            return true;
        }

        /// <summary>The full ordered install script. Order matters: schemas, tables, procedures, views, instance row, test objects.</summary>
        private IEnumerable<string> BuildScript()
        {
            foreach (var schema in Schemas) { yield return string.Format(SqlScaffoldingQueries.CreateSchemaNameQuery, schema); }

            string[] perEnvironment = [SqlScaffoldingQueries.CreateTablesQuery, SqlScaffoldingQueries.CreateProcessProcedureHigh, SqlScaffoldingQueries.CreateProcessProcedureMedium, SqlScaffoldingQueries.CreateProcessProcedureLow];
            foreach (var template in perEnvironment)
            {
                foreach (var env in Environments) { yield return string.Format(template, env); }
            }

            yield return SqlScaffoldingQueries.CreateProcedureUpdateDemoWaitFlag;
            yield return SqlScaffoldingQueries.CreateExceptionLogProcedure;
            yield return MonitorInstanceSql.Build(_settings);
            yield return string.Format(SqlScaffoldingQueries.CreateTableRowCountsProcedure, EnvironmentResolver.DevelopmentPrefix, EnvironmentResolver.ProductionPrefix);

            if (_installTestObjects) { foreach (var script in TestObjectScripts()) { yield return script; } }
        }

        private static IEnumerable<string> TestObjectScripts() =>
        [
            SqlScaffoldingTestQueries.CreateDeadlockObjectsQuery,
            SqlScaffoldingTestQueries.DeadlockSeedQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresTwoPartyAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresTwoPartyBQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresThreePartyAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresThreePartyBQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresThreePartyCQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresFourPartyAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresFourPartyBQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresFourPartyCQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresFourPartyDQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresConversionAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresConversionBQuery,
            SqlScaffoldingTestQueries.CreadeDeadlockProceduresMultiTableAQuery, SqlScaffoldingTestQueries.CreadeDeadlockProceduresMultiTableBQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresCrowdedAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresCrowdedBQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresCrowdedWaiterQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresBlockingBlockerQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresBlockingWaiterQuery,
            SqlScaffoldingTestQueries.CreateDeadlockProceduresCascadingBlockingAQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresCascadingBlockingBQuery, SqlScaffoldingTestQueries.CreateDeadlockProceduresCascadingBlockingCQuery,
        ];

        private IDatabaseProvider ProviderFor(string connectionString) => DatabaseProvider.From(_settings.ProviderName, connectionString);
        private static string Preview(string query) => query.Length > 100 ? query[..100].ReplaceLineEndings(" ") : query.ReplaceLineEndings(" ");
    }
}
