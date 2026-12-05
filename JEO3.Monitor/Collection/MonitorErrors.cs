namespace JEO3.Monitor
{
    internal static class MonitorErrors
    {
        public const string PermissionMessage = "VIEW SERVER STATE required to query SQL Server DMVs.";

        public static bool IsPermissionError(Exception ex)
        {
            if (ex is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 229 or 297 or 300) { return true; }
            var msg = ex.Message;
            return msg.Contains("VIEW SERVER STATE", StringComparison.OrdinalIgnoreCase) || msg.Contains("permission", StringComparison.OrdinalIgnoreCase);
        }
    }
}
