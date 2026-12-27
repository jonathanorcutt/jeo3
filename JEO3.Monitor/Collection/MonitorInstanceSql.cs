namespace JEO3.Monitor
{
    /// <summary>The instance register/heartbeat statement, previously formatted by hand in three places.</summary>
    internal static class MonitorInstanceSql
    {
        public static string Build(MonitorSettings s) => string.Format(SqlScaffoldingQueries.InsertUpdateMonitorInstanceQuery, Escape(s.UserName), Escape(s.MachineName), Escape(s.ApiBaseUrl), s.TimestampLastRegistered, s.TimestampLastActive, s.UseDemoWaitMode ? 1 : 0);
        private static string Escape(string? value) => (value ?? string.Empty).Replace("'", "''");
    }
}
