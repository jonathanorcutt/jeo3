using System.Data;
using System.Diagnostics;
using JEO3.Extensions;
using JEO3.Providers.Catalogs;

namespace JEO3.Providers
{
    /// <summary>
    /// Abstract base class for database provider implementations.
    /// Provides common functionality for executing queries and hydrating results, delegating database-specific connectivity
    /// to derived classes (<see cref="SqlServerDatabaseProvider"/>, <see cref="OracleDatabaseProvider"/>, etc.).
    /// </summary>
    public abstract class DatabaseProvider : IDatabaseProvider
    {
        #region Properties
        /// <summary>
        /// Gets the connection configuration used by this provider.
        /// </summary>
        public IConnectionDto Connection { get; private init; }

        /// <summary>
        /// Gets the schema query catalog providing database-specific DDL and metadata queries.
        /// </summary>
        public ISchemaQueryCatalog SchemaCatalog { get; protected init; }
        #endregion

        #region Initialization
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseProvider"/> class.
        /// </summary>
        /// <param name="connection">The connection configuration for this provider</param>
        internal DatabaseProvider(IConnectionDto connection)
        {
            this.Connection = connection;
        }
        #endregion

        #region Functions
        /// <summary>
        /// Executes a query and returns a <see cref="DataSet"/> containing one or more result sets.
        /// This method must be implemented by derived classes to handle database-specific connectivity.
        /// </summary>
        /// <param name="query">SQL query to execute</param>
        /// <returns>A <see cref="DataSet"/> containing query results</returns>
        public abstract Task<DataSet> GetDataset(string query);

        /// <summary>
        /// Executes a query and returns a single <see cref="DataTable"/> result set.
        /// This method must be implemented by derived classes to handle database-specific connectivity.
        /// </summary>
        /// <param name="query">SQL query to execute</param>
        /// <returns>A <see cref="DataTable"/> containing query results</returns>
        public abstract Task<DataTable> GetDataTable(string query);

        /// <summary>
        /// Executes a schema query from the catalog and returns a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="type">The schema query type to execute</param>
        /// <returns>A <see cref="DataTable"/> containing schema query results</returns>
        public Task<DataTable> GetDataTable(SchemaQueryType type) => GetDataTable(SchemaCatalog.GetQuery(type));

        /// <summary>
        /// Executes a schema query from the catalog and hydrates results into typed objects.
        /// </summary>
        /// <typeparam name="T">The entity type to hydrate</typeparam>
        /// <param name="type">The schema query type to execute</param>
        /// <returns>A list of hydrated entities</returns>
        public async Task<IReadOnlyList<T>> GetInstances<T>(SchemaQueryType type) where T : class, new()
            => await GetInstances<T>(SchemaCatalog.GetQuery(type));

        /// <summary>
        /// Executes a query and hydrates results into typed objects, with performance logging.
        /// </summary>
        /// <typeparam name="T">The entity type to hydrate; must have a parameterless constructor</typeparam>
        /// <param name="query">SQL query to execute</param>
        /// <returns>A list of hydrated entities</returns>
        public async Task<IReadOnlyList<T>> GetInstances<T>(string query) where T : class, new()
        {
            try
            {
                var startTime = DateTime.Now;

                // Fetch the DataTable
                var table = await this.GetDataTable(query);

                // Convert DataTable to List of Type T
                List<T> list = table.ToList<T>();

                // Logging
                Debug.WriteLine($"Time To Load Type - {typeof(T).Name} via {this.GetType().Name} - {Math.Round((DateTime.Now - startTime).TotalSeconds, 1).ToString()} seconds");

                return list;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading type {typeof(T).Name} via {this.GetType().Name}: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Static
        /// <summary>
        /// Factory method to create a database provider from connection string configuration.
        /// </summary>
        /// <param name="providerName">The ADO.NET provider name</param>
        /// <param name="connectionString">The connection string</param>
        /// <returns>An <see cref="IDatabaseProvider"/> instance for the specified database</returns>
        public static IDatabaseProvider From(string providerName, string connectionString)
        {
            return DatabaseProviderFactory.ToDatabaseProvider(providerName, connectionString);
        }

        /// <summary>
        /// Extracts unique column names from a data reader, handling duplicate column names by appending an ordinal suffix.
        /// </summary>
        /// <param name="reader">The data reader to extract column names from</param>
        /// <returns>A list of unique column names with duplicates suffixed (e.g., "ColumnName_2")</returns>
        internal static List<string> GetUniqueColumnNames(IDataReader reader)
        {
            var result = new List<string>();
            var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < reader.FieldCount; i++)
            {
                string columnName = reader.GetName(i);

                if (occurrences.TryGetValue(columnName, out int count))
                {
                    count++;
                    occurrences[columnName] = count;
                    columnName = $"{columnName}_{count}";
                }
                else
                {
                    occurrences[columnName] = 0;
                }

                result.Add(columnName);
            }

            return result;
        }
        #endregion
    }
}
