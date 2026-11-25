namespace JEO3.Contracts
{
    public interface IWmiProcessorRow
    {
        string Name { get; }

        ulong PercentProcessorTime { get; }
        ulong PercentUserTime { get; }
        ulong PercentPrivilegedTime { get; }
        ulong PercentInterruptTime { get; }
        ulong PercentDPCTime { get; }
        ulong InterruptsPersec { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }
}
