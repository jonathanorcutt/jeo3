using System;
using System.Collections.Generic;
using System.Text;

namespace JEO3.Monitor
{
    using System.Text.Json.Serialization;

    namespace JEO3.Monitor
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public enum MonitorAggregationInterval
        {
            Raw = 0,
            Minute = 1,
            Minutes5 = 5,
            Minutes10 = 10,
            Minutes15 = 15,
            Minutes30 = 30,
            Seconds30
        }

        public static class MonitorAggregator
        {
            public static TimeSpan? ToTimeSpan(this MonitorAggregationInterval interval) => interval switch
            {
                MonitorAggregationInterval.Raw => null,
                MonitorAggregationInterval.Seconds30 => TimeSpan.FromSeconds(30),
                MonitorAggregationInterval.Minute => TimeSpan.FromMinutes(1),
                MonitorAggregationInterval.Minutes5 => TimeSpan.FromMinutes(5),
                MonitorAggregationInterval.Minutes10 => TimeSpan.FromMinutes(10),
                MonitorAggregationInterval.Minutes15 => TimeSpan.FromMinutes(15),
                MonitorAggregationInterval.Minutes30 => TimeSpan.FromMinutes(30),
                _ => throw new ArgumentOutOfRangeException(nameof(interval), interval, null)
            };

            public static DateTime FloorToBucket(DateTime timestamp, TimeSpan bucketSize)
            {
                long ticks = timestamp.Ticks - (timestamp.Ticks % bucketSize.Ticks);
                return new DateTime(ticks, timestamp.Kind);
            }

            public static IReadOnlyList<PerformanceMetricRow> Aggregate(IEnumerable<PerformanceMetricRow> rows, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(rows);
                var list = rows.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(r => FloorToBucket(r.Timestamp, bucket))
                    .OrderBy(g => g.Key)
                    .Select(g => new PerformanceMetricRow
                    {
                        Timestamp = g.Key,
                        CpuPercent = g.Average(x => x.CpuPercent),
                        MemoryUsagePercent = g.Average(x => x.MemoryUsagePercent),
                        TotalServerMemoryMb = g.Average(x => x.TotalServerMemoryMb),
                        TargetServerMemoryMb = g.Average(x => x.TargetServerMemoryMb),
                        SqlMemoryUsageMb = g.Average(x => x.SqlMemoryUsageMb),
                        PageLifeExpectancy = g.Average(x => x.PageLifeExpectancy),
                        IoStallReadMs = g.Max(x => x.IoStallReadMs),
                        IoStallWriteMs = g.Max(x => x.IoStallWriteMs),
                        BatchRequestsPerSec = g.Average(x => x.BatchRequestsPerSec),
                        UserConnections = g.Average(x => x.UserConnections)
                    })
                    .ToList();
            }

