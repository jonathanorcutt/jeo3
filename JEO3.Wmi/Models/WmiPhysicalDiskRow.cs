using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiPhysicalDiskRow : IWmiPhysicalDiskRow
    {
        public string Name { get; init; } = string.Empty;

        public ulong DiskBytesPerSec { get; init; }
        public ulong DiskReadBytesPerSec { get; init; }
        public ulong DiskWriteBytesPerSec { get; init; }

        public uint DiskReadsPerSec { get; init; }
        public uint DiskWritesPerSec { get; init; }
        public uint DiskTransfersPerSec { get; init; }
        public uint SplitIOPerSec { get; init; }

        public ulong AvgDiskQueueLength { get; init; }
        public ulong AvgDiskReadQueueLength { get; init; }
        public ulong AvgDiskWriteQueueLength { get; init; }
        public uint CurrentDiskQueueLength { get; init; }

        public uint AvgDiskSecPerRead { get; init; }
        public uint AvgDiskSecPerWrite { get; init; }
        public uint AvgDiskSecPerTransfer { get; init; }

        public ulong PercentDiskTime { get; init; }
        public ulong PercentDiskReadTime { get; init; }
        public ulong PercentDiskWriteTime { get; init; }
        public ulong PercentIdleTime { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}
