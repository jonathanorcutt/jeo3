using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiProcessorRow : IWmiProcessorRow
    {
        public string Name { get; init; } = string.Empty;

        public ulong PercentProcessorTime { get; init; }
        public ulong PercentUserTime { get; init; }
        public ulong PercentPrivilegedTime { get; init; }
        public ulong PercentInterruptTime { get; init; }
        public ulong PercentDPCTime { get; init; }
        public ulong InterruptsPersec { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}
