namespace JEO3.Contracts
{
    public interface IWmiPhysicalDiskRow
    {
        string Name { get; }

        ulong DiskBytesPerSec { get; }
        ulong DiskReadBytesPerSec { get; }
        ulong DiskWriteBytesPerSec { get; }

        uint DiskReadsPerSec { get; }
        uint DiskWritesPerSec { get; }
        uint DiskTransfersPerSec { get; }
        uint SplitIOPerSec { get; }

        ulong AvgDiskQueueLength { get; }
        ulong AvgDiskReadQueueLength { get; }
        ulong AvgDiskWriteQueueLength { get; }
        uint CurrentDiskQueueLength { get; }

        uint AvgDiskSecPerRead { get; }
        uint AvgDiskSecPerWrite { get; }
        uint AvgDiskSecPerTransfer { get; }

        ulong PercentDiskTime { get; }
        ulong PercentDiskReadTime { get; }
        ulong PercentDiskWriteTime { get; }
        ulong PercentIdleTime { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }

}
