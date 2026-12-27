using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class WaitDistributionChart : MonitorChartBase
    {
        #region Properties
        [Parameter] public int TopN { get; set; } = 10;
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.WaitDistributionChart_Options;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.History == null) return;

            await UpdatePieChart();
            await SafeUpdateChartAsync();
        }
        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta.History != null && delta.History.Count > 0)
            {
                await UpdatePieChart();
                await SafeUpdateChartAsync();
            }
        }
        private async Task UpdatePieChart()
        {
            try
            {
                if (IsDisposed) return;

                var latest = WaitHistory.OrderByDescending(h => h.Timestamp).FirstOrDefault();
                if (latest?.TopWaits == null) return;

                if (Options.Series?.FirstOrDefault() is PieSeries pie)
                {
                    pie.Data = latest.TopWaits
                        .Take(TopN)
                        .Select(w => new { name = w.WaitType, value = w.WaitMsPerSec })
                        .Cast<object>()
                        .ToList();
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
