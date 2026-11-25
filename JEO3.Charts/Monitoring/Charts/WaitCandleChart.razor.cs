using JEO3.Contracts;
using JEO3.Logging;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public partial class WaitCandleChart : MonitorChartBase
    {
        #region Properties
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.WaitCandleChart_Options;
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

                var history = WaitHistory.OrderBy(h => h.Timestamp).ToList();

                Options.XAxis!.Data = history
                    .Select(h => (object)h.Timestamp.ToLocalTime().ToString("HH:mm:ss"))
                    .ToList();
                var candles = new List<object>();
                var candlesTuples = new List<(double, double, double, double)>();

                for (var i = 0; i < history.Count; i++)
                {
                    var current = history[i].TotalWaitMsPerSec;
                    var previous = i > 0 ? history[i - 1].TotalWaitMsPerSec : current;

                    var open = previous;
                    var close = current;

                    var movement = Math.Abs(close - open);
                    var low = Math.Max(0, Math.Min(open, close) - movement * 0.35);
                    var high = Math.Max(open, close) + movement * 0.35;

                    candles.Add(new object[] { open, close, low, high });
                    candlesTuples.Add((open, close, low, high));
                }

                ((CandlestickSeries)Options.Series![0]).Data = candles;
                ((LineSeries)Options.Series![1]).Data = CalculateMA(5, candlesTuples);
                ((LineSeries)Options.Series![2]).Data = CalculateMA(10, candlesTuples);
                ((LineSeries)Options.Series![3]).Data = CalculateMA(20, candlesTuples);
                ((LineSeries)Options.Series![4]).Data = CalculateMA(30, candlesTuples);
            }
            catch (Exception ex)
            {
                ExceptionUtility.LogException(ex);
            }
        }

        private List<object> CalculateMA(int num, List<(double, double, double, double)> values)
        {
            var ret = new List<object>();
            for (var i = 0; i < values.Count; i++)
            {
                if (i < num)
                {
                    ret.Add("-");
                    continue;
                }
                double sum = 0;
                for (var j = 0; j < num; j++)
                {
                    sum += values[i - j].Item2;
                }
                ret.Add(sum / num);
            }
            return ret;
        }
        #endregion
    }
}
