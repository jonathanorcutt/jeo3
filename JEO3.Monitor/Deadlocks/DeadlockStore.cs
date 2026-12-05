using JEO3.Monitor.Models;

namespace JEO3.Monitor
{
    /// <summary>
    /// Singleton hand-off point between the deadlock collector (writer) and the delta/snapshot builder (reader).
    /// Both run in the same process, so a thread-safe in-memory store is all the "sharing" that is needed.
    /// </summary>
    public sealed class DeadlockStore
    {
        private readonly List<DeadlockEvent> _history = [];
        private readonly object _gate = new();

        public void Add(IEnumerable<DeadlockEvent> events, int capacity)
        {
            lock (_gate)
            {
                foreach (var e in events)
                {
                    if (!_history.Any(x => x.Timestamp == e.Timestamp && x.VictimSessionId == e.VictimSessionId)) { _history.Add(e); }
                }
                if (_history.Count > capacity) { _history.RemoveRange(0, _history.Count - capacity); }
            }
        }

        public List<DeadlockEvent> Snapshot() { lock (_gate) { return [.. _history]; } }
    }
}
