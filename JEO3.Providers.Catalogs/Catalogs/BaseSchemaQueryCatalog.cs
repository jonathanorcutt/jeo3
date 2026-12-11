namespace JEO3.Providers.Catalogs.Catalogs
{
    /// <summary>
    /// Base implementation of database-specific schema query catalog.
    /// Provides a generic query dispatch mechanism via <see cref="GetQuery(SchemaQueryType)"/> that routes
    /// <see cref="SchemaQueryType"/> enums to the appropriate abstract query property.
    /// Derived classes for SQL Server, Oracle, PostgreSQL, and SQLite implement the abstract properties with database-specific DDL.
    /// This class acts as a bridge between the provider-agnostic <see cref="IDatabaseProvider"/> interface
    /// and the provider-specific query implementations.
    /// </summary>
    public abstract class BaseSchemaQueryCatalog : ISchemaQueryCatalog
    {
        /// <summary>
        /// Gets the SQL query to retrieve database metadata.
        /// </summary>
        public abstract string DatabaseQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve schemas/owner information.
        /// </summary>
        public abstract string SchemaQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve table definitions.
        /// </summary>
        public abstract string TableQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve column definitions and properties.
        /// </summary>
        public abstract string ColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve foreign key relationships between tables.
        /// </summary>
        public abstract string RelationQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve index definitions and properties.
        /// </summary>
        public abstract string IndexQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve stored procedure definitions.
        /// </summary>
        public abstract string StoredProcedureDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve view definitions.
        /// </summary>
        public abstract string ViewDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve function definitions.
        /// </summary>
        public abstract string FunctionDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve user-defined type definitions.
        /// </summary>
        public abstract string UserDefinedTypeDefinitionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve stored procedure parameters.
        /// </summary>
        public abstract string StoredProcedureParameterQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve function parameters.
        /// </summary>
        public abstract string FunctionParameterQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve view column definitions.
        /// </summary>
        public abstract string ViewColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve user-defined type column definitions.
        /// </summary>
        public abstract string UserDefinedTypeColumnQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve check constraint definitions.
        /// </summary>
        public abstract string CheckConstraintQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve extended properties and metadata annotations.
        /// </summary>
        public abstract string ExtendedPropertyQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve missing index recommendations.
        /// </summary>
        public abstract string MissingIndexQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve index statistics and performance data.
        /// </summary>
        public abstract string StatisticQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve trigger definitions.
        /// </summary>
        public abstract string TriggerQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve synonym definitions.
        /// </summary>
        public abstract string SynonymQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve database principals (users, roles, logins).
        /// </summary>
        public abstract string DatabasePrincipalQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve database object permissions.
        /// </summary>
        public abstract string DatabasePermissionQuery { get; }

        /// <summary>
        /// Gets the SQL query to retrieve role membership information.
        /// </summary>
        public abstract string DatabaseRoleMembershipQuery { get; }

        /// <summary>
        /// Retrieves the SQL query string for the specified schema query type.
        /// Uses a switch statement to dispatch the <see cref="SchemaQueryType"/> enum to the appropriate abstract property.
        /// </summary>
        /// <param name="queryType">The type of schema query to retrieve</param>
        /// <returns>The SQL query string for the specified type, or <see cref="string.Empty"/> if the query type is unrecognized</returns>
        public string GetQuery(SchemaQueryType queryType)
        {
            switch (queryType)
            {
                case SchemaQueryType.DatabaseQuery:
                    return DatabaseQuery;
                case SchemaQueryType.SchemaQuery:
                    return SchemaQuery;
                case SchemaQueryType.TableQuery:
                    return TableQuery;
                case SchemaQueryType.ColumnQuery:
                    return ColumnQuery;
                case SchemaQueryType.DatabasePermissionQuery:
                    return DatabasePermissionQuery;
                case SchemaQueryType.DatabasePrincipalQuery:
                    return DatabasePrincipalQuery;
                case SchemaQueryType.DatabaseRoleMembershipQuery:
                    return DatabaseRoleMembershipQuery;
                case SchemaQueryType.ExtendedPropertyQuery:
                    return ExtendedPropertyQuery;
                case SchemaQueryType.FunctionDefinitionQuery:
                    return FunctionDefinitionQuery;
                case SchemaQueryType.FunctionParameterQuery:
                    return FunctionParameterQuery;
                case SchemaQueryType.IndexQuery:
                    return IndexQuery;
                case SchemaQueryType.MissingIndexQuery:
                    return MissingIndexQuery;
                case SchemaQueryType.RelationQuery:
                    return RelationQuery;
                case SchemaQueryType.StatisticQuery:
                    return StatisticQuery;
                case SchemaQueryType.StoredProcedureDefinitionQuery:
                    return StoredProcedureDefinitionQuery;
                case SchemaQueryType.StoredProcedureParameterQuery:
                    return StoredProcedureParameterQuery;
                case SchemaQueryType.SynonymQuery:
                    return SynonymQuery;
                case SchemaQueryType.TriggerQuery:
                    return TriggerQuery;
                case SchemaQueryType.UserDefinedTypeColumnQuery:
                    return UserDefinedTypeColumnQuery;
                case SchemaQueryType.UserDefinedTypeDefinitionQuery:
                    return UserDefinedTypeDefinitionQuery;
                case SchemaQueryType.ViewColumnQuery:
                    return ViewColumnQuery;
                case SchemaQueryType.ViewDefinitionQuery:
                    return ViewDefinitionQuery;
                case SchemaQueryType.CheckConstraintQuery:
                    return CheckConstraintQuery;
            }
            return string.Empty;
        }
    }
}
