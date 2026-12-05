using JEO3.Monitor.Models;

namespace JEO3.Monitor
{
    /// <summary>Owns the two rolling sample buffers and their capacity trimming. Not thread-safe; callers serialize access.</summary>
    internal sealed class MonitorHistory
    {
        private readonly LinkedList<WaitRateSample> _waits = new();
        private readonly LinkedList<MonitorHistorySample> _performance = new();

        public void AddWait(WaitRateSample sample) => _waits.AddLast(sample);
        public void AddPerformance(MonitorHistorySample sample) => _performance.AddLast(sample);

        public void Clear() { _waits.Clear(); _performance.Clear(); }

        public void Trim(int capacity)
        {
            while (_waits.Count > capacity) { _waits.RemoveFirst(); }
            while (_performance.Count > capacity) { _performance.RemoveFirst(); }
        }

        public List<WaitRateSample> Waits() => _waits.ToList();
        public List<MonitorHistorySample> Performance() => _performance.ToList();
        public List<WaitRateSample> WaitsNewestFirst(int max) => _waits.OrderByDescending(v => v.Timestamp).Take(max).ToList();
        public List<MonitorHistorySample> PerformanceNewestFirst(int max) => _performance.OrderByDescending(v => v.Timestamp).Take(max).ToList();
    }
}
