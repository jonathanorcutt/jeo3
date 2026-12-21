using JEO3.Contracts;

namespace JEO3.Charts.Monitoring
{
    internal sealed class ChartDelta : IMonitorDeltaResponse
    {
        public DateTime ServerTimeUtc { get; set; }
        public MonitorPollingStatus Status { get; init; }
        public string? LastError { get; init; }

        public IReadOnlyList<IWaitRateSample> History { get; init; } = Array.Empty<IWaitRateSample>();
        public IReadOnlyList<IMonitorHistorySample> PerformanceHistory { get; init; } = Array.Empty<IMonitorHistorySample>();
        public IReadOnlyList<IDeadlockEvent> RecentDeadlocks { get; init; } = Array.Empty<IDeadlockEvent>();

        public IReadOnlyList<IActiveRequestRow> ActiveRequests { get; init; } = Array.Empty<IActiveRequestRow>();
        public IReadOnlyList<IBlockingRow> BlockingChain { get; init; } = Array.Empty<IBlockingRow>();
        public IReadOnlyList<ITopExpensiveQueryRow> TopExpensiveQueries { get; init; } = Array.Empty<ITopExpensiveQueryRow>();
    }
}
