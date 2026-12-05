namespace JEO3.Contracts
{
    public interface IWmiDatabaseRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        String Name { get; }
        UInt32 ActiveTransactions { get; }
        UInt32 BackupRestoreThroughputPersec { get; }
        UInt32 BulkCopyRowsPersec { get; }
        UInt32 BulkCopyThroughputPersec { get; }
        UInt32 DataFilesSizeKB { get; }
        UInt32 LogBytesFlushedPersec { get; }
        UInt32 LogCacheHitRatio { get; }
        UInt32 LogCacheHitRatio_Base { get; }
        UInt32 LogCacheReadsPersec { get; }
        UInt32 LogFilesSizeKB { get; }
        UInt32 LogFilesUsedSizeKB { get; }
        UInt32 LogFlushesPersec { get; }
        UInt32 LogFlushWaitTime { get; }
        UInt32 LogFlushWaitsPersec { get; }
        UInt32 LogPoolCacheMissesPersec { get; }
        UInt32 LogPoolDiskReadsPersec { get; }
        UInt32 LogPoolRequestsPersec { get; }
        UInt32 LogPoolCacheHitRatio { get; }
        UInt32 LogPoolCacheHitRatio_Base { get; }
        UInt32 PercentLogUsed { get; }
        UInt32 ReplPendingXacts { get; }
        UInt32 TransactionsPersec { get; }
        UInt32 WriteTransactionsPersec { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}