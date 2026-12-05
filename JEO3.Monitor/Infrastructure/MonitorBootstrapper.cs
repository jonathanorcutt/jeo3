using JEO3.Monitor.Models;
using JEO3.Monitor.Services.API;
using Microsoft.Extensions.Options;

namespace JEO3.Monitor
{
    /// <summary>Runs schema scaffolding exactly once; every background service awaits <see cref="EnsureReadyAsync"/> before touching the database.</summary>
    public sealed class MonitorBootstrapper
    {
        private readonly SqlInfrastructureBuilder _builder;
        private readonly Lazy<Task> _ready;

        public MonitorBootstrapper(IOptionsMonitor<MonitorSettings> options)
        {
            _builder = new SqlInfrastructureBuilder(options.CurrentValue);
            _ready = new Lazy<Task>(() => _builder.Scaffold());
        }

        public Task EnsureReadyAsync() => _ready.Value;
        public Task<bool> PurgeAsync() => _builder.PurgeHistoricalData(MonitorCadence.RetentionHours);
    }
}
