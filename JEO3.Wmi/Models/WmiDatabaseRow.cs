using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiDatabaseRow : IWmiDatabaseRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public String Name { get; set; }
        public UInt32 ActiveTransactions { get; set; }
        public UInt32 BackupRestoreThroughputPersec { get; set; }
        public UInt32 BulkCopyRowsPersec { get; set; }
        public UInt32 BulkCopyThroughputPersec { get; set; }
        public UInt32 DataFilesSizeKB { get; set; }
        public UInt32 LogBytesFlushedPersec { get; set; }
        public UInt32 LogCacheHitRatio { get; set; }
        public UInt32 LogCacheHitRatio_Base { get; set; }
        public UInt32 LogCacheReadsPersec { get; set; }
        public UInt32 LogFilesSizeKB { get; set; }
        public UInt32 LogFilesUsedSizeKB { get; set; }
        public UInt32 LogFlushesPersec { get; set; }
        public UInt32 LogFlushWaitTime { get; set; }
        public UInt32 LogFlushWaitsPersec { get; set; }
        public UInt32 LogPoolCacheMissesPersec { get; set; }
        public UInt32 LogPoolDiskReadsPersec { get; set; }
        public UInt32 LogPoolRequestsPersec { get; set; }
        public UInt32 LogPoolCacheHitRatio { get; set; }
        public UInt32 LogPoolCacheHitRatio_Base { get; set; }
        public UInt32 PercentLogUsed { get; set; }
        public UInt32 ReplPendingXacts { get; set; }
        public UInt32 TransactionsPersec { get; set; }
        public UInt32 WriteTransactionsPersec { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}