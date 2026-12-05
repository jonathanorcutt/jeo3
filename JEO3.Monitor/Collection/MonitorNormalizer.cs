using JEO3.Monitor.Models;

namespace JEO3.Monitor
{
    internal static class MonitorNormalizer
    {
        public static void WaitStats(IEnumerable<WaitStatRow> rows)
        {
            foreach (var item in rows)
            {
                item.WaitTimeMs = Round(item.WaitTimeMs);
                item.MaxWaitTimeMs = Round(item.MaxWaitTimeMs);
                item.SignalWaitTimeMs = Round(item.SignalWaitTimeMs);
            }
        }

        public static void PerformanceMetrics(IEnumerable<PerformanceMetricRow> rows)
        {
            foreach (var item in rows)
            {
                item.IoStallWriteMs = Round(item.IoStallWriteMs);
                item.IoStallReadMs = Round(item.IoStallReadMs);
                item.TotalServerMemoryMb = Round(item.TotalServerMemoryMb);
                item.SqlMemoryUsageMb = Round(item.SqlMemoryUsageMb);
                item.TargetServerMemoryMb = Round(item.TargetServerMemoryMb);
                item.BatchRequestsPerSec = Round(item.BatchRequestsPerSec);
                item.CpuPercent = Round(item.CpuPercent);
                item.PageLifeExpectancy = Round(item.PageLifeExpectancy);
                item.MemoryUsagePercent = Round(item.MemoryUsagePercent);
            }
        }

        private static long Round(double value) => (long)Math.Round(value, 0);
    }
}
