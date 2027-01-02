using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;

namespace JEO3.Charts.Monitoring
{
    /// <summary>Interval/aggregation state and series projection shared by the time-series monitor charts.</summary>
    public abstract class TimeSeriesChartBase : MonitorChartBase
    {
        #region Properties
        [Parameter] public ChartIntervalType Interval { get; set; } = ChartIntervalType.Raw;
        [Parameter] public ChartAggregationType Aggregation { get; set; } = ChartAggregationType.Average;
        /// <summary>The parent increments this to clear the chart.</summary>
        [Parameter] public int ClearVersion { get; set; }
        private (ChartIntervalType Interval, ChartAggregationType Aggregation, int ClearVersion)? _applied;
        private DateTime _clearedAt = DateTime.MinValue;
        protected DateTime ClearedAt => _clearedAt;
        #endregion

        #region Series
        /// <summary>Assign each series' Data here, using Project().</summary>
        protected abstract void ApplySeries();

        protected object[] Project<T>(IEnumerable<T> source, Func<T, DateTime> time, Func<T, double> value, int decimals, int movingAverage = 0)
        {
            var samples = source.Where(x => time(x) > _clearedAt).Select(x => new ChartSample(time(x), value(x))).OrderBy(s => s.Timestamp).ToList();

            if (movingAverage > 1)
                samples = MovingAverage(samples, movingAverage);

            return ChartDataAggregator.Aggregate(samples, Interval, Aggregation).Select(s => (object)new object[] { ToLocalText(s.Timestamp), Math.Round(s.Value, decimals) }).ToArray();
        }

        private static List<ChartSample> MovingAverage(List<ChartSample> samples, int window)
        {
            var result = new List<ChartSample>(samples.Count);
            double sum = 0;

            for (var i = 0; i < samples.Count; i++)
            {
                sum += samples[i].Value;
                if (i >= window) sum -= samples[i - window].Value;
                result.Add(new ChartSample(samples[i].Timestamp, sum / Math.Min(i + 1, window)));
            }

            return result;
        }

        private static string ToLocalText(DateTime timestamp)
        {
            if (timestamp.Kind == DateTimeKind.Unspecified) timestamp = DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
            return timestamp.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz");
        }
        #endregion

        #region Lifecycle
        protected override Task RenderInitialAsync(IMonitorSnapshot initial) => RefreshAsync();
        protected override Task AppendDeltasAsync(IMonitorDeltaResponse delta) => RefreshAsync();

        protected override void OnParametersSet()
        {
            var previous = Options;
            base.OnParametersSet();

            if (_applied is { } last && last.ClearVersion != ClearVersion) MarkCleared();

            // Refill the series only when a setting changed or the theme replaced Options.
            var current = (Interval, Aggregation, ClearVersion);
            var changed = _applied != current || !ReferenceEquals(previous, Options);
            _applied = current;
            if (changed) _ = RefreshAsync();
        }

        protected async Task RefreshAsync()
        {
            if (IsDisposed) return;

            try
            {
                ApplySeries();
                await SafeUpdateChartAsync();
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        #endregion

        #region Clear
        private void MarkCleared()
        {
            // Hide everything up to the newest sample; the shared history is left alone.
            var newestWait = WaitHistory.Count > 0 ? WaitHistory.Max(x => x.Timestamp) : DateTime.MinValue;
            var newestPerf = PerformanceHistory.Count > 0 ? PerformanceHistory.Max(x => x.Timestamp) : DateTime.MinValue;
            _clearedAt = newestWait > newestPerf ? newestWait : newestPerf;
        }
        #endregion
    }
}