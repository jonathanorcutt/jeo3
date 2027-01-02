
using JEO3.Contracts;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class WaitRateChart : TimeSeriesChartBase
    {
        [Parameter] public override string Width { get; set; } = "100%";
        [Parameter] public override string Height { get; set; } = "100%";
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.WaitRateChart_Options;

        protected override async Task OnParametersSetAsync()
        {
        }

        protected override void ApplySeries()
        {
            if (Options.Series == null || Options.Series.Count < 5) return;

            var perf = PerformanceHistory.Where(p => p.Performance != null).ToList();
            var firstWait = WaitHistory.Count > 0 ? WaitHistory.Min(w => w.Timestamp) : DateTime.MinValue;
            var deadlocks = RecentDeadlocks.Where(d => d.Timestamp >= firstWait)
                .GroupBy(d => new DateTime(d.Timestamp.Ticks / TimeSpan.TicksPerMinute * TimeSpan.TicksPerMinute, d.Timestamp.Kind))
                .Select(g => (Minute: g.Key, Count: g.Count()));

            ((LineSeries)Options.Series[0]).Data = Project(perf, p => p.Timestamp, p => p.Performance!.IoStallReadMs * .3, 0);
            ((LineSeries)Options.Series[1]).Data = Project(perf, p => p.Timestamp, p => p.Performance!.TargetServerMemoryMb, 1);
            ((LineSeries)Options.Series[2]).Data = Project(perf, p => p.Timestamp, p => p.Performance!.CpuPercent, 1);
            ((LineSeries)Options.Series[3]).Data = Project(WaitHistory, w => w.Timestamp, w => w.TotalWaitMsPerSec, 0, movingAverage: 10);
            ((ScatterSeries)Options.Series[4]).Data = Project(deadlocks, d => d.Minute, d => d.Count, 0);
        }
    }
}