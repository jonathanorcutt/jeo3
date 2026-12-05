using JEO3.Contracts;
using JEO3.Monitor.Models;

namespace JEO3.Monitor
{
    /// <summary>
    /// Turns cumulative wait-stat counters into per-second rates. Owns the previous-sample baseline.
    /// The rate math used to be duplicated between the live path and the initial-history path.
    /// </summary>
    internal sealed class WaitRateCalculator
    {
        private Dictionary<string, IWaitStatRow> _previous = new();

        public DateTime PrevSampleUtc { get; private set; }

        public void Reset() => _previous.Clear();

        /// <summary>Live path: rate for the newest timestamp in the batch. Null when the batch is empty.</summary>
        public WaitRateSample? ComputeLatest(IReadOnlyList<WaitStatRow> raw)
        {
            var latest = raw.GroupBy(v => v.Timestamp).OrderByDescending(g => g.Key).FirstOrDefault();
            if (latest == null) { return null; }

            var timestamp = latest.Key;
            var isFirst = PrevSampleUtc == default;
            var elapsed = isFirst ? 0d : (timestamp - PrevSampleUtc).TotalSeconds;
            IEnumerable<WaitStatRow> rows = !isFirst && elapsed > 0.001 ? latest : Enumerable.Empty<WaitStatRow>();
            var sample = BuildSample(timestamp, rows, elapsed, newWaitsStartAtZero: true);

            if (isFirst || elapsed > 0.001)
            {
                _previous = latest.ToDictionary(r => r.WaitType, r => (IWaitStatRow)r);
                PrevSampleUtc = timestamp;
            }
            return sample;
        }

        /// <summary>Initial-load path: replays every interval in order and returns the samples that had activity.</summary>
        public List<WaitRateSample> BuildHistory(IEnumerable<WaitStatRow> raw)
        {
            var samples = new List<WaitRateSample>();
            DateTime? previousTimestamp = null;

            foreach (var interval in raw.GroupBy(w => w.Timestamp).OrderBy(g => g.Key))
            {
                if (previousTimestamp.HasValue)
                {
                    var elapsed = Math.Max((interval.Key - previousTimestamp.Value).TotalSeconds, 0.001);
                    var sample = BuildSample(interval.Key, interval, elapsed, newWaitsStartAtZero: false);
                    if (sample.TopWaits.Count > 0) { samples.Add(sample); }
                }

                foreach (var row in interval) { _previous[row.WaitType] = row; }
                previousTimestamp = interval.Key;
            }

            PrevSampleUtc = previousTimestamp ?? DateTime.UtcNow;
            return samples;
        }

        // newWaitsStartAtZero preserves an existing difference: the live path counts a wait type missing from the
        // previous sample against zero, the initial-history path skips it. Unify once you decide which is right.
        private WaitRateSample BuildSample(DateTime timestamp, IEnumerable<WaitStatRow> rows, double elapsed, bool newWaitsStartAtZero)
        {
            var rates = new List<WaitTypeRate>();
            double totalWaitPerSec = 0, totalTasksPerSec = 0;

            foreach (var c in rows)
            {
                _previous.TryGetValue(c.WaitType, out var prev);
                if (prev == null && !newWaitsStartAtZero) { continue; }

                var waitPerSec = Math.Max(c.WaitTimeMs - (prev?.WaitTimeMs ?? 0), 0) / elapsed;
                var tasksPerSec = Math.Max(c.WaitingTasksCount - (prev?.WaitingTasksCount ?? 0), 0) / elapsed;
                var signalPerSec = Math.Max(c.SignalWaitTimeMs - (prev?.SignalWaitTimeMs ?? 0), 0) / elapsed;

                if (waitPerSec > 0 || tasksPerSec > 0) { rates.Add(new WaitTypeRate { WaitType = c.WaitType, WaitMsPerSec = Math.Round(waitPerSec, 1), WaitingTasksPerSec = Math.Round(tasksPerSec, 1), SignalWaitMsPerSec = Math.Round(signalPerSec, 1) }); }

                totalWaitPerSec += waitPerSec;
                totalTasksPerSec += tasksPerSec;
            }

            return new WaitRateSample
            {
                Timestamp = timestamp,
                TotalWaitMsPerSec = Math.Round(totalWaitPerSec, 1),
                TotalWaitingTasksPerSec = Math.Round(totalTasksPerSec, 1),
                ElapsedSeconds = Math.Round(elapsed, 2),
                TopWaits = rates.OrderByDescending(r => r.WaitMsPerSec).Take(10).ToList()
            };
        }
    }
}
