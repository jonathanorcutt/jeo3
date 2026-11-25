namespace JEO3.Contracts
{
    public interface IWmiSystemMemoryRow
    {
        ulong AvailableBytes { get; }
        ulong AvailableKBytes { get; }
        ulong AvailableMBytes { get; }
        ulong CommittedBytes { get; }
        ulong CommitLimit { get; }
        ulong CacheBytes { get; }
        ulong CacheBytesPeak { get; }
        ulong CacheFaultsPersec { get; }

        ulong PageFaultsPersec { get; }
        ulong PageReadsPersec { get; }
        ulong PageWritesPersec { get; }
        ulong PagesInputPersec { get; }
        ulong PagesOutputPersec { get; }
        ulong PagesPersec { get; }

        ulong PoolPagedBytes { get; }
        ulong PoolNonpagedBytes { get; }
        ulong PoolPagedAllocs { get; }
        ulong PoolNonpagedAllocs { get; }

        ulong FreeAndZeroPageListBytes { get; }
        ulong ModifiedPageListBytes { get; }
        ulong SystemCacheResidentBytes { get; }
        ulong SystemCodeResidentBytes { get; }
        ulong SystemDriverResidentBytes { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }
}
