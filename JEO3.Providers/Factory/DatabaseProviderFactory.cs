using System.Configuration;
namespace JEO3.Providers
{
    /// <summary>
    /// Factory for creating database provider instances from connection configuration.
    /// Orchestrates provider detection and instantiation based on provider name and connection string.
    /// This is the sole factory point for creating <see cref="IDatabaseProvider"/> implementations.
    /// </summary>
    public static class DatabaseProviderFactory
    {
        private const string DefaultSqlExpressConnection = "data source=.\\SQLEXPRESS;Integrated Security=SSPI;AttachDBFilename=|DataDirectory|aspnetdb.mdf;User Instance=true";

        /// <summary>
        /// Creates a database provider from a connection string settings configuration.
        /// </summary>
        /// <param name="connSetting">The connection string settings from application configuration</param>
        /// <returns>An <see cref="IDatabaseProvider"/> for the specified connection</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="connSetting"/> is null</exception>
        public static IDatabaseProvider ToDatabaseProvider(this ConnectionStringSettings connSetting)
            => connSetting == null ? throw new ArgumentNullException(nameof(connSetting)) : ToDatabaseProvider(connSetting.ProviderName, connSetting.ConnectionString);

        /// <summary>
        /// Creates a list of database providers from a collection of connection string settings, excluding default/placeholder connections.
        /// </summary>
        /// <param name="connSettings">A list of connection string settings</param>
        /// <returns>A list of ordered <see cref="IDatabaseProvider"/> instances, excluding empty or default connections</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="connSettings"/> is null</exception>
        public static List<IDatabaseProvider> ToDatabaseProviderList(this List<ConnectionStringSettings> connSettings)
            => connSettings == null ? throw new ArgumentNullException(nameof(connSettings))
            : connSettings.Where(v => v.ConnectionString != null && v.ConnectionString != string.Empty && v.ConnectionString != "*" && v.ConnectionString != DefaultSqlExpressConnection)
                .Select(v => v.ToDatabaseProvider()).ToList();

        /// <summary>
        /// Creates a list of database providers from a <see cref="ConnectionStringSettingsCollection"/>.
        /// </summary>
        /// <param name="connSettingList">A collection of connection string settings</param>
        /// <returns>A list of <see cref="IDatabaseProvider"/> instances for all configured connections</returns>
        public static IList<IDatabaseProvider> ToDatabaseProviderList(this ConnectionStringSettingsCollection connSettingList)
        {
            var connectionList = new List<IDatabaseProvider>();
            foreach (ConnectionStringSettings connSetting in connSettingList)
            {
                var provider = ToDatabaseProvider(connSetting.ProviderName, connSetting.ConnectionString);
                connectionList.Add(provider);
            }
            return connectionList;
        }

        /// <summary>
        /// Creates a database provider based on provider type and connection string.
        /// Instantiates SQL Server, Oracle, PostgreSQL, or SQLite providers as appropriate.
        /// </summary>
        /// <param name="providerName">The ADO.NET provider name</param>
        /// <param name="connectionString">The connection string</param>
        /// <returns>An <see cref="IDatabaseProvider"/> implementation for the specified database type</returns>
        /// <exception cref="NotImplementedException">Thrown if the provider name is not supported</exception>
        internal static IDatabaseProvider ToDatabaseProvider(string providerName, string connectionString)
        {
            var dto = ConnectionFactory.GetConnectionDto(connectionString, providerName);
            switch (dto.ProviderType)
            {
                case DatabaseProviderType.MSSQL:
                    return new SqlServerDatabaseProvider(dto);
                case DatabaseProviderType.Oracle:
                    return new OracleDatabaseProvider(dto);
                case DatabaseProviderType.Postgres:
                    return new PostgresDatabaseProvider(dto);
                default:
                    throw new NotImplementedException($"Database provider '{providerName}' has not been implemented in JEO3.");
            }
        }
    }
}