using JEO3.Contracts;
using JEO3.Logging;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class CorrelationChart : MonitorChartBase
    {
        #region Properties
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.CorrelationChart_Options;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.History == null) return;

            await UpdateChartData();
            await SafeUpdateChartAsync();
        }

        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta.History != null && delta.History.Count > 0)
            {
                await UpdateChartData();
                await SafeUpdateChartAsync();
            }
        }

        private async Task UpdateChartData()
        {
            try
            {
                if (IsDisposed) return;

                if (Options.Series?.FirstOrDefault() is ScatterSeries scatter)
                {
                    scatter.Data = WaitHistory
                        .Select(h => (object)new object[] { h.TotalWaitingTasksPerSec, h.TotalWaitMsPerSec })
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
