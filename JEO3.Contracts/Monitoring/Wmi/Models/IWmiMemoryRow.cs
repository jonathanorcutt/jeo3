namespace JEO3.Contracts
{
    public interface IWmiMemoryRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        String Name { get; }
        UInt64 AllocatedBytesPersec { get; }
        UInt64 FinalizationSurvivors { get; }
        UInt64 Gen0heapsize { get; }
        UInt64 Gen0PromotedBytesPerSec { get; }
        UInt64 Gen1heapsize { get; }
        UInt64 Gen1PromotedBytesPerSec { get; }
        UInt64 Gen2heapsize { get; }
        UInt64 LargeObjectHeapsize { get; }
        UInt64 NumberBytesinallHeaps { get; }
        UInt64 NumberGCHandles { get; }
        UInt64 NumberGen0Collections { get; }
        UInt64 NumberGen1Collections { get; }
        UInt64 NumberGen2Collections { get; }
        UInt64 NumberInducedGC { get; }
        UInt64 NumberofPinnedObjects { get; }
        UInt64 NumberofSinkBlocksinuse { get; }
        UInt64 NumberTotalcommittedBytes { get; }
        UInt64 NumberTotalreservedBytes { get; }
        UInt32 PercentTimeinGC { get; }
        UInt64 PromotedFinalizationMemoryfromGen0 { get; }
        UInt64 PromotedMemoryfromGen0 { get; }
        UInt64 PromotedMemoryfromGen1 { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}
