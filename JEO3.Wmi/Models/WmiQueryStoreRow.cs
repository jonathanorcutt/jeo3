using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiQueryStoreRow : IWmiQueryStoreRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public String Name { get; set; }
        public UInt32 ActualState { get; set; }
        public UInt32 DataFlushInterval { get; set; }
        public UInt32 ErrorReportingServiceEnabled { get; set; }
        public UInt32 FlushIntervalSeconds { get; set; }
        public UInt32 MaxStorageSizeMB { get; set; }
        public UInt32 QueryCaptureMode { get; set; }
        public UInt32 SizeBasedCleanupMode { get; set; }
        public UInt32 SpaceUsedMB { get; set; }
        public UInt32 StatisticsCollectionInterval { get; set; }
        public UInt32 StaleQueryThresholdDays { get; set; }
        public UInt32 State { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}