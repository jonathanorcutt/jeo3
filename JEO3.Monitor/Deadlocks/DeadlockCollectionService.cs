using JEO3.Core;
using JEO3.Extensions;
using JEO3.Logging;
using JEO3.Monitor.Models;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JEO3.Monitor
{
    /// <summary>
    /// Reads new deadlock events (sp_ProcessLow), persists participants, and publishes to <see cref="DeadlockStore"/>.
    /// Runs on its own cadence so the main poll never waits on the extended-events file read.
    /// </summary>
    public sealed class DeadlockCollectionService : BackgroundService
    {
        private readonly MonitorBootstrapper _bootstrap;
        private readonly DeadlockStore _store;
        private readonly IOptionsMonitor<MonitorSettings> _options;
        private readonly ILogger<DeadlockCollectionService> _logger;
        private readonly List<DeadlockParticipant> _unpersisted = [];

        public DeadlockCollectionService(MonitorBootstrapper bootstrap, DeadlockStore store, IOptionsMonitor<MonitorSettings> options, ILogger<DeadlockCollectionService> logger)
        {
            _bootstrap = bootstrap;
            _store = store;
            _options = options;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await _bootstrap.EnsureReadyAsync().ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromSeconds(MonitorCadence.DeadlockInitialDelaySeconds), stoppingToken).ConfigureAwait(false);

                while (!stoppingToken.IsCancellationRequested)
                {
                    var delaySeconds = MonitorCadence.DeadlockPollSeconds;
                    try { await CollectOnceAsync().ConfigureAwait(false); }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Deadlock collection failed; backing off.");
                        await ExceptionUtility.LogExceptionAsync(ex);
                        delaySeconds = MonitorCadence.DeadlockErrorBackoffSeconds;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) { /* normal shutdown */ }
        }

        private async Task CollectOnceAsync()
        {
            var options = _options.CurrentValue;
            var provider = DatabaseProvider.From(options.ProviderName, options.ConnectionString);
            var schema = EnvironmentResolver.ResolveTablePrefix(options.EnvironmentType);

            var result = await provider.GetDataset(MonitorProcedures.Low(schema)).ConfigureAwait(false);
            if (result.Tables.Count == 0) { return; }

            var hydrated = result.Tables[0].ToList<DeadlockEvent>().Select(HydrateSafely).OrderBy(d => d.Timestamp).ToList();
            if (hydrated.Count == 0) { return; }

            // The procedure has already advanced its watermark, so publish first; participant persistence is retried separately.
            _store.Add(hydrated, options.DeadlockCapacity);
            _unpersisted.AddRange(DeadlockHydrator.ToRows(hydrated));
            await PersistParticipantsAsync(provider).ConfigureAwait(false);
        }

        private DeadlockEvent HydrateSafely(DeadlockEvent evt)
        {
            try { return DeadlockHydrator.Hydrate(evt); }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not parse deadlock XML for event {Id}.", evt.DeadlockEventId); return evt; }
        }

        private async Task PersistParticipantsAsync(IDatabaseProvider provider)
        {
            if (_unpersisted.Count == 0) { return; }
            try
            {
                await provider.UpsertRange<DeadlockParticipant>(_unpersisted.ToList()).ConfigureAwait(false);
                _unpersisted.Clear();
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); /* upsert is keyed, so retrying next cycle is safe */ }
        }
    }
}
