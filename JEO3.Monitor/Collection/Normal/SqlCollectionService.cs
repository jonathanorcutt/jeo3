using System.Data;
using System.Diagnostics;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Extensions;
using JEO3.Logging;
using JEO3.Monitor.JEO3.Monitor;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JEO3.Monitor
{
    /// <summary>
    /// Polls the high/medium tiers, computes wait-rate deltas and publishes <see cref="MonitorSnapshot"/>s to the state store.
    /// Deadlocks are collected independently by <see cref="DeadlockCollectionService"/> and merged in from <see cref="DeadlockStore"/>.
    /// </summary>
    public sealed class SqlCollectionService : BackgroundService
    {
        private readonly MonitorStateStore _store;
        private readonly MonitorSettings _options;
        private readonly HybridCache _cache;
        private readonly ILogger<SqlCollectionService> _logger;
        private readonly MonitorBootstrapper _bootstrap;
        private readonly DeadlockStore _deadlocks;
        private readonly string _schemaName;

        private readonly MonitorHistory _history = new();
        private readonly WaitRateCalculator _waitRates = new();
        private readonly SemaphoreSlim _stateGate = new(1, 1); // PollInitial is public and can race the background loop
        private int _cycleCount;
        private DateTime _lastPurgeUtc = DateTime.UtcNow;

        public SqlCollectionService(MonitorStateStore store, IOptionsMonitor<MonitorSettings> options, ILogger<SqlCollectionService> logger, HybridCache cache, MonitorBootstrapper bootstrap, DeadlockStore deadlocks)
        {
            _store = store;
            _options = options.CurrentValue;
            _logger = logger;
            _cache = cache;
            _bootstrap = bootstrap;
            _deadlocks = deadlocks;
            _schemaName = EnvironmentResolver.ResolveTablePrefix(_options.EnvironmentType);
        }

        #region Background loop

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await _bootstrap.EnsureReadyAsync().ConfigureAwait(false);
            _lastPurgeUtc = DateTime.UtcNow;

            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(Math.Max(_options.PollIntervalSeconds, 1));
                try
                {
                    await PollOnce(stoppingToken).ConfigureAwait(false);
                    await PurgeIfDueAsync().ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { if (await PublishFailureAsync(ex).ConfigureAwait(false)) { delay = TimeSpan.FromSeconds(MonitorCadence.PermissionErrorBackoffSeconds); } }

                try { await Task.Delay(delay, stoppingToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }

        /// <summary>Publishes an error snapshot. Returns true when the failure is a permissions problem worth backing off for.</summary>
        private async Task<bool> PublishFailureAsync(Exception ex)
        {
            var isPermission = MonitorErrors.IsPermissionError(ex);
            var message = isPermission ? MonitorErrors.PermissionMessage : ex.Message;
            _logger.LogWarning(ex, "Monitor poll failed: {Error}", message);
            await ExceptionUtility.LogExceptionAsync(ex);

            _store.Replace(new MonitorSnapshot { Status = isPermission ? MonitorPollingStatus.InsufficientPermissions : MonitorPollingStatus.Error, LastError = message, History = _history.Waits(), RecentDeadlocks = _deadlocks.Snapshot() });
            return isPermission;
        }

        private async Task PurgeIfDueAsync()
        {
            if (DateTime.UtcNow - _lastPurgeUtc < TimeSpan.FromMinutes(MonitorCadence.PurgeEveryMinutes)) { return; }
            _lastPurgeUtc = DateTime.UtcNow;
            await _bootstrap.PurgeAsync().ConfigureAwait(false);
        }

        #endregion

        #region Live poll

        private async Task PollOnce(CancellationToken ct)
        {
            await _stateGate.WaitAsync(ct).ConfigureAwait(false);
            try { await PollOnceCore(ct).ConfigureAwait(false); }
            finally { _stateGate.Release(); }
        }

        private async Task PollOnceCore(CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
            var runExpensive = ++_cycleCount % MonitorCadence.ExpensiveEveryNCycles == 0;

            // Wait/performance polling, the optional expensive tier, and the instance heartbeat are independent.
            var highTask = provider.GetDataset(MonitorProcedures.High(_schemaName));
            var mediumTask = runExpensive ? provider.GetDataset(MonitorProcedures.Medium(_schemaName)) : null;
            var heartbeatTask = runExpensive ? HeartbeatAsync(provider) : Task.CompletedTask;
            await Task.WhenAll(highTask, (Task?)mediumTask ?? Task.CompletedTask, heartbeatTask).ConfigureAwait(false);
            _logger.LogInformation("PollOnce: DB fetch phase completed in {ElapsedMs}ms", sw.Elapsed.TotalMilliseconds);

            var high = await highTask.ConfigureAwait(false);
            var medium = mediumTask != null ? await mediumTask.ConfigureAwait(false) : null;
            var current = _store.Current;

            var rawWaits = high.Tables[0].ToList<WaitStatRow>();
            var performanceMetrics = high.Tables[1].ToList<PerformanceMetricRow>();
            var activeRequests = medium != null ? medium.Tables[0].ToList<ActiveRequestRow>() : current.ActiveRequests.ToList();
            var blocking = medium != null ? medium.Tables[1].ToList<BlockingRow>() : current.BlockingChain.ToList();
            var topQueries = medium != null ? medium.Tables[2].ToList<TopExpensiveQueryRow>() : current.TopExpensiveQueries.ToList();
            if (medium != null && topQueries.Count == 0) { topQueries = current.TopExpensiveQueries.ToList(); }

            MonitorNormalizer.WaitStats(rawWaits);
            MonitorNormalizer.PerformanceMetrics(performanceMetrics);

            var sampledAtUtc = DateTime.UtcNow;
            var floor = sampledAtUtc.AddHours(-MonitorCadence.WaitFilterWindowHours);
            var sinceTime = _waitRates.PrevSampleUtc > floor ? _waitRates.PrevSampleUtc : floor;
            var waitSample = _waitRates.ComputeLatest(rawWaits.Where(v => v.Timestamp > sinceTime).ToList());

            if (waitSample != null && waitSample.Timestamp != default) { _history.AddWait(waitSample); }
            var performance = performanceMetrics.FirstOrDefault();
            if (performance != null) { _history.AddPerformance(new MonitorHistorySample { Timestamp = sampledAtUtc, Performance = performance, TopExpensiveQueries = topQueries }); }
            _history.Trim(_options.HistoryCapacity);

            var snapshot = BuildSnapshot(_history.WaitsNewestFirst(MonitorCadence.MaxSnapshotSamples), activeRequests, blocking, topQueries, performanceMetrics, _history.PerformanceNewestFirst(MonitorCadence.MaxSnapshotSamples));

            if (waitSample != null && waitSample.TopWaits.Count > 0) { await provider.UpsertRange<WaitRateSample>(new List<WaitRateSample> { waitSample }).ConfigureAwait(false); }
            _store.Replace(snapshot);

            try { await _cache.RemoveAsync($"monitor:initial:{_schemaName}", ct).ConfigureAwait(false); }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); }

            Trace.WriteLine($"PollOnce - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
        }

        private Task HeartbeatAsync(IDatabaseProvider provider)
        {
            _options.TimestampLastActive = DateTime.UtcNow; // previously never refreshed, so the heartbeat kept writing the startup time
            return provider.ExecuteNonQuery(MonitorInstanceSql.Build(_options));
        }

        #endregion

        #region Initial load

        /// <summary>Rebuilds history for the last few minutes. Public entry point used when a client first connects.</summary>
        public async Task PollInitial(CancellationToken ct)
        {
            try
            {
                await _bootstrap.EnsureReadyAsync().ConfigureAwait(false);
                await _stateGate.WaitAsync(ct).ConfigureAwait(false);
                try { await PollInitialCore().ConfigureAwait(false); }
                finally { _stateGate.Release(); }
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); }
        }
        //private async Task PollInitialCore(MonitorAggregationInterval interval = MonitorAggregationInterval.Seconds30)
        //{
        //    var sw = Stopwatch.StartNew();
        //    var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
        //    var windowStartUtc = DateTime.UtcNow.AddMinutes(-MonitorCadence.InitialWindowMinutes);

        //    var highTask = provider.GetDataset(MonitorProcedures.High(_schemaName, true, windowStartUtc));
        //    var mediumTask = provider.GetDataset(MonitorProcedures.Medium(_schemaName, true, windowStartUtc));
        //    var lowTask = provider.GetDataset(MonitorProcedures.Low(_schemaName, true, windowStartUtc));
        //    await Task.WhenAll(highTask, mediumTask, lowTask).ConfigureAwait(false);

        //    var high = await highTask.ConfigureAwait(false);
        //    var medium = await mediumTask.ConfigureAwait(false);
        //    var low = await lowTask.ConfigureAwait(false);

        //    var rawWaits = high.Tables[0].ToList<WaitStatRow>();
        //    var performanceMetrics = high.Tables[1].ToList<PerformanceMetricRow>();
        //    var activeRequests = medium.Tables[0].ToList<ActiveRequestRow>();
        //    var blocking = medium.Tables[1].ToList<BlockingRow>();
        //    var topQueries = medium.Tables[2].ToList<TopExpensiveQueryRow>();

        //    MonitorNormalizer.WaitStats(rawWaits);
        //    MonitorNormalizer.PerformanceMetrics(performanceMetrics);
        //    rawWaits = rawWaits.Where(v => v.Timestamp >= windowStartUtc).ToList();
        //    performanceMetrics = performanceMetrics.Where(p => p.Timestamp >= windowStartUtc).ToList();

        //    // Aggregate raw rows before rate computation / history hydration (or pass interval from _options).
        //    var aggregatedWaits = MonitorAggregator.Aggregate(rawWaits, interval);
        //    performanceMetrics = MonitorAggregator.Aggregate(performanceMetrics, interval).ToList();
        //    activeRequests = MonitorAggregator.Aggregate(activeRequests, interval).ToList();
        //    topQueries = MonitorAggregator.Aggregate(topQueries, interval).ToList();

        //    _history.Clear();
        //    _waitRates.Reset();
        //    var waitSamples = MonitorAggregator.Aggregate(_waitRates.BuildHistory(aggregatedWaits), interval);
        //    foreach (var sample in waitSamples)
        //    {
        //        _history.AddWait(sample);
        //    }

        //    foreach (var perf in performanceMetrics.OrderBy(p => p.Timestamp))
        //    {
        //        _history.AddPerformance(new MonitorHistorySample
        //        {
        //            Timestamp = perf.Timestamp,
        //            Performance = perf,
        //            TopExpensiveQueries = topQueries
        //        });
        //    }
        //    _history.Trim(_options.HistoryCapacity);

        //    _deadlocks.Add(low.Tables[0].ToList<DeadlockEvent>().Select(DeadlockHydrator.Hydrate).OrderBy(d => d.Timestamp), _options.DeadlockCapacity);

        //    // Note: the initial snapshot is oldest-first while PollOnce publishes newest-first; preserved from the original.
        //    _store.Replace(BuildSnapshot(_history.Waits(), activeRequests, blocking, topQueries, performanceMetrics, _history.Performance()));
        //    Trace.WriteLine($"PollInitial - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
        //}
        private async Task PollInitialCore()
        {
            var sw = Stopwatch.StartNew();
            var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
            var windowStartUtc = DateTime.UtcNow.AddMinutes(-MonitorCadence.InitialWindowMinutes);

            var highTask = provider.GetDataset(MonitorProcedures.High(_schemaName, true, windowStartUtc));
            var mediumTask = provider.GetDataset(MonitorProcedures.Medium(_schemaName, true, windowStartUtc));
            var lowTask = provider.GetDataset(MonitorProcedures.Low(_schemaName, true, windowStartUtc));
            await Task.WhenAll(highTask, mediumTask, lowTask).ConfigureAwait(false);

            var high = await highTask.ConfigureAwait(false);
            var medium = await mediumTask.ConfigureAwait(false);
            var low = await lowTask.ConfigureAwait(false);

            var rawWaits = high.Tables[0].ToList<WaitStatRow>();
            var performanceMetrics = high.Tables[1].ToList<PerformanceMetricRow>();
            var activeRequests = medium.Tables[0].ToList<ActiveRequestRow>();
            var blocking = medium.Tables[1].ToList<BlockingRow>();
            var topQueries = medium.Tables[2].ToList<TopExpensiveQueryRow>();

            MonitorNormalizer.WaitStats(rawWaits);
            MonitorNormalizer.PerformanceMetrics(performanceMetrics);
            rawWaits = rawWaits.Where(v => v.Timestamp >= windowStartUtc).ToList();
            performanceMetrics = performanceMetrics.Where(p => p.Timestamp >= windowStartUtc).ToList();

            _history.Clear();
            _waitRates.Reset();
            foreach (var sample in _waitRates.BuildHistory(rawWaits))
            {
                _history.AddWait(sample);
            }
            foreach (var perf in performanceMetrics.OrderBy(p => p.Timestamp))
            {
                _history.AddPerformance(new MonitorHistorySample { Timestamp = perf.Timestamp, Performance = perf, TopExpensiveQueries = topQueries });
            }
            _history.Trim(_options.HistoryCapacity);

            _deadlocks.Add(low.Tables[0].ToList<DeadlockEvent>().Select(DeadlockHydrator.Hydrate).OrderBy(d => d.Timestamp), _options.DeadlockCapacity);

            // Note: the initial snapshot is oldest-first while PollOnce publishes newest-first; preserved from the original.
            _store.Replace(BuildSnapshot(_history.Waits(), activeRequests, blocking, topQueries, performanceMetrics, _history.Performance()));
            Trace.WriteLine($"PollInitial - Elapsed {sw.Elapsed.TotalSeconds:F2}sec");
        }

        #endregion

        private MonitorSnapshot BuildSnapshot(List<WaitRateSample> history, List<ActiveRequestRow> active, List<BlockingRow> blocking, List<TopExpensiveQueryRow> topQueries, List<PerformanceMetricRow> metrics, List<MonitorHistorySample> performanceHistory) => new()
        {
            ServerTimeUtc = DateTime.UtcNow,
            Status = MonitorPollingStatus.Polling,
            LastError = null,
            History = history,
            ActiveRequests = active,
            BlockingChain = blocking,
            RecentDeadlocks = _deadlocks.Snapshot(),
            TopExpensiveQueries = topQueries,
            PerformanceMetrics = metrics,
            PerformanceHistory = performanceHistory
        };
    }
}
