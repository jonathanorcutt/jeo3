using System.Data;
using System.Diagnostics;
using System.Collections.Concurrent;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Extensions;
using JEO3.Logging;
using JEO3.Monitor.Models;
using JEO3.Monitor.Services.API;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JEO3.Monitor
{
    public sealed class SqlCollectionService : BackgroundService
    {
        #region Properties
        private MonitorStateStore _store;
        private MonitorSettings _options;
        private HybridCache _cache;
        private ILogger<SqlCollectionService> _logger;
        private readonly LinkedList<WaitRateSample> _history = new();
        private readonly List<DeadlockEvent> _deadlockHistory = [];
        private readonly object _deadlockHistoryLock = new();
        private readonly ConcurrentQueue<DeadlockEvent> _pendingDeadlocks = new();
        private readonly LinkedList<MonitorHistorySample> _performanceHistory = [];
        private Dictionary<string, IWaitStatRow> _prevWaits = new();
        private DateTime _prevSampleUtc;
        private int _cycleCount = 0;
        private string _schemaName = string.Empty;
        private int _Last_X_Minutes_Initial = 5;
        private bool _isInitialRun = true;

        #endregion

        #region Initialization

        public SqlCollectionService(MonitorStateStore store, IOptionsMonitor<MonitorSettings> options, ILogger<SqlCollectionService> logger, HybridCache cache)
        {
            _store = store;
            _options = options.CurrentValue;
            _logger = logger;
            _cache = cache;
        }

        #endregion

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _schemaName = EnvironmentResolver.ResolveTablePrefix(_options.EnvironmentType);
            var builder = new SqlInfrastructureBuilder(_options);

            await builder.Scaffold().ConfigureAwait(false);

            await Task.WhenAll(
                RunPollingLoopAsync(stoppingToken),
                RunDeadlockCollectionLoopAsync(stoppingToken)).ConfigureAwait(false);
        }

        private async Task RunPollingLoopAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PollOnce(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    var isPermissionError = IsPermissionError(ex);
                    var status = isPermissionError ? MonitorPollingStatus.InsufficientPermissions : MonitorPollingStatus.Error;
                    var errorMsg = isPermissionError ? "VIEW SERVER STATE required to query SQL Server DMVs." : ex.Message;
                    _logger.LogWarning(ex, "Monitor poll failed: {Error}", errorMsg);

                    List<DeadlockEvent> deadlockSnapshot;
                    lock (_deadlockHistoryLock)
                    {
                        deadlockSnapshot = [.. _deadlockHistory];
                    }

                    _store.Replace(new MonitorSnapshot
                    {
                        Status = status,
                        LastError = errorMsg,
                        History = _history.ToList(),
                        RecentDeadlocks = deadlockSnapshot
                    });

                    if (isPermissionError)
                        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ConfigureAwait(false);
                }

                var intervalSeconds = Math.Max(_options.PollIntervalSeconds, 1);
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken).ConfigureAwait(false);
            }
        }

        private async Task RunDeadlockCollectionLoopAsync(CancellationToken stoppingToken)
        {
            if (_isInitialRun)
            {
                await Task.Delay(30000);
                _isInitialRun = false;
            }

            var procedure = "EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureLowName, _schemaName) + " @IsInitialLoad = 0";

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
                    var result = await provider.GetDataset(procedure).ConfigureAwait(false);

                    if (result.Tables.Count > 0)
                    {
                        foreach (var deadlock in result.Tables[0].ToList<DeadlockEvent>())
                            _pendingDeadlocks.Enqueue(deadlock);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Deadlock collection failed; retrying.");
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }
        }

        private async Task PollOnce(CancellationToken ct)
        {
            try
            {
                DateTime now = DateTime.Now;
                var sw = Stopwatch.StartNew();
                const int expensiveCadence = 5;

                var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
                _cycleCount++;
                bool runExpensiveQueries = _cycleCount % expensiveCadence == 0;
                bool updateInstanceTimestamp = _cycleCount % expensiveCadence == 0;

                // Wait/performance polling, optional expensive queries, and instance registration are independent.
                var r1Task = provider
                    .GetDataset("EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureHighName, _schemaName) + " @IsInitialLoad = 0");

                Task<DataSet> r2Task = runExpensiveQueries
                    ? provider
                        .GetDataset("EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureMediumName, _schemaName) + " @IsInitialLoad = 0")
                    : null;

                Task updateTask = updateInstanceTimestamp
                    ? provider
                        .ExecuteNonQuery(string.Format(SqlScaffoldingQueries.InsertUpdateMonitorInstanceQuery, _options.UserName, _options.MachineName, _options.ApiBaseUrl, _options.TimestampLastRegistered, _options.TimestampLastActive))
                    : Task.CompletedTask;

                var pending = new List<Task>(3) { r1Task, updateTask };
                if (r2Task != null) pending.Add(r2Task);
                await Task.WhenAll(pending).ConfigureAwait(false);

                _logger?.LogInformation("PollOnce: DB fetch phase completed in {ElapsedMs}ms", sw.Elapsed.TotalMilliseconds);

                DataSet r1 = await r1Task.ConfigureAwait(false);
                DataSet r2 = r2Task != null ? await r2Task.ConfigureAwait(false) : null;

                var sampledAtUtc = DateTime.UtcNow;
                var minTime = DateTime.UtcNow.AddHours(-8);
                var prevTime = _prevSampleUtc > minTime ? _prevSampleUtc : minTime;

                // These are all synchronous, in-memory conversions over data we already fetched above —
                // no I/O involved, so no benefit to wrapping them in Task/awaiting them.
                var rawWaits = r1.Tables[0].ToList<WaitStatRow>();
                var performanceMetrics = r1.Tables[1].ToList<PerformanceMetricRow>();

                var activeRequests = runExpensiveQueries
                    ? r2.Tables[0].ToList<ActiveRequestRow>()
                    : _store.Current.ActiveRequests.ToList();

                var blocking = runExpensiveQueries
                    ? r2.Tables[1].ToList<BlockingRow>()
                    : _store.Current.BlockingChain.ToList();

                var topQueries = runExpensiveQueries
                    ? r2.Tables[2].ToList<TopExpensiveQueryRow>()
                    : _store.Current.TopExpensiveQueries.ToList();

                if (runExpensiveQueries && topQueries.Count == 0)
                {
                    topQueries = _store.Current.TopExpensiveQueries.ToList();
                }

                NormalizeWaitStats(rawWaits);
                NormalizePerformanceMetrics(performanceMetrics);
                rawWaits = rawWaits.Where(v => v.Timestamp > prevTime).ToList();

                var waitSample = ComputeRateSample(rawWaits);
                if (waitSample != null && waitSample.Timestamp != default)
                {
                    _history.AddLast(waitSample);
                }

                var performance = performanceMetrics.FirstOrDefault();
                if (performance != null)
                {
                    _performanceHistory.AddLast(new MonitorHistorySample
                    {
                        Timestamp = sampledAtUtc,
                        Performance = performance,
                        TopExpensiveQueries = topQueries
                    });
                }

                while (_history.Count > _options.HistoryCapacity)
                {
                    _history.RemoveFirst();
                }
                while (_performanceHistory.Count > _options.HistoryCapacity)
                {
                    _performanceHistory.RemoveFirst();
                }

                await ProcessPendingDeadlocksAsync(
                    participants => provider.UpsertRange<DeadlockParticipant>(participants)).ConfigureAwait(false);
                var historyList = _history.OrderByDescending(v => v.Timestamp).Take(_history.Count > 10000 ? 10000 : _history.Count).ToList();
                var performanceHistoryList = _performanceHistory.OrderByDescending(v => v.Timestamp).Take(_performanceHistory.Count > 10000 ? 10000 : _performanceHistory.Count).ToList();

                var snapshot = new MonitorSnapshot
                {
                    ServerTimeUtc = DateTime.UtcNow,
                    Status = MonitorPollingStatus.Polling,
                    LastError = null,
                    History = historyList,
                    ActiveRequests = activeRequests,
                    BlockingChain = blocking,
                    RecentDeadlocks = GetDeadlockHistorySnapshot(),
                    TopExpensiveQueries = topQueries,
                    PerformanceMetrics = performanceMetrics,
                    PerformanceHistory = performanceHistoryList
                };

                if (waitSample != null && waitSample.TopWaits.Count > 0)
                {
                    await provider.UpsertRange<WaitRateSample>(new List<WaitRateSample> { waitSample });
                }

                _store.Replace(snapshot);

                try
                {
                    await _cache.RemoveAsync($"monitor:initial:{_schemaName}", ct);
                }
                catch { }

                var log = Math.Round((DateTime.Now - now).TotalSeconds, 2);
                Trace.WriteLine($"PollOnce - Elapsed {log}sec");
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }

        public async Task PollInitial(CancellationToken ct)
        {
            try
            {
                DateTime now = DateTime.Now;
                var provider = DatabaseProvider.From(_options.ProviderName, _options.ConnectionString);
                var initialLoadParam = 1;

                var initialWindowStartUtc = DateTime.UtcNow.AddMinutes(-_Last_X_Minutes_Initial);
                string minTimeParamStr = initialWindowStartUtc.ToString("yyyy-MM-dd HH:mm:ss.fff");

                var r1Task = provider.GetDataset(
                    "EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureHighName, _schemaName) +
                    " @IsInitialLoad = " + initialLoadParam + ", @MinTimestamp = '" + minTimeParamStr + "'");

                var r2Task = provider.GetDataset(
                    "EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureMediumName, _schemaName) +
                    " @IsInitialLoad = " + initialLoadParam + ", @MinTimestamp = '" + minTimeParamStr + "'");

                var r3Task = provider.GetDataset(
                    "EXEC " + string.Format(SqlScaffoldingQueries.ProcessProcedureLowName, _schemaName) +
                    " @IsInitialLoad = " + initialLoadParam + ", @MinTimestamp = '" + minTimeParamStr + "'");

                await Task.WhenAll(r1Task, r2Task, r3Task).ConfigureAwait(false);

                DataSet r1 = await r1Task.ConfigureAwait(false);
                DataSet r2 = await r2Task.ConfigureAwait(false);
                DataSet r3 = await r3Task.ConfigureAwait(false);

                var rawWaits = r1.Tables[0].ToList<WaitStatRow>();
                var performanceMetrics = r1.Tables[1].ToList<PerformanceMetricRow>();
                var activeRequests = r2.Tables[0].ToList<ActiveRequestRow>();
                var blocking = r2.Tables[1].ToList<BlockingRow>();
                var topQueries = r2.Tables[2].ToList<TopExpensiveQueryRow>();
                var newDeadlocks = r3.Tables[0].ToList<DeadlockEvent>();

                NormalizeWaitStats(rawWaits);
                NormalizePerformanceMetrics(performanceMetrics);

                rawWaits = rawWaits.Where(v => v.Timestamp >= initialWindowStartUtc).ToList();
                performanceMetrics = performanceMetrics.Where(p => p.Timestamp >= initialWindowStartUtc).ToList();

                _history.Clear();
                _performanceHistory.Clear();
                _prevWaits.Clear();

                var sortedWaitIntervals = rawWaits
                    .GroupBy(w => w.Timestamp)
                    .OrderBy(g => g.Key)
                    .ToList();

                DateTime? loopPrevSampleUtc = BuildInitialWaitHistory(sortedWaitIntervals);

                var sortedPerfMetrics = performanceMetrics.OrderBy(p => p.Timestamp).ToList();
                foreach (var perf in sortedPerfMetrics)
                {
                    _performanceHistory.AddLast(new MonitorHistorySample
                    {
                        Timestamp = perf.Timestamp,
                        Performance = perf,
                        TopExpensiveQueries = topQueries
                    });
                }

                while (_history.Count > _options.HistoryCapacity) _history.RemoveFirst();
                while (_performanceHistory.Count > _options.HistoryCapacity) _performanceHistory.RemoveFirst();

                MergeDeadlocks(newDeadlocks);

                _prevSampleUtc = loopPrevSampleUtc ?? DateTime.UtcNow;

                var snapshot = new MonitorSnapshot
                {
                    ServerTimeUtc = DateTime.UtcNow,
                    Status = MonitorPollingStatus.Polling,
                    LastError = null,
                    History = _history.ToList(),
                    ActiveRequests = activeRequests,
                    BlockingChain = blocking,
                    RecentDeadlocks = GetDeadlockHistorySnapshot(),
                    TopExpensiveQueries = topQueries,
                    PerformanceMetrics = performanceMetrics,
                    PerformanceHistory = _performanceHistory.ToList()
                };

                _store.Replace(snapshot);

                var log = Math.Round((DateTime.Now - now).TotalSeconds, 2);
                Trace.WriteLine($"PollOnce - Elapsed {log}sec");
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }

        private static void NormalizeWaitStats(IEnumerable<WaitStatRow> rawWaits)
        {
            foreach (var item in rawWaits)
            {
                item.WaitTimeMs = (long)Math.Round((double)item.WaitTimeMs, 0);
                item.MaxWaitTimeMs = (long)Math.Round((double)item.MaxWaitTimeMs, 0);
                item.SignalWaitTimeMs = (long)Math.Round((double)item.SignalWaitTimeMs, 0);
            }
        }

        private static void NormalizePerformanceMetrics(IEnumerable<PerformanceMetricRow> performanceMetrics)
        {
            foreach (var item in performanceMetrics)
            {
                item.IoStallWriteMs = (long)Math.Round((double)item.IoStallWriteMs, 0);
                item.IoStallReadMs = (long)Math.Round((double)item.IoStallReadMs, 0);
                item.TotalServerMemoryMb = (long)Math.Round((double)item.TotalServerMemoryMb, 0);
                item.SqlMemoryUsageMb = (long)Math.Round((double)item.SqlMemoryUsageMb, 0);
                item.TargetServerMemoryMb = (long)Math.Round((double)item.TargetServerMemoryMb, 0);
                item.BatchRequestsPerSec = (long)Math.Round((double)item.BatchRequestsPerSec, 0);
                item.CpuPercent = (long)Math.Round((double)item.CpuPercent, 0);
                item.PageLifeExpectancy = (long)Math.Round((double)item.PageLifeExpectancy, 0);
                item.MemoryUsagePercent = (long)Math.Round((double)item.MemoryUsagePercent, 0);
            }
        }

        private DateTime? BuildInitialWaitHistory(IEnumerable<IGrouping<DateTime, WaitStatRow>> sortedWaitIntervals)
        {
            DateTime? loopPrevSampleUtc = null;

            foreach (var interval in sortedWaitIntervals)
            {
                var currentTimestamp = interval.Key;

                if (loopPrevSampleUtc.HasValue)
                {
                    double elapsed = Math.Max((currentTimestamp - loopPrevSampleUtc.Value).TotalSeconds, 0.001);
                    var rates = new List<WaitTypeRate>();
                    double totalWaitMs = 0;
                    double totalTasks = 0;

                    foreach (var c in interval)
                    {
                        if (_prevWaits.TryGetValue(c.WaitType, out var prev))
                        {
                            var dWait = Math.Max(c.WaitTimeMs - prev.WaitTimeMs, 0);
                            var dTasks = Math.Max(c.WaitingTasksCount - prev.WaitingTasksCount, 0);
                            var dSignal = Math.Max(c.SignalWaitTimeMs - prev.SignalWaitTimeMs, 0);

                            var waitPerSec = dWait / elapsed;
                            var tasksPerSec = dTasks / elapsed;
                            var signalPerSec = dSignal / elapsed;

                            if (waitPerSec > 0 || tasksPerSec > 0)
                            {
                                rates.Add(new WaitTypeRate
                                {
                                    WaitType = c.WaitType,
                                    WaitMsPerSec = Math.Round(waitPerSec, 1),
                                    WaitingTasksPerSec = Math.Round(tasksPerSec, 1),
                                    SignalWaitMsPerSec = Math.Round(signalPerSec, 1)
                                });
                            }

                            totalWaitMs += waitPerSec;
                            totalTasks += tasksPerSec;
                        }
                    }

                    if (rates.Count > 0)
                    {
                        _history.AddLast(new WaitRateSample
                        {
                            Timestamp = currentTimestamp,
                            TotalWaitMsPerSec = Math.Round(totalWaitMs, 1),
                            TotalWaitingTasksPerSec = Math.Round(totalTasks, 1),
                            ElapsedSeconds = Math.Round(elapsed, 2),
                            TopWaits = rates.OrderByDescending(r => r.WaitMsPerSec).Take(10).ToList()
                        });
                    }
                }

                foreach (var row in interval)
                    _prevWaits[row.WaitType] = row;

                loopPrevSampleUtc = currentTimestamp;
            }

            return loopPrevSampleUtc;
        }

        private List<DeadlockEvent> DrainPendingDeadlocks()
        {
            var deadlocks = new List<DeadlockEvent>();
            while (_pendingDeadlocks.TryDequeue(out var deadlock))
                deadlocks.Add(deadlock);
            return deadlocks;
        }

        private List<DeadlockEvent> MergeDeadlocks(IEnumerable<DeadlockEvent> deadlocks)
        {
            var hydrated = deadlocks.Select(HydrateFromXml).OrderBy(deadlock => deadlock.Timestamp).ToList();
            AddHydratedDeadlocksToHistory(hydrated);
            return hydrated;
        }

        private async Task<List<DeadlockEvent>> ProcessPendingDeadlocksAsync(Func<List<DeadlockParticipant>, Task> upsertParticipants)
        {
            var pending = DrainPendingDeadlocks();
            if (pending.Count == 0)
                return [];

            try
            {
                var hydrated = pending.Select(HydrateFromXml).OrderBy(deadlock => deadlock.Timestamp).ToList();
                await PersistDeadlockParticipantsAsync(upsertParticipants, hydrated).ConfigureAwait(false);
                AddHydratedDeadlocksToHistory(hydrated);
                return hydrated;
            }
            catch
            {
                // Keep the events available for the next delta cycle if hydration or participant persistence fails.
                foreach (var deadlock in pending)
                    _pendingDeadlocks.Enqueue(deadlock);
                throw;
            }
        }

        private void AddHydratedDeadlocksToHistory(IEnumerable<DeadlockEvent> deadlocks)
        {
            lock (_deadlockHistoryLock)
            {
                foreach (var deadlock in deadlocks)
                {
                    if (!_deadlockHistory.Any(existing =>
                        existing.Timestamp == deadlock.Timestamp &&
                        existing.VictimSessionId == deadlock.VictimSessionId))
                    {
                        _deadlockHistory.Add(deadlock);
                    }
                }

                if (_deadlockHistory.Count > _options.DeadlockCapacity)
                    _deadlockHistory.RemoveRange(0, _deadlockHistory.Count - _options.DeadlockCapacity);
            }
        }

        private List<DeadlockEvent> GetDeadlockHistorySnapshot()
        {
            lock (_deadlockHistoryLock)
                return [.. _deadlockHistory];
        }

        private async Task PersistDeadlockParticipantsAsync(Func<List<DeadlockParticipant>, Task> upsertParticipants, IEnumerable<DeadlockEvent> deadlocks)
        {
            var computedParticipants = deadlocks
                .Where(deadlock => deadlock.Participants != null)
                .SelectMany(deadlock => deadlock.Participants!.Select(participant => new DeadlockParticipant
                {
                    DeadlockEventId = deadlock.DeadlockEventId,
                    Timestamp = deadlock.Timestamp,
                    SessionId = participant.SessionId,
                    LoginName = participant.LoginName,
                    HostName = participant.HostName,
                    ProgramName = participant.ProgramName,
                    LastStatement = participant.LastStatement,
                    IsVictim = participant.IsVictim
                }))
                .ToList();

            var dedupedParticipants = computedParticipants
                .GroupBy(participant => (
                    Timestamp: new DateTime(participant.Timestamp.Ticks - (participant.Timestamp.Ticks % TimeSpan.TicksPerMillisecond), participant.Timestamp.Kind),
                    participant.SessionId))
                .Select(group =>
                {
                    var primary = group.FirstOrDefault(participant => participant.IsVictim) ?? group.First();
                    return new DeadlockParticipant
                    {
                        DeadlockEventId = primary.DeadlockEventId,
                        Timestamp = group.Key.Timestamp,
                        SessionId = primary.SessionId,
                        LoginName = primary.LoginName,
                        HostName = primary.HostName,
                        ProgramName = primary.ProgramName,
                        LastStatement = group.Select(participant => participant.LastStatement)
                            .FirstOrDefault(statement => !string.IsNullOrWhiteSpace(statement)) ?? primary.LastStatement,
                        IsVictim = group.Any(participant => participant.IsVictim)
                    };
                })
                .ToList();

            if (dedupedParticipants.Count > 0)
                await upsertParticipants(dedupedParticipants).ConfigureAwait(false);
        }

        private WaitRateSample ComputeRateSample(IReadOnlyList<WaitStatRow> raw)
        {
            DateTime now = DateTime.Now;
            var lastRaw = raw.GroupBy(v => v.Timestamp).OrderByDescending(v => v.Key).FirstOrDefault();
            if (lastRaw == null) { return new(); }

            var currentRecordTime = lastRaw.Key;
            var isFirstSample = _prevSampleUtc == default;
            var elapsed = isFirstSample ? 0d : (currentRecordTime - _prevSampleUtc).TotalSeconds;
            var rates = new List<WaitTypeRate>();
            double totalWaitMs = 0, totalTasks = 0;

            if (!isFirstSample && elapsed > 0.001)
            {
                foreach (var c in lastRaw)
                {
                    _prevWaits.TryGetValue(c.WaitType, out var prev);

                    var dWait = Math.Max(c.WaitTimeMs - (prev?.WaitTimeMs ?? 0), 0);
                    var dTasks = Math.Max(c.WaitingTasksCount - (prev?.WaitingTasksCount ?? 0), 0);
                    var dSignal = Math.Max(c.SignalWaitTimeMs - (prev?.SignalWaitTimeMs ?? 0), 0);

                    var waitPerSec = dWait / elapsed;
                    if (waitPerSec > 0 || dTasks > 0)
                    {
                        rates.Add(new WaitTypeRate
                        {
                            WaitType = c.WaitType,
                            WaitMsPerSec = Math.Round(waitPerSec, 1),
                            WaitingTasksPerSec = Math.Round(dTasks / elapsed, 1),
                            SignalWaitMsPerSec = Math.Round(dSignal / elapsed, 1)
                        });
                    }
                    totalWaitMs += waitPerSec;
                    totalTasks += dTasks / elapsed;
                }
            }

            Trace.WriteLine("ComputeRateSample - " +
                $"WaitRate: Timestamp={currentRecordTime:HH:mm:ss.fff}, " +
                $"Previous={_prevSampleUtc:HH:mm:ss.fff}, " +
                $"Elapsed={elapsed:F3}s, " +
                $"TotalWaitDelta={totalWaitMs * elapsed:F0}ms");
            Trace.WriteLine(
                $"WAIT TIMING: Current={currentRecordTime:O} | " +
                $"Previous={_prevSampleUtc:O} | " +
                $"DifferenceTicks={(currentRecordTime - _prevSampleUtc).Ticks} | " +
                $"ElapsedSeconds={(currentRecordTime - _prevSampleUtc).TotalSeconds:F6}");

            if (isFirstSample || elapsed > 0.001)
            {
                _prevWaits = lastRaw.ToDictionary(r => r.WaitType, r => (IWaitStatRow)r);
                _prevSampleUtc = currentRecordTime;
            }

            var log = Math.Round((DateTime.Now - now).TotalSeconds, 2);
            //Trace.WriteLine($"ComputeRateSample - Elapsed {log}sec");


            return new WaitRateSample
            {
                Timestamp = currentRecordTime,
                TotalWaitMsPerSec = Math.Round(totalWaitMs, 1),
                TotalWaitingTasksPerSec = Math.Round(totalTasks, 1),
                ElapsedSeconds = Math.Round(elapsed, 2),
                TopWaits = rates.OrderByDescending(r => r.WaitMsPerSec).Take(10).ToList(),
            };
        }
        private static bool IsPermissionError(Exception ex)
        {
            var msg = ex.Message;
            return msg.Contains("VIEW SERVER STATE", StringComparison.OrdinalIgnoreCase) || msg.Contains("permission", StringComparison.OrdinalIgnoreCase) || msg.Contains("229", StringComparison.Ordinal) || msg.Contains("297", StringComparison.Ordinal);
        }
        private static DeadlockEvent HydrateFromXml(DeadlockEvent evt)
        {
            if (string.IsNullOrWhiteSpace(evt.RawXml)) return evt;

            var root = System.Xml.Linq.XElement.Parse(evt.RawXml);
            var deadlock = root.Name.LocalName == "deadlock"
                ? root
                : root.Descendants("deadlock").FirstOrDefault();

            if (deadlock is null) return evt;

            var victimIds = deadlock.Element("victim-list")?
                .Elements("victimProcess")
                .Select(v => v.Attribute("id")?.Value)
                .Where(id => !string.IsNullOrEmpty(id))
                .ToHashSet() ?? [];

            var participants = deadlock.Element("process-list")?
                .Elements("process")
                .Select(p => new DeadlockParticipant
                {
                    DeadlockEventId = evt.DeadlockEventId,
                    Timestamp = evt.Timestamp,
                    SessionId = int.TryParse(p.Attribute("spid")?.Value, out var spid) ? spid : -1,
                    LoginName = p.Attribute("loginname")?.Value ?? "",
                    HostName = p.Attribute("hostname")?.Value ?? "",
                    ProgramName = p.Attribute("clientapp")?.Value ?? "",
                    LastStatement = p.Element("inputbuf")?.Value?.Trim() ?? "",
                    IsVictim = victimIds.Contains(p.Attribute("id")?.Value ?? ""),
                })
                .ToList() ?? [];

            return new DeadlockEvent
            {
                DeadlockEventId = evt.DeadlockEventId,
                Timestamp = evt.Timestamp,
                VictimSessionId = evt.VictimSessionId,
                RawXml = evt.RawXml,
                Participants = participants,
            };
        }
    }
}