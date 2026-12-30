using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class DeadlockChart : MonitorChartBase
    {
        #region Properties
        [Parameter] public int RollingMinutes { get; set; } = 30;
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.DeadlockChart_Options;
        private int _rowCount = 0;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.RecentDeadlocks == null) return;

            await UpdateChartData();
            await base.SafeUpdateChartAsync();
        }
        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta.RecentDeadlocks != null && delta.RecentDeadlocks.Count > 0)
            {
                await UpdateChartData();
                await base.SafeUpdateChartAsync();
            }
        }
        private async Task UpdateChartData()
        {
            try
            {
                if (IsDisposed) return;

                var deadlocksByMinute = RecentDeadlocks
                    .GroupBy(d => new DateTime(d.Timestamp.Year, d.Timestamp.Month, d.Timestamp.Day,
                                                d.Timestamp.Hour, d.Timestamp.Minute, 0))
                    .OrderBy(g => g.Key)
                    .TakeLast(RollingMinutes)
                    .ToList();

                _rowCount = deadlocksByMinute.Count;

                Options.XAxis!.Data = deadlocksByMinute.Select(g => (object)g.Key.ToString("HH:mm")).ToList();

                if (Options.Series?.FirstOrDefault() is BarSeries bar)
                {
                    bar.Data = deadlocksByMinute.Select(g => (object)g.Count()).ToList();
                }
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        #endregion
    }
}
