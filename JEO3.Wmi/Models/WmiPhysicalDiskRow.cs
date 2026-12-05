using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiPhysicalDiskRow : IWmiPhysicalDiskRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt32 AvgDiskBytesPerRead { get; set; }
        public UInt32 AvgDiskBytesPerRead_Base { get; set; }
        public UInt32 AvgDiskBytesPerTransfer { get; set; }
        public UInt32 AvgDiskBytesPerTransfer_Base { get; set; }
        public UInt32 AvgDiskBytesPerWrite { get; set; }
        public UInt32 AvgDiskBytesPerWrite_Base { get; set; }
        public UInt32 AvgDiskQueueLength { get; set; }
        public UInt32 AvgDiskReadQueueLength { get; set; }
        public UInt32 AvgDisksecPerRead { get; set; }
        public UInt32 AvgDisksecPerRead_Base { get; set; }
        public UInt32 AvgDisksecPerTransfer { get; set; }
        public UInt32 AvgDisksecPerTransfer_Base { get; set; }
        public UInt32 AvgDisksecPerWrite { get; set; }
        public UInt32 AvgDisksecPerWrite_Base { get; set; }
        public UInt32 AvgDiskWriteQueueLength { get; set; }
        public UInt32 CurrentDiskQueueLength { get; set; }
        public UInt32 DiskBytesPersec { get; set; }
        public UInt32 DiskReadBytesPersec { get; set; }
        public UInt32 DiskReadsPersec { get; set; }
        public UInt32 DiskTransfersPersec { get; set; }
        public UInt32 DiskWriteBytesPersec { get; set; }
        public UInt32 DiskWritesPersec { get; set; }
        public UInt32 PercentDiskReadTime { get; set; }
        public UInt32 PercentDiskTime { get; set; }
        public UInt32 PercentDiskWriteTime { get; set; }
        public UInt32 PercentIdleTime { get; set; }
        public UInt32 SplitIOPerSec { get; set; }
        public String Name { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}