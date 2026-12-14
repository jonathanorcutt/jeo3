namespace JEO3.Charts.Monitoring
{
    public readonly record struct ChartSample(DateTime Timestamp, double Value);

    public static class ChartDataAggregator
    {
        public static List<ChartSample> Aggregate(IEnumerable<ChartSample> samples, ChartIntervalType interval, ChartAggregationType aggregation)
        {
            if (interval == ChartIntervalType.Raw)
                return samples.OrderBy(x => x.Timestamp).ToList();

            var duration = interval switch
            {
                ChartIntervalType.Minute => TimeSpan.FromMinutes(1),
                ChartIntervalType.Minute5 => TimeSpan.FromMinutes(5),
                ChartIntervalType.Minute10 => TimeSpan.FromMinutes(10),
                ChartIntervalType.Minute15 => TimeSpan.FromMinutes(15),
                ChartIntervalType.Minute30 => TimeSpan.FromMinutes(30),
                _ => throw new ArgumentOutOfRangeException(nameof(interval))
            };

            return samples
                .GroupBy(x => new DateTime(
                    x.Timestamp.Ticks / duration.Ticks * duration.Ticks,
                    x.Timestamp.Kind))
                .OrderBy(g => g.Key)
                .Select(g => new ChartSample(
                    g.Key,
                    Calculate(g.Select(x => x.Value), aggregation)))
                .ToList();
        }

        private static double Calculate(IEnumerable<double> values, ChartAggregationType aggregation)
        {
            var ordered = values.OrderBy(x => x).ToArray();

            return aggregation switch
            {
                ChartAggregationType.Average => ordered.Average(),
                ChartAggregationType.Median => ordered.Length % 2 == 0
                    ? (ordered[ordered.Length / 2 - 1] + ordered[ordered.Length / 2]) / 2
                    : ordered[ordered.Length / 2],
                _ => throw new ArgumentOutOfRangeException(nameof(aggregation))
            };
        }
    }
}
