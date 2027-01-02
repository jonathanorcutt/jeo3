using PanoramicData.ECharts;
using JEO3.Contracts;

namespace JEO3.Charts.Monitoring
{
    public partial class WaitCandleChart : TimeSeriesChartBase
    {
        protected override ChartOptions Options { get; set; } = ChartOptionsLibrary.WaitCandleChart_Options;

        protected override void ApplySeries()
        {
            if (Options.Series == null || Options.Series.Count < 5) return;

            var samples = WaitHistory.Where(h => h.Timestamp > ClearedAt).OrderBy(h => h.Timestamp).Select(h => new ChartSample(h.Timestamp, h.TotalWaitMsPerSec)).ToList();
            var candles = Interval == ChartIntervalType.Raw ? RawCandles(samples) : ChartDataAggregator.Candles(samples, Interval);
            var closes = candles.Select(c => Math.Round(c.Close, 0)).ToList();

            Options.XAxis!.Data = candles.Select(c => (object)ToTimeLabel(c.Timestamp)).ToList();
            ((CandlestickSeries)Options.Series[0]).Data = candles.Select(c => (object)new object[] { Math.Round(c.Open, 0), Math.Round(c.Close, 0), Math.Round(c.Low, 0), Math.Round(c.High, 0) }).ToList();
            ((LineSeries)Options.Series[1]).Data = CalculateMA(5, closes);
            ((LineSeries)Options.Series[2]).Data = CalculateMA(10, closes);
            ((LineSeries)Options.Series[3]).Data = CalculateMA(20, closes);
            ((LineSeries)Options.Series[4]).Data = CalculateMA(30, closes);
        }

        // One sample per candle: open is the previous sample and the wicks are synthetic, as before.
        private static List<Candle> RawCandles(List<ChartSample> samples) => samples.Select((s, i) =>
        {
            var close = Math.Round(s.Value, 0);
            var open = i > 0 ? Math.Round(samples[i - 1].Value, 0) : close;
            var wick = Math.Abs(close - open) * 0.35;
            return new Candle(s.Timestamp, open, close, Math.Max(0, Math.Min(open, close) - wick), Math.Max(open, close) + wick);
        }).ToList();

        private static string ToTimeLabel(DateTime timestamp)
        {
            if (timestamp.Kind == DateTimeKind.Unspecified) timestamp = DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
            return timestamp.ToLocalTime().ToString("hh:mm:ss tt");
        }

        private static List<object> CalculateMA(int window, List<double> values) => values.Select((_, i) => i < window ? (object)"-" : Math.Round(values.Skip(i - window + 1).Take(window).Average(), 0)).ToList();
    }
}
