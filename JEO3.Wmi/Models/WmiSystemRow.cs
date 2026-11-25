using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiSystemRow : IWmiSystemRow
    {
        public string Name { get; init; } = string.Empty;

        public uint Processes { get; init; }
        public uint Threads { get; init; }
        public uint ProcessorQueueLength { get; init; }

        public uint ContextSwitchesPersec { get; init; }
        public uint SystemCallsPersec { get; init; }
        public uint ExceptionDispatchesPersec { get; init; }
        public uint AlignmentFixupsPersec { get; init; }

        public ulong FileControlBytesPersec { get; init; }

        public ulong SystemUpTime { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}
