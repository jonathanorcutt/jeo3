using System.Data;
using JEO3.Providers.Catalogs;

namespace JEO3.Providers
{
    /// <summary>
    /// Abstraction for database provder implementations supporting multiple database systems (SQL Server, Oracle, PostgreSQL, SQLite).
    /// Provides a unified interface for querying database metadata, executing queries, and retrieving typed result sets.
    /// </summary>
    public interface IDatabaseProvider
    {
        /// <summary>
        /// Gets the connection configuration (connection string, server, database, credentials).
        /// </summary>
        IConnectionDto Connection { get; }

        /// <summary>
        /// Gets the catalog of database-specific schema queries (DDL, metadata queries).
        /// Implementations provide database-specific SQL for introspecting schemas, tables, procedures, etc.
        /// </summary>
        ISchemaQueryCatalog SchemaCatalog { get; }

        /// <summary>
        /// Executes a query and returns a <see cref="DataSet"/> containing one or more result sets.
        /// </summary>
        /// <param name="query">SQL query to execute</param>
        /// <returns>A <see cref="DataSet"/> with query results</returns>
        Task<DataSet> GetDataset(string query);

        /// <summary>
        /// Executes a query and returns a single <see cref="DataTable"/> result set.
        /// </summary>
        /// <param name="query">SQL query to execute</param>
        /// <returns>A <see cref="DataTable"/> with query results</returns>
        Task<DataTable> GetDataTable(string query);

        /// <summary>
        /// Executes a query and hydrates results into a list of type-safe objects.
        /// </summary>
        /// <typeparam name="T">The entity type to hydrate from query results; must be a class with a parameterless constructor</typeparam>
        /// <param name="query">SQL query to execute</param>
        /// <returns>An immutable list of hydrated entities</returns>
        Task<IReadOnlyList<T>> GetInstances<T>(string query) where T : class, new();

        /// <summary>
        /// Executes a schema-specific query from the catalog and hydrates results into a list of type-safe objects.
        /// </summary>
        /// <typeparam name="T">The entity type to hydrate from query results; must be a class with a parameterless constructor</typeparam>
        /// <param name="type">The type of schema query to execute (e.g., tables, columns, procedures)</param>
        /// <returns>An immutable list of hydrated entities populated from the schema query</returns>
        Task<IReadOnlyList<T>> GetInstances<T>(SchemaQueryType type) where T : class, new();
    }
}