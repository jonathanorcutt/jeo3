using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiSystemMemoryRow : IWmiSystemMemoryRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt64 AvailableBytes { get; set; }
        public UInt64 AvailableKBytes { get; set; }
        public UInt64 AvailableMBytes { get; set; }
        public UInt64 CacheBytes { get; set; }
        public UInt64 CacheBytesPeak { get; set; }
        public UInt64 CacheFaultsPersec { get; set; }
        public UInt64 CommitLimit { get; set; }
        public UInt64 CommittedBytes { get; set; }
        public UInt32 DemandZeroFaultsPersec { get; set; }
        public UInt64 FreeSystemPageTableEntries { get; set; }
        public UInt32 PagesInputPersec { get; set; }
        public UInt32 PagesOutputPersec { get; set; }
        public UInt32 PagesPersec { get; set; }
        public UInt32 PageFaultsPersec { get; set; }
        public UInt32 PageReadsPersec { get; set; }
        public UInt32 PageWritesPersec { get; set; }
        public UInt64 PoolNonpagedBytes { get; set; }
        public UInt64 PoolPagedBytes { get; set; }
        public UInt64 PoolPagedResidentBytes { get; set; }
        public UInt32 SystemCacheResidentBytes { get; set; }
        public UInt32 SystemCodeResidentBytes { get; set; }
        public UInt32 SystemCodeTotalBytes { get; set; }
        public UInt32 SystemDriverResidentBytes { get; set; }
        public UInt32 SystemDriverTotalBytes { get; set; }
        public UInt32 TransitionFaultsPersec { get; set; }
        public UInt32 WriteCopiesPersec { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}