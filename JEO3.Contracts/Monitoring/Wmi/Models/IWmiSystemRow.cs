namespace JEO3.Contracts
{
    public interface IWmiSystemRow
    {
        string Name { get; }

        uint Processes { get; }
        uint Threads { get; }
        uint ProcessorQueueLength { get; }

        uint ContextSwitchesPersec { get; }
        uint SystemCallsPersec { get; }
        uint ExceptionDispatchesPersec { get; }
        uint AlignmentFixupsPersec { get; }

        ulong FileControlBytesPersec { get; }

        ulong SystemUpTime { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }
}
