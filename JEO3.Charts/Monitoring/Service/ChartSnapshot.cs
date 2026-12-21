using JEO3.Contracts;

namespace JEO3.Charts.Monitoring
{

    /// <summary>Charts-library implementation of the contract, so this library never needs a reference to the monitoring library.</summary>
    internal sealed class ChartSnapshot : IMonitorSnapshot
    {
        public DateTime ServerTimeUtc { get; set; }
        public MonitorPollingStatus Status { get; init; }
        public string? LastError { get; init; }

        public IReadOnlyList<IWaitRateSample> History { get; init; } = Array.Empty<IWaitRateSample>();
        public IReadOnlyList<IActiveRequestRow> ActiveRequests { get; init; } = Array.Empty<IActiveRequestRow>();
        public IReadOnlyList<IBlockingRow> BlockingChain { get; init; } = Array.Empty<IBlockingRow>();
        public IReadOnlyList<IDeadlockEvent> RecentDeadlocks { get; init; } = Array.Empty<IDeadlockEvent>();
        public IReadOnlyList<ITopExpensiveQueryRow> TopExpensiveQueries { get; init; } = Array.Empty<ITopExpensiveQueryRow>();
        public IReadOnlyList<IPerformanceMetricRow> PerformanceMetrics { get; init; } = Array.Empty<IPerformanceMetricRow>();
        public IReadOnlyList<IMonitorHistorySample> PerformanceHistory { get; init; } = Array.Empty<IMonitorHistorySample>();

        public IWaitRateSample? LatestWaitRateSample => History.Count > 0 ? History[History.Count - 1] : null;
        public IPerformanceMetricRow? LatestPerformanceHistory => PerformanceMetrics.Count > 0 ? PerformanceMetrics[PerformanceMetrics.Count - 1] : null;
        public IDeadlockEvent? LatestRecentDeadlock => RecentDeadlocks.Count > 0 ? RecentDeadlocks[RecentDeadlocks.Count - 1] : null;
        public IBlockingRow? LatestBlockingChain => BlockingChain.Count > 0 ? BlockingChain[BlockingChain.Count - 1] : null;
        public IActiveRequestRow? LatestActiveRequest => ActiveRequests.Count > 0 ? ActiveRequests[ActiveRequests.Count - 1] : null;
        public ITopExpensiveQueryRow? LatestTopExpensiveQuery => TopExpensiveQueries.Count > 0 ? TopExpensiveQueries[TopExpensiveQueries.Count - 1] : null;
    }
}
