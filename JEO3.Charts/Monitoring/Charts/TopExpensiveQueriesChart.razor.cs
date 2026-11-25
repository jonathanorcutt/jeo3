using JEO3.Contracts;
using JEO3.Logging;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class TopExpensiveQueriesChart : MonitorChartBase
    {
        #region Properties
        [Parameter] public int TopN { get; set; } = 10;
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.TopExpensiveQueriesChart_Options;
        #endregion

        #region Initialization
        protected override async Task RenderInitialAsync(IMonitorSnapshot initial)
        {
            if (IsDisposed || initial == null || initial.TopExpensiveQueries == null) return;

            if (initial.TopExpensiveQueries != null)
            {
                UpdateChartData(initial.TopExpensiveQueries);
                await SafeUpdateChartAsync();
            }
        }
        #endregion

        #region Updates
        protected override async Task AppendDeltasAsync(IMonitorDeltaResponse delta)
        {
            if (IsDisposed) return;

            if (delta.TopExpensiveQueries != null && delta.TopExpensiveQueries.Count > 0)
            {
                UpdateChartData(delta.TopExpensiveQueries);
                await SafeUpdateChartAsync();
            }
        }

        private void UpdateChartData(IEnumerable<ITopExpensiveQueryRow> topExpensiveQueries)
        {
            try
            {
                if (IsDisposed) return;

                var topActive = topExpensiveQueries
                    .OrderByDescending(r => r.AvgElapsedMs)
                    .Take(TopN)
                    .ToList();

                Options.XAxis!.Data = topActive.Select((r, i) => (object)$"Top Query {(i + 1)}").ToList();

                if (Options.Series?.FirstOrDefault() is BarSeries bar)
                {
                    bar.Data = topActive.Select(r => (object)Math.Round(r.AvgElapsedMs, 0)).ToList();
                }
            }
            catch (Exception ex)
            {
                ExceptionUtility.LogException(ex);
            }
        }
        #endregion
    }
}
