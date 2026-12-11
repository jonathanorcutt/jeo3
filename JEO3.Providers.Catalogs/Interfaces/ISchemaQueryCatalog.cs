namespace JEO3.Providers.Catalogs
{
    /// <summary>
    /// Abstraction for database-specific schema introspection queries.
    /// Implementations provide DDL and metadata queries for databases (SQL Server, Oracle, PostgreSQL, SQLite).
    /// Each property returns a SQL query string that retrieves specific schema metadata (tables, columns, procedures, etc.).
    /// </summary>
    public interface ISchemaQueryCatalog
    {
        /// <summary>
        /// Gets the SQL query to retrieve database metadata.
        /// </summary>
        string DatabaseQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve schemas/owner information.
        /// </summary>
        string SchemaQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve table definitions.
        /// </summary>
        string TableQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve column definitions and properties.
        /// </summary>
        string ColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve foreign key relationships between tables.
        /// </summary>
        string RelationQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve index definitions and properties.
        /// </summary>
        string IndexQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve stored procedure definitions.
        /// </summary>
        string StoredProcedureDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve view definitions.
        /// </summary>
        string ViewDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve function definitions.
        /// </summary>
        string FunctionDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve user-defined type definitions.
        /// </summary>
        string UserDefinedTypeDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve stored procedure parameters.
        /// </summary>
        string StoredProcedureParameterQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve function parameters.
        /// </summary>
        string FunctionParameterQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve view column definitions.
        /// </summary>
        string ViewColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve user-defined type column definitions.
        /// </summary>
        string UserDefinedTypeColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve check constraint definitions.
        /// </summary>
        string CheckConstraintQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve extended properties and metadata annotations.
        /// </summary>
        string ExtendedPropertyQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve missing index recommendations.
        /// </summary>
        string MissingIndexQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve index statistics and performance data.
        /// </summary>
        string StatisticQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve trigger definitions.
        /// </summary>
        string TriggerQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve synonym definitions.
        /// </summary>
        string SynonymQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve database principals (users, roles, logins).
        /// </summary>
        string DatabasePrincipalQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve database object permissions.
        /// </summary>
        string DatabasePermissionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve role membership information.
        /// </summary>
        string DatabaseRoleMembershipQuery { get; }

        /// <summary>
        /// Retrieves the SQL query string for the specified schema query type.
        /// </summary>
        /// <param name="queryType">The type of schema query to retrieve</param>
        /// <returns>The SQL query string for the specified type, or <see cref="string.Empty"/> if not implemented</returns>
        string GetQuery(SchemaQueryType queryType);
    }
}
