namespace JEO3.Contracts
{
    public interface IWmiProcessorRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt32 C1TransitionsPersec { get; }
        UInt32 C2TransitionsPersec { get; }
        UInt32 C3TransitionsPersec { get; }
        UInt32 DPCTime { get; }
        UInt32 DPCsQueuedPersec { get; }
        UInt32 InterruptsPersec { get; }
        String Name { get; }
        UInt32 PercentC1Time { get; }
        UInt32 PercentC2Time { get; }
        UInt32 PercentC3Time { get; }
        UInt32 PercentDPCTime { get; }
        UInt32 PercentIdleTime { get; }
        UInt32 PercentInterruptTime { get; }
        UInt32 PercentPrivilegedTime { get; }
        UInt32 PercentProcessorTime { get; }
        UInt32 PercentUserTime { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}