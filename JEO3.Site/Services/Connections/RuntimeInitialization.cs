using System.Collections.Concurrent;

namespace JEO3.Site.Services
{
    public sealed class RuntimeInitialization
    {
        private readonly ConcurrentDictionary<string, Lazy<Task<object>>> _items = new(StringComparer.OrdinalIgnoreCase);

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory) where T : notnull
        {
            var lazy = _items.GetOrAdd(key, _ => new Lazy<Task<object>>(async () => await factory(), LazyThreadSafetyMode.ExecutionAndPublication));
            try { return (T)await lazy.Value; }
            catch { _items.TryRemove(new KeyValuePair<string, Lazy<Task<object>>>(key, lazy)); throw; } // failed init can be retried
        }

        public bool TryGet<T>(string key, out T? value) where T : class
        {
            value = null;
            if (!_items.TryGetValue(key, out var lazy) || !lazy.IsValueCreated || !lazy.Value.IsCompletedSuccessfully) return false;
            value = lazy.Value.Result as T;
            return value != null;
        }

        public void Invalidate(string key) => _items.TryRemove(key, out _); // call when the schema changes / user hits refresh
    }
}