namespace JEO3.Contracts
{
    public interface IWmiSystemMemoryRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt64 AvailableBytes { get; }
        UInt64 AvailableKBytes { get; }
        UInt64 AvailableMBytes { get; }
        UInt64 CacheBytes { get; }
        UInt64 CacheBytesPeak { get; }
        UInt64 CacheFaultsPersec { get; }
        UInt64 CommitLimit { get; }
        UInt64 CommittedBytes { get; }
        UInt32 DemandZeroFaultsPersec { get; }
        UInt64 FreeSystemPageTableEntries { get; }
        UInt32 PagesInputPersec { get; }
        UInt32 PagesOutputPersec { get; }
        UInt32 PagesPersec { get; }
        UInt32 PageFaultsPersec { get; }
        UInt32 PageReadsPersec { get; }
        UInt32 PageWritesPersec { get; }
        UInt64 PoolNonpagedBytes { get; }
        UInt64 PoolPagedBytes { get; }
        UInt64 PoolPagedResidentBytes { get; }
        UInt32 SystemCacheResidentBytes { get; }
        UInt32 SystemCodeResidentBytes { get; }
        UInt32 SystemCodeTotalBytes { get; }
        UInt32 SystemDriverResidentBytes { get; }
        UInt32 SystemDriverTotalBytes { get; }
        UInt32 TransitionFaultsPersec { get; }
        UInt32 WriteCopiesPersec { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}