            public static IReadOnlyList<ActiveRequestRow> Aggregate(IEnumerable<ActiveRequestRow> rows, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(rows);
                var list = rows.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(r => (Bucket: FloorToBucket(r.Timestamp, bucket), r.SessionId, r.DatabaseName, r.WaitType))
                    .OrderBy(g => g.Key.Bucket)
                    .ThenBy(g => g.Key.SessionId)
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(x => x.Timestamp).First();
                        return new ActiveRequestRow
                        {
                            Timestamp = g.Key.Bucket,
                            SessionId = g.Key.SessionId,
                            BlockingSessionId = latest.BlockingSessionId,
                            WaitType = g.Key.WaitType,
                            WaitTimeSec = g.Max(x => x.WaitTimeSec),
                            Status = latest.Status,
                            Command = latest.Command,
                            DatabaseName = g.Key.DatabaseName,
                            LoginName = latest.LoginName,
                            HostName = latest.HostName,
                            ProgramName = latest.ProgramName,
                            CpuTimeMs = g.Max(x => x.CpuTimeMs),
                            LogicalReads = g.Max(x => x.LogicalReads),
                            PhysicalReads = g.Max(x => x.PhysicalReads),
                            Writes = g.Max(x => x.Writes),
                            OpenTxnCount = g.Max(x => x.OpenTxnCount),
                            PercentComplete = g.Max(x => x.PercentComplete),
                            StatementText = latest.StatementText
                        };
                    })
                    .ToList();
            }

            public static IReadOnlyList<TopExpensiveQueryRow> Aggregate(IEnumerable<TopExpensiveQueryRow> rows, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(rows);
                var list = rows.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(r => (Bucket: FloorToBucket(r.Timestamp, bucket), r.SqlHandleHex, r.PlanHandleHex, r.StatementStartOffset, r.StatementEndOffset))
                    .OrderBy(g => g.Key.Bucket)
                    .ThenByDescending(g => g.Sum(x => x.QueryImpact))
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(x => x.Timestamp).First();
                        long execCount = g.Sum(x => x.ExecutionCount);
                        double totalElapsed = g.Sum(x => x.TotalElapsedMs);
                        double totalCpu = g.Sum(x => x.TotalCpuMs);
                        long totalLogicalReads = g.Sum(x => x.TotalLogicalReads);
                        long totalLogicalWrites = g.Sum(x => x.TotalLogicalWrites);
                        long totalIo = g.Sum(x => x.TotalIo);

                        return new TopExpensiveQueryRow
                        {
                            Timestamp = g.Key.Bucket,
                            SqlHandleHex = g.Key.SqlHandleHex,
                            PlanHandleHex = g.Key.PlanHandleHex,
                            StatementStartOffset = g.Key.StatementStartOffset,
                            StatementEndOffset = g.Key.StatementEndOffset,
                            DatabaseName = latest.DatabaseName,
                            QueryText = latest.QueryText,
                            ExecutionCount = execCount,
                            TotalElapsedMs = totalElapsed,
                            AvgElapsedMs = execCount > 0 ? totalElapsed / execCount : 0,
                            MaxElapsedMs = g.Max(x => x.MaxElapsedMs),
                            TotalCpuMs = totalCpu,
                            AvgCpuMs = execCount > 0 ? totalCpu / execCount : 0,
                            MaxCpuMs = g.Max(x => x.MaxCpuMs),
                            TotalLogicalReads = totalLogicalReads,
                            AvgLogicalReads = execCount > 0 ? (double)totalLogicalReads / execCount : 0,
                            MaxLogicalReads = g.Max(x => x.MaxLogicalReads),
                            TotalLogicalWrites = totalLogicalWrites,
                            AvgLogicalWrites = execCount > 0 ? (double)totalLogicalWrites / execCount : 0,
                            MaxLogicalWrites = g.Max(x => x.MaxLogicalWrites),
                            TotalIo = totalIo,
                            AvgIo = execCount > 0 ? (double)totalIo / execCount : 0,
                            MaxIo = g.Max(x => x.MaxIo),
                            QueryImpact = g.Sum(x => x.QueryImpact),
                            LastExecutionTime = g.Max(x => x.LastExecutionTime)
                        };
                    })
                    .ToList();
            }

            public static IReadOnlyList<WaitStatRow> Aggregate(IEnumerable<WaitStatRow> rows, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(rows);
                var list = rows.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(r => (Bucket: FloorToBucket(r.Timestamp, bucket), r.WaitType))
                    .OrderBy(g => g.Key.Bucket)
                    .ThenBy(g => g.Key.WaitType)
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(x => x.Timestamp).First();
                        return new WaitStatRow
                        {
                            Timestamp = g.Key.Bucket,
                            WaitType = g.Key.WaitType,
                            WaitingTasksCount = latest.WaitingTasksCount,
                            WaitTimeMs = latest.WaitTimeMs,
                            MaxWaitTimeMs = g.Max(x => x.MaxWaitTimeMs),
                            SignalWaitTimeMs = latest.SignalWaitTimeMs
                        };
                    })
                    .ToList();
            }

            public static IReadOnlyList<WaitTypeRate> Aggregate(IEnumerable<WaitTypeRate> rows, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(rows);
                var list = rows.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(r => (Bucket: FloorToBucket(r.Timestamp, bucket), r.WaitType))
                    .OrderBy(g => g.Key.Bucket)
                    .ThenByDescending(g => g.Average(x => x.WaitMsPerSec))
                    .Select(g => new WaitTypeRate
                    {
                        Timestamp = g.Key.Bucket,
                        WaitType = g.Key.WaitType,
                        WaitMsPerSec = g.Average(x => x.WaitMsPerSec),
                        WaitingTasksPerSec = g.Average(x => x.WaitingTasksPerSec),
                        SignalWaitMsPerSec = g.Average(x => x.SignalWaitMsPerSec)
                    })
                    .ToList();
            }

            public static IReadOnlyList<WaitRateSample> Aggregate(IEnumerable<WaitRateSample> samples, MonitorAggregationInterval interval)
            {
                ArgumentNullException.ThrowIfNull(samples);
                var list = samples.ToList();
                if (interval == MonitorAggregationInterval.Raw || list.Count == 0)
                    return list;

                TimeSpan bucket = interval.ToTimeSpan()!.Value;

                return list
                    .GroupBy(s => FloorToBucket(s.Timestamp, bucket))
                    .OrderBy(g => g.Key)
                    .Select(g =>
                    {
                        var topWaits = g
                            .SelectMany(s => s.TopWaits)
                            .GroupBy(w => w.WaitType)
                            .Select(wg => new WaitTypeRate
                            {
                                Timestamp = g.Key,
                                WaitType = wg.Key,
                                WaitMsPerSec = wg.Average(x => x.WaitMsPerSec),
                                WaitingTasksPerSec = wg.Average(x => x.WaitingTasksPerSec),
                                SignalWaitMsPerSec = wg.Average(x => x.SignalWaitMsPerSec)
                            })
                            .OrderByDescending(w => w.WaitMsPerSec)
                            .ToList();

                        return new WaitRateSample
                        {
                            Timestamp = g.Key,
                            TotalWaitMsPerSec = g.Average(s => s.TotalWaitMsPerSec),
                            TotalWaitingTasksPerSec = g.Average(s => s.TotalWaitingTasksPerSec),
                            ElapsedSeconds = g.Sum(s => s.ElapsedSeconds),
                            TopWaits = topWaits
                        };
                    })
                    .ToList();
            }
        }
    }
}
