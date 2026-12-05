using JEO3.Contracts;
using JEO3.Logging;

namespace JEO3.Charts.Monitoring
{
    public sealed class MonitorChartDataService : IMonitorChartDataService, IAsyncDisposable
    {
        #region Properties
        public event Action<IMonitorDeltaResponse>? OnDelta;
        public IMonitorSnapshot? CurrentSnapshot { get { lock (_gate) return _hasData ? BuildSnapshot() : null; } }
        public MonitorChartDataService(IMonitorApiClient apiClient) => _apiClient = apiClient;

        private static bool _started = false;
        private const int MaxRetention = 60000;
        private const int MaxDeadlocks = 2000;
        private static readonly TimeSpan Overlap = TimeSpan.FromSeconds(15);

        private readonly IMonitorApiClient _apiClient;
        private readonly SemaphoreSlim _startLock = new(1, 1);
        private readonly object _gate = new();
        private Task? _pollingTask;
        private CancellationTokenSource? _cts;

        // Rolling window owned by this service. Always touch under _gate.
        private readonly List<IWaitRateSample> _history = new();
        private readonly List<IMonitorHistorySample> _perf = new();
        private readonly List<IDeadlockEvent> _deadlocks = new();
        private IReadOnlyList<IActiveRequestRow> _active = Array.Empty<IActiveRequestRow>();
        private IReadOnlyList<IBlockingRow> _blocking = Array.Empty<IBlockingRow>();
        private IReadOnlyList<ITopExpensiveQueryRow> _top = Array.Empty<ITopExpensiveQueryRow>();
        private MonitorPollingStatus _status;
        private string? _lastError;
        private bool _hasData;
        private DateTime _cursor; // replaces _lastServerTimeUtc: newest sample timestamp minus Overlap
        #endregion

        #region Start / Poll
        public async Task EnsureStartedAsync()
        {
            if (_pollingTask != null || _started) return;
            await _startLock.WaitAsync();
            try
            {
                if (_pollingTask != null) return;
                _started = true;
                var initial = await _apiClient.GetInitialSnapshotAsync();
                if (initial != null) ApplyCore(initial.ServerTimeUtc, initial.Status, initial.LastError, initial.History, initial.PerformanceHistory, initial.RecentDeadlocks, initial.ActiveRequests, initial.BlockingChain, initial.TopExpensiveQueries);
                _cts = new CancellationTokenSource();
                _pollingTask = PollAsync(_cts.Token);
            }
            finally { _startLock.Release(); }
        }

        private async Task PollAsync(CancellationToken token)
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
                while (!token.IsCancellationRequested && await timer.WaitForNextTickAsync(token))
                {
                    try
                    {
                        DateTime since;
                        lock (_gate) since = _cursor;
                        var delta = await _apiClient.GetDeltaAsync(since, token);
                        if (delta != null) ApplyCore(delta.ServerTimeUtc, delta.Status, delta.LastError, delta.History, delta.PerformanceHistory, delta.RecentDeadlocks, delta.ActiveRequests, delta.BlockingChain, delta.TopExpensiveQueries);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { ExceptionUtility.LogException(ex); }
                }
            }
            catch (OperationCanceledException) { }
        }
        #endregion

        #region Merge
        public IMonitorSnapshot? Attach(Action<IMonitorDeltaResponse> handler)
        {
            lock (_gate)
            {
                OnDelta += handler;
                return _hasData ? BuildSnapshot() : null;
            }
        }

        private void ApplyCore(DateTime serverTimeUtc, MonitorPollingStatus status, string? lastError, IEnumerable<IWaitRateSample>? history, IEnumerable<IMonitorHistorySample>? perf, IEnumerable<IDeadlockEvent>? deadlocks, IReadOnlyList<IActiveRequestRow>? active, IReadOnlyList<IBlockingRow>? blocking, IReadOnlyList<ITopExpensiveQueryRow>? top)
        {
            lock (_gate)
            {
                var freshHistory = Merge(_history, history, x => x.Timestamp);
                var freshPerf = Merge(_perf, perf, x => x.Timestamp);

                var freshDeadlocks = new List<IDeadlockEvent>();
                if (deadlocks != null)
                {
                    foreach (var dl in deadlocks)
                    {
                        if (_deadlocks.Any(d => d.Timestamp == dl.Timestamp && d.VictimSessionId == dl.VictimSessionId)) continue;
                        _deadlocks.Add(dl);
                        freshDeadlocks.Add(dl);
                    }
                    if (freshDeadlocks.Count > 0) _deadlocks.Sort((a, b) => a.Timestamp.CompareTo(b.Timestamp));
                    if (_deadlocks.Count > MaxDeadlocks) _deadlocks.RemoveRange(0, _deadlocks.Count - MaxDeadlocks);
                }

                _status = status;
                _lastError = lastError;
                _hasData = true;
                if (active != null) _active = active;
                if (blocking != null) _blocking = blocking;
                if (top != null && top.Count > 0) _top = top; // sticky, same as MonitorBase

                var newest = DateTime.MinValue;
                if (_history.Count > 0) newest = _history[^1].Timestamp;
                if (_perf.Count > 0 && _perf[^1].Timestamp > newest) newest = _perf[^1].Timestamp;
                if (newest > DateTime.MinValue) _cursor = newest - Overlap;

                var fresh = new ChartDelta { ServerTimeUtc = serverTimeUtc, Status = status, LastError = lastError, History = freshHistory, PerformanceHistory = freshPerf, RecentDeadlocks = freshDeadlocks, ActiveRequests = _active, BlockingChain = _blocking, TopExpensiveQueries = _top };

                // Fired inside the lock on purpose: handlers only queue work via InvokeAsync, and this guarantees
                // a component that attaches never sees a delta that is already inside the snapshot it was handed.
                var handlers = OnDelta;
                if (handlers == null) return;
                foreach (Action<IMonitorDeltaResponse> h in handlers.GetInvocationList())
                {
                    try { h(fresh); }
                    catch (Exception ex) { ExceptionUtility.LogException(ex); }
                }
            }
        }

        /// <summary>
        /// Incoming wins for the time range it covers. Anything at or after the first incoming timestamp is replaced,
        /// older data is untouched. Returns only the items newer than what the list held before (what charts should append).
        /// </summary>
        private static List<T> Merge<T>(List<T> list, IEnumerable<T>? incoming, Func<T, DateTime> ts)
        {
            var items = incoming?.OrderBy(ts).ToList();
            if (items == null || items.Count == 0) return new List<T>();

            var previousNewest = list.Count > 0 ? ts(list[^1]) : DateTime.MinValue;
            var from = ts(items[0]);
            if (previousNewest >= from) list.RemoveAll(x => ts(x) >= from);

            list.AddRange(items);
            if (list.Count > MaxRetention) list.RemoveRange(0, list.Count - MaxRetention);

            return items.Where(x => ts(x) > previousNewest).ToList();
        }

        private ChartSnapshot BuildSnapshot() => new ChartSnapshot { ServerTimeUtc = DateTime.UtcNow, Status = _status, LastError = _lastError, History = _history.ToList(), PerformanceHistory = _perf.ToList(), RecentDeadlocks = _deadlocks.ToList(), ActiveRequests = _active, BlockingChain = _blocking, TopExpensiveQueries = _top };
        #endregion

        public async ValueTask DisposeAsync()
        {
            _cts?.Cancel();
            if (_pollingTask != null) { try { await _pollingTask; } catch (OperationCanceledException) { } }
        }
    }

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