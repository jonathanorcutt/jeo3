using System.Linq.Expressions;

namespace JEO3.Providers.Extensions
{
    /// <summary>
    /// Provider-specific contract for entity CRUD and raw query execution, implemented once per
    /// database engine (SQL Server, Oracle, PostgreSQL, SQLite). Consumed through the
    /// <see cref="ProviderExtensions"/> facade, which dispatches on the provider type.
    /// </summary>
    internal interface IProviderExtensions
    {
        Task<IReadOnlyList<T>> GetAll<T>(IDatabaseProvider provider) where T : class, new();
        Task<T?> GetById<T, K>(IDatabaseProvider provider, K id) where T : class, new();
        Task<IReadOnlyList<T>> GetByIds<T, K>(IDatabaseProvider provider, IEnumerable<K> ids) where T : class, new();
        Task<T?> GetByCompositeKey<T>(IDatabaseProvider provider, T criteriaEntity) where T : class, new();
        Task<IReadOnlyList<T>> GetByForeignKey<T, K>(IDatabaseProvider provider, Expression<Func<T, K>> fk, K value) where T : class, new();
        Task<IReadOnlyList<T>> GetByForeignKeys<T, K>(IDatabaseProvider provider, Expression<Func<T, K>> fk, IEnumerable<K> values) where T : class, new();
        Task<K> Create<T, K>(IDatabaseProvider provider, T entity) where T : class, new();
        Task<int> Update<T>(IDatabaseProvider provider, T entity) where T : class, new();
        Task<int> UpsertRange<T>(IDatabaseProvider provider, IEnumerable<T> entities) where T : class, new();
        Task<int> UpdateComposite<T>(IDatabaseProvider provider, T entity) where T : class, new();
        Task<int> Delete<T, K>(IDatabaseProvider provider, K id) where T : class, new();

        // Volatile :)
        Task<int?> ExecuteNonQuery(IDatabaseProvider provider, string query, CommandType commandType = CommandType.Text);
        Task<int?> ExecuteScalar(IDatabaseProvider provider, string query, CommandType commandType = CommandType.Text);
    }
}
