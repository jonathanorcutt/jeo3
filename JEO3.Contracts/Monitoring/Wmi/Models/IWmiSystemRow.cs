namespace JEO3.Contracts
{
    public interface IWmiSystemRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt32 AlignmentFixupsPersec { get; }
        UInt32 ContextSwitchesPersec { get; }
        UInt32 ExceptionDispatchesPersec { get; }
        UInt32 FileControlBytesPersec { get; }
        UInt32 FileControlOperationsPersec { get; }
        UInt32 FileDataOperationsPersec { get; }
        UInt32 FileReadBytesPersec { get; }
        UInt32 FileReadOperationsPersec { get; }
        UInt32 FileWriteBytesPersec { get; }
        UInt32 FileWriteOperationsPersec { get; }
        UInt32 FloatingEmulationsPersec { get; }
        UInt32 Processes { get; }
        UInt32 ProcessorQueueLength { get; }
        UInt32 SystemCallsPersec { get; }
        UInt32 SystemUpTime { get; }
        UInt32 Threads { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}