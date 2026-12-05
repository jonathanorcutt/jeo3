namespace JEO3.Contracts
{
    public interface IWmiPhysicalDiskRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt32 AvgDiskBytesPerRead { get; }
        UInt32 AvgDiskBytesPerRead_Base { get; }
        UInt32 AvgDiskBytesPerTransfer { get; }
        UInt32 AvgDiskBytesPerTransfer_Base { get; }
        UInt32 AvgDiskBytesPerWrite { get; }
        UInt32 AvgDiskBytesPerWrite_Base { get; }
        UInt32 AvgDiskQueueLength { get; }
        UInt32 AvgDiskReadQueueLength { get; }
        UInt32 AvgDisksecPerRead { get; }
        UInt32 AvgDisksecPerRead_Base { get; }
        UInt32 AvgDisksecPerTransfer { get; }
        UInt32 AvgDisksecPerTransfer_Base { get; }
        UInt32 AvgDisksecPerWrite { get; }
        UInt32 AvgDisksecPerWrite_Base { get; }
        UInt32 AvgDiskWriteQueueLength { get; }
        UInt32 CurrentDiskQueueLength { get; }
        UInt32 DiskBytesPersec { get; }
        UInt32 DiskReadBytesPersec { get; }
        UInt32 DiskReadsPersec { get; }
        UInt32 DiskTransfersPersec { get; }
        UInt32 DiskWriteBytesPersec { get; }
        UInt32 DiskWritesPersec { get; }
        UInt32 PercentDiskReadTime { get; }
        UInt32 PercentDiskTime { get; }
        UInt32 PercentDiskWriteTime { get; }
        UInt32 PercentIdleTime { get; }
        UInt32 SplitIOPerSec { get; }
        String Name { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }

}
