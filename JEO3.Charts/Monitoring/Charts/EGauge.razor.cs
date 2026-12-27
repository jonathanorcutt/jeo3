using JEO3.Contracts;
using JEO3.Core;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class EGauge : MonitorChartBase
    {
        #region Properties
        [Parameter] public EventCallback OnClose { get; set; }
        [Parameter] public override string Width { get; set; } = "270px";
        [Parameter] public override string Height { get; set; } = "270px";
        [Parameter] public string Title { get; set; } = "SQL WAIT TIME";
        private static double currentWaitPressure = 0;
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.EGauge_Options;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.History == null) return;

            await UpdateChartData();
            await base.SafeUpdateChartAsync();
        }
        #endregion

        #region Events
        private async Task Close()
        {
            if (OnClose.HasDelegate)
            {
                await OnClose.InvokeAsync();
            }
        }

        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta != null && delta.History != null && delta.History.Count > 0)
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

                var latest = WaitHistory.OrderByDescending(v => v.Timestamp).FirstOrDefault();
                currentWaitPressure = Math.Round(latest?.TotalWaitMsPerSec ?? 0);

                if (Options.Series?.FirstOrDefault() is GaugeSeries gaugeSeries)
                {
                    gaugeSeries.Data = new List<object> { new { value = currentWaitPressure, name = Title } };

                    if (gaugeSeries.Progress?.ItemStyle != null)
                    {
                        gaugeSeries.Progress.ItemStyle.Color = currentWaitPressure > 200000 ? new Color(ColorHex.Red)
                            : currentWaitPressure > 100000 ? new Color(ColorHex.Yellow) : new Color(ColorHex.MatrixGlow);
                    }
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