using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class WaitRateChart : MonitorChartBase
    {
        #region Properties
        [Parameter] public override string Width { get; set; } = "100%";
        [Parameter] public override string Height { get; set; } = "100%";

        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.WaitRateChart_Options;
        private ChartIntervalType _interval = ChartIntervalType.Raw;
        private ChartAggregationType _aggregation = ChartAggregationType.Average;

        // Raw Data Lists
        private readonly List<ChartSample> _ioRawData = new(MaxRetention);
        private readonly List<ChartSample> _memoryRawData = new(MaxRetention);
        private readonly List<ChartSample> _cpuRawData = new(MaxRetention);
        private readonly List<ChartSample> _waitRawData = new(MaxRetention);
        private readonly List<ChartSample> _deadlockRawData = new(MaxRetention);

        // Aggregated / Display Data Lists
        private readonly List<object> _ioData = new(MaxRetention);
        private readonly List<object> _memoryData = new(MaxRetention);
        private readonly List<object> _cpuData = new(MaxRetention);
        private readonly List<object> _waitData = new(MaxRetention);
        private readonly List<object> _deadlockData = new(MaxRetention);

        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null) return;

            _ioRawData.Clear();
            _memoryRawData.Clear();
            _cpuRawData.Clear();
            _waitRawData.Clear();

            _memoryData.Clear();
            _ioData.Clear();
            _cpuData.Clear();
            _waitData.Clear();

            // Process Waits
            if (initial.History != null)
            {
                foreach (var sample in initial.History.OrderBy(h => h.Timestamp))
                {
                    AddWaitSample(sample);
                }
            }

            // Process Performance (CPU, Memory, IO)
            if (initial.PerformanceHistory != null)
            {
                foreach (var perf in initial.PerformanceHistory.OrderBy(h => h.Timestamp))
                {
                    AddPerformanceSample(perf);
                }
            }

            // Process Deadlocks
            if (initial.RecentDeadlocks != null && initial.RecentDeadlocks.Count > 0)
            {
                await AddDeadlocks(initial.RecentDeadlocks);
            }

            RebuildDisplayData();
            await UpdateSeriesData();
            await SafeUpdateChartAsync();
        }
        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            bool hasUpdates = false;

            // Process new Waits
            if (delta.History != null && delta.History.Count > 0)
            {
                foreach (var sample in delta.History.OrderBy(h => h.Timestamp))
                {
                    AddWaitSample(sample);
                }
                hasUpdates = true;
            }

            // Process new Performance
            if (delta.PerformanceHistory != null && delta.PerformanceHistory.Count > 0)
            {
                foreach (var perf in delta.PerformanceHistory.OrderBy(h => h.Timestamp))
                {
                    AddPerformanceSample(perf);
                }
                hasUpdates = true;
            }

            // Process Deadlocks
            if (delta.RecentDeadlocks != null && delta.RecentDeadlocks.Count > 0)
            {
                hasUpdates = await AddDeadlocks(delta.RecentDeadlocks);
            }

            if (hasUpdates)
            {
                RebuildDisplayData();
                await UpdateSeriesData();
                await SafeUpdateChartAsync();
            }
        }
        private void AddWaitSample(IWaitRateSample sample)
        {
            _waitRawData.Add(new ChartSample(sample.Timestamp, sample.TotalWaitMsPerSec));

            if (_waitRawData.Count > MaxRetention)
                _waitRawData.RemoveAt(0);
        }
        private void AddPerformanceSample(IMonitorHistorySample sample)
        {
            if (sample.Performance == null) return;

            _cpuRawData.Add(new ChartSample(sample.Timestamp, sample.Performance.CpuPercent));
            _memoryRawData.Add(new ChartSample(sample.Timestamp, sample.Performance.TargetServerMemoryMb));
            _ioRawData.Add(new ChartSample(sample.Timestamp, sample.Performance.IoStallReadMs * .3));

            if (_ioRawData.Count > MaxRetention) _ioRawData.RemoveAt(0);
            if (_memoryRawData.Count > MaxRetention) _memoryRawData.RemoveAt(0);
            if (_cpuRawData.Count > MaxRetention) _cpuRawData.RemoveAt(0);
        }
        private Task<bool> AddDeadlocks(IReadOnlyList<IDeadlockEvent> recentDeadlocks)
        {
            if (recentDeadlocks == null || recentDeadlocks.Count == 0)
                return Task.FromResult(false);

            var minTimestamp = _waitRawData.Any() ? _waitRawData.Min(v => v.Timestamp) : DateTime.MinValue;

            var grouped = recentDeadlocks
                .Where(v => v.Timestamp >= minTimestamp)
                .OrderBy(h => h.Timestamp)
                .GroupBy(v => new DateTime(v.Timestamp.Year, v.Timestamp.Month, v.Timestamp.Day, v.Timestamp.Hour, v.Timestamp.Minute, 0, v.Timestamp.Kind))
                .Select(v => new { Timestamp = v.Key, Count = v.Count() });

            foreach (var sample in grouped)
            {
                int existingIndex = _deadlockRawData.FindIndex(v => v.Timestamp == sample.Timestamp);
                if (existingIndex >= 0)
                {
                    var existing = _deadlockRawData[existingIndex];
                    _deadlockRawData[existingIndex] = new ChartSample(existing.Timestamp, existing.Value + sample.Count);
                }
                else
                {
                    _deadlockRawData.Add(new ChartSample(sample.Timestamp, sample.Count));
                }

                if (_deadlockRawData.Count > MaxRetention)
                    _deadlockRawData.RemoveAt(0);
            }

            return Task.FromResult(true);
        }
        private async Task UpdateSeriesData()
        {
            if (IsDisposed) return;

            try
            {
                //// Moving Average Calculation (Demo Mode)
                //var tuples = new List<(double, double, double, double)>();
                //for (var i = 0; i < _waitRawData.Count; i++)
                //{
                //    var current = _waitRawData[i].Value;
                //    var previous = i > 0 ? _waitRawData[i - 1].Value : current;

                //    var open = Math.Round(previous, 0);
                //    var close = Math.Round(current, 0);

                //    var movement = Math.Abs(close - open);
                //    var low = Math.Round(Math.Max(0, Math.Min(open, close) - movement * 0.35), 0);
                //    var high = Math.Round(Math.Max(open, close) + movement * 0.35, 0);

                //    tuples.Add((open, close, low, high));
                //}
                //var waitData = CalculateMA(10, tuples);

                if (Options.Series != null && Options.Series.Count >= 5)
                {
                    ((LineSeries)Options.Series[0]).Data = _ioData.ToArray();
                    ((LineSeries)Options.Series[1]).Data = _memoryData.ToArray();
                    ((LineSeries)Options.Series[2]).Data = _cpuData.ToArray();
                    ((LineSeries)Options.Series[3]).Data = _waitData.ToArray();
                    ((ScatterSeries)Options.Series[4]).Data = _deadlockData.ToArray();
                }
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        private void RebuildDisplayData()
        {
            //PopulateDisplayData(_ioRawData, _ioData, 0);
            //PopulateDisplayData(_memoryRawData, _memoryData, 1);
            //PopulateDisplayData(_cpuRawData, _cpuData, 1);
            //PopulateDisplayData(_waitRawData, _waitData, 0);
            //PopulateDisplayData(_deadlockRawData, _deadlockData, 0);
            PopulateDisplayData(_ioRawData, _ioData, 0);
            PopulateDisplayData(_memoryRawData, _memoryData, 1);
            PopulateDisplayData(_cpuRawData, _cpuData, 1);
            PopulateDisplayData(_waitRawData, _waitData, 0, 10);
            PopulateDisplayData(_deadlockRawData, _deadlockData, 0);
        }
        private void PopulateDisplayData(List<ChartSample> raw, List<object> display, int decimals, int movingAverage = 0)
        {
            display.Clear();

            var source = raw;

            if (movingAverage > 1)
            {
                source = new List<ChartSample>(raw.Count);

                for (var i = 0; i < raw.Count; i++)
                {
                    var start = Math.Max(0, i - movingAverage + 1);
                    var count = i - start + 1;
                    var average = raw.Skip(start).Take(count).Average(v => v.Value);

                    source.Add(new ChartSample(raw[i].Timestamp, average));
                }
            }

            var samples = ChartDataAggregator.Aggregate(source, _interval, _aggregation);

            foreach (var sample in samples)
            {
                var localTime = sample.Timestamp.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(sample.Timestamp, DateTimeKind.Utc).ToLocalTime()
                    : sample.Timestamp.ToLocalTime();

                var timeStr = localTime.ToString("yyyy-MM-ddTHH:mm:sszzz");
                display.Add(new object[] { timeStr, Math.Round(sample.Value, decimals) });
            }
        }
        //private void PopulateDisplayData(List<ChartSample> raw, List<object> display, int decimals)
        //{
        //    display.Clear();

        //    var samples = ChartDataAggregator.Aggregate(raw, _interval, _aggregation);

        //    foreach (var sample in samples)
        //    {
        //        var localTime = sample.Timestamp.Kind == DateTimeKind.Unspecified
        //            ? DateTime.SpecifyKind(sample.Timestamp, DateTimeKind.Utc).ToLocalTime()
        //            : sample.Timestamp.ToLocalTime();

        //        var timeStr = localTime.ToString("yyyy-MM-ddTHH:mm:sszzz");
        //        display.Add(new object[] { timeStr, Math.Round(sample.Value, decimals) });
        //    }
        //}

        private void ResetData()
        {
            try
            {
                _ioRawData.Clear();
                _memoryRawData.Clear();
                _cpuRawData.Clear();
                _waitRawData.Clear();
                _deadlockRawData.Clear();
                _ioData.Clear();
                _memoryData.Clear();
                _waitData.Clear();
                _deadlockData.Clear();

                RebuildDisplayData();
            }
            catch (Exception ex)
            {
            }
        }

        #endregion

        #region Aggregation
        private string IntervalClass(ChartIntervalType interval)
            => _interval == interval ? "active" : string.Empty;
        private string AggregationClass(ChartAggregationType aggregation)
            => _aggregation == aggregation ? "active" : string.Empty;
        private static string IntervalLabel(ChartIntervalType interval)
            => interval switch
            {
                ChartIntervalType.Raw => "Raw",
                ChartIntervalType.Minute => "1m",
                ChartIntervalType.Minute5 => "5m",
                ChartIntervalType.Minute10 => "10m",
                ChartIntervalType.Minute15 => "15m",
                ChartIntervalType.Minute30 => "30m",
                _ => interval.ToString()
            };
        private async Task SetIntervalAsync(ChartIntervalType interval)
        {
            if (_interval == interval) return;

            _interval = interval;
            RebuildDisplayData();
            await UpdateSeriesData();
            await SafeUpdateChartAsync();
        }
        private async Task SetAggregationAsync(ChartAggregationType aggregation)
        {
            if (_aggregation == aggregation) return;

            _aggregation = aggregation;
            RebuildDisplayData();
            await UpdateSeriesData();
            await SafeUpdateChartAsync();
        }
        #endregion
    }
}