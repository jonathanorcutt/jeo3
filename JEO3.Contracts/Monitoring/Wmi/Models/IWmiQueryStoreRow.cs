namespace JEO3.Contracts
{
    public interface IWmiQueryStoreRow
    {
        string Caption { get;}
        string Description { get;}
        UInt64 Frequency_Object { get;}
        UInt64 Frequency_PerfTime { get;}
        UInt64 Frequency_Sys100NS { get;}
        String Name { get;}
        UInt32 ActualState { get;}
        UInt32 DataFlushInterval { get;}
        UInt32 ErrorReportingServiceEnabled { get;}
        UInt32 FlushIntervalSeconds { get;}
        UInt32 MaxStorageSizeMB { get;}
        UInt32 QueryCaptureMode { get;}
        UInt32 SizeBasedCleanupMode { get;}
        UInt32 SpaceUsedMB { get;}
        UInt32 StatisticsCollectionInterval { get;}
        UInt32 StaleQueryThresholdDays { get;}
        UInt32 State { get;}
        UInt64 Timestamp_Object { get;}
        UInt64 Timestamp_PerfTime { get;}
        UInt64 Timestamp_Sys100NS { get;}
    }
}