using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class ActiveRequestsChart : MonitorChartBase
    {
        #region Properties
        [Parameter] public int TopN { get; set; } = 10;
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.ActiveRequestsChart_Options;
        private int _rowCount = 0;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.ActiveRequests == null) return;

            if (initial.ActiveRequests != null)
            {
                await UpdateChartData(initial.ActiveRequests);
                await SafeUpdateChartAsync();
            }
        }
        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta.ActiveRequests != null && delta.ActiveRequests.Count > 0)
            {
                await UpdateChartData(delta.ActiveRequests);
                await SafeUpdateChartAsync();
            }
        }
        private async Task UpdateChartData(IEnumerable<IActiveRequestRow> activeRequests)
        {
            try
            {
                if (IsDisposed) return;

                var topActive = activeRequests
                    .OrderByDescending(r => r.WaitTimeSec)
                    .Take(TopN)
                    .ToList();
                _rowCount = topActive.Count;

                Options.XAxis!.Data = topActive.Select(r => (object)$"SPID {r.SessionId}").ToList();

                if (Options.Series?.FirstOrDefault() is BarSeries bar)
                {
                    bar.Data = topActive.Select(r => (object)Math.Round(r.WaitTimeSec, 1)).ToList();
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
