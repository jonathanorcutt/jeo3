using System.Globalization;
using JEO3.Monitor.Models;
using JEO3.Monitor.Services.API;

namespace JEO3.Monitor
{
    /// <summary>Builds the EXEC statements for the three tiered collection procedures.</summary>
    internal static class MonitorProcedures
    {
        public static string High(string schema, bool initialLoad = false, DateTime? minTimestampUtc = null) => Build(SqlScaffoldingQueries.ProcessProcedureHighName, schema, initialLoad, minTimestampUtc);
        public static string Medium(string schema, bool initialLoad = false, DateTime? minTimestampUtc = null) => Build(SqlScaffoldingQueries.ProcessProcedureMediumName, schema, initialLoad, minTimestampUtc);
        public static string Low(string schema, bool initialLoad = false, DateTime? minTimestampUtc = null) => Build(SqlScaffoldingQueries.ProcessProcedureLowName, schema, initialLoad, minTimestampUtc);

        private static string Build(string nameFormat, string schema, bool initialLoad, DateTime? minTimestampUtc)
        {
            var sql = $"EXEC {string.Format(nameFormat, schema)} @IsInitialLoad = {(initialLoad ? 1 : 0)}";
            return minTimestampUtc.HasValue ? sql + $", @MinTimestamp = '{minTimestampUtc.Value.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)}'" : sql;
        }
    }

    /// <summary>The instance register/heartbeat statement, previously formatted by hand in three places.</summary>
    internal static class MonitorInstanceSql
    {
        public static string Build(MonitorSettings s) => string.Format(SqlScaffoldingQueries.InsertUpdateMonitorInstanceQuery, Escape(s.UserName), Escape(s.MachineName), Escape(s.ApiBaseUrl), s.TimestampLastRegistered, s.TimestampLastActive, s.UseDemoWaitMode ? 1 : 0);
        private static string Escape(string? value) => (value ?? string.Empty).Replace("'", "''");
    }
}
