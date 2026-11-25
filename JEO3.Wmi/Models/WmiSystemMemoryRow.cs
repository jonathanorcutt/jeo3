using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiSystemMemoryRow : IWmiSystemMemoryRow
    {
        public ulong AvailableBytes { get; init; }
        public ulong AvailableKBytes { get; init; }
        public ulong AvailableMBytes { get; init; }
        public ulong CommittedBytes { get; init; }
        public ulong CommitLimit { get; init; }
        public ulong CacheBytes { get; init; }
        public ulong CacheBytesPeak { get; init; }
        public ulong CacheFaultsPersec { get; init; }

        public ulong PageFaultsPersec { get; init; }
        public ulong PageReadsPersec { get; init; }
        public ulong PageWritesPersec { get; init; }
        public ulong PagesInputPersec { get; init; }
        public ulong PagesOutputPersec { get; init; }
        public ulong PagesPersec { get; init; }

        public ulong PoolPagedBytes { get; init; }
        public ulong PoolNonpagedBytes { get; init; }
        public ulong PoolPagedAllocs { get; init; }
        public ulong PoolNonpagedAllocs { get; init; }

        public ulong FreeAndZeroPageListBytes { get; init; }
        public ulong ModifiedPageListBytes { get; init; }
        public ulong SystemCacheResidentBytes { get; init; }
        public ulong SystemCodeResidentBytes { get; init; }
        public ulong SystemDriverResidentBytes { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}
