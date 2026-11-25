using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiProcessRow : IWmiProcessRow
    {
        public string Name { get; init; } = string.Empty;
        public uint IDProcess { get; init; }
        public uint CreatingProcessID { get; init; }
        public uint PriorityBase { get; init; }
        public uint HandleCount { get; init; }
        public uint ThreadCount { get; init; }
        public uint PageFaultsPersec { get; init; }

        public ulong ElapsedTime { get; init; }
        public ulong PercentProcessorTime { get; init; }
        public ulong PercentUserTime { get; init; }
        public ulong PercentPrivilegedTime { get; init; }
        public ulong PrivateBytes { get; init; }
        public ulong WorkingSet { get; init; }
        public ulong WorkingSetPeak { get; init; }
        public ulong VirtualBytes { get; init; }
        public ulong VirtualBytesPeak { get; init; }
        public ulong PageFileBytes { get; init; }
        public ulong PageFileBytesPeak { get; init; }

        public ulong IODataBytesPerSec { get; init; }
        public ulong IOReadBytesPerSec { get; init; }
        public ulong IOWriteBytesPerSec { get; init; }
        public ulong IOOtherBytesPerSec { get; init; }
        public ulong IODataOperationsPerSec { get; init; }
        public ulong IOReadOperationsPerSec { get; init; }
        public ulong IOWriteOperationsPerSec { get; init; }
        public ulong IOOtherOperationsPerSec { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}