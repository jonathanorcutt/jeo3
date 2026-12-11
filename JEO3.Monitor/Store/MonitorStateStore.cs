using JEO3.Contracts;

namespace JEO3.Monitor
{
    /// <summary>
    /// Singleton holder for the latest <see cref="MonitorSnapshot"/> produced by the collection
    /// services. Readers (API endpoints) get a consistent, lock-free view via volatile reads;
    /// writers replace the whole snapshot atomically. Starts in <see cref="MonitorPollingStatus.Stopped"/>.
    /// </summary>
    public sealed class MonitorStateStore
    {
        private MonitorSnapshot _current = new() { Status = MonitorPollingStatus.Stopped };

        /// <summary>The most recently published snapshot.</summary>
        public MonitorSnapshot Current => Volatile.Read(ref _current);

        /// <summary>Atomically replaces the current snapshot.</summary>
        public void Replace(MonitorSnapshot snapshot) => Volatile.Write(ref _current, snapshot);

        /// <summary>
        /// Projects the current snapshot into a <see cref="MonitorDeltaResponse"/>, keeping only
        /// history entries newer than <paramref name="sinceUtc"/>.
        /// </summary>
        public MonitorDeltaResponse GetDelta(DateTime sinceUtc)
        {
            var current = Current;

            return new MonitorDeltaResponse
            {
                ServerTimeUtc = DateTime.UtcNow,
                History = current.History
                    .Where(h => h.Timestamp > sinceUtc)
                    .OrderBy(h => h.Timestamp)
                    .ToList(),

                PerformanceHistory = current.PerformanceHistory
                    .Where(p => p.Timestamp > sinceUtc)
                    .OrderBy(p => p.Timestamp)
                    .ToList(),

                RecentDeadlocks = current.RecentDeadlocks
                    .Where(d => d.Timestamp > sinceUtc)
                    .OrderBy(d => d.Timestamp)
                    .ToList(),

                ActiveRequests = current.ActiveRequests,
                BlockingChain = current.BlockingChain,
                TopExpensiveQueries = current.TopExpensiveQueries
            };
        }
    }
}
