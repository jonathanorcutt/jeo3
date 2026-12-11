namespace JEO3.Providers
{
    /// <summary>
    /// Connection configuration contract that encapsulates database connection details.
    /// Provides parsed components of a connection string (server, database, credentials) and provider identification.
    /// Implementations are provider-specific parsers that extract connection parameters.
    /// </summary>
    public interface IConnectionDto
    {
        /// <summary>
        /// Gets the full database connection string.
        /// </summary>
        string ConnectionString { get; }

        /// <summary>
        /// Gets the ADO.NET provider name (e.g., "System.Data.SqlClient", "Npgsql", "Oracle.ManagedDataAccess.Client").
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Gets the normalized provider type enum for the database system.
        /// </summary>
        DatabaseProviderType ProviderType { get; }

        /// <summary>
        /// Gets the server/host name or instance.
        /// </summary>
        string Server { get; }

        /// <summary>
        /// Gets the database or schema name to connect to.
        /// </summary>
        string Database { get; }

        /// <summary>
        /// Gets the user ID or login name for authentication.
        /// </summary>
        string UserId { get; }
    }
}
