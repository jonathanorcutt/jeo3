using JEO3.Contracts;

namespace JEO3.Monitor
{
    public sealed class MonitorState
    {
        public MonitorPollingStatus Status { get; set; } = MonitorPollingStatus.Stopped;

        public string? LastError { get; set; }
        public IWaitRateSample? Latest => History.Count > 0 ? History[^1] : null;
        public IReadOnlyList<IWaitRateSample> History { get; set; } = [];
        public IReadOnlyList<IActiveRequestRow> ActiveRequests { get; set; } = [];
        public IReadOnlyList<IBlockingRow> BlockingChain { get; set; } = [];
        public IReadOnlyList<IDeadlockEvent> Deadlocks { get; set; } = [];
        public IReadOnlyList<IPerformanceMetricRow> PerformanceMetrics { get; set; } = [];
        public IReadOnlyList<ITopExpensiveQueryRow> TopExpensiveQueries { get; set; } = [];
        public List<double> SparklinePoints { get; set; } = new();
    }
}
