using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiProcessorRow : IWmiProcessorRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt32 C1TransitionsPersec { get; set; }
        public UInt32 C2TransitionsPersec { get; set; }
        public UInt32 C3TransitionsPersec { get; set; }
        public UInt32 DPCTime { get; set; }
        public UInt32 DPCsQueuedPersec { get; set; }
        public UInt32 InterruptsPersec { get; set; }
        public String Name { get; set; }
        public UInt32 PercentC1Time { get; set; }
        public UInt32 PercentC2Time { get; set; }
        public UInt32 PercentC3Time { get; set; }
        public UInt32 PercentDPCTime { get; set; }
        public UInt32 PercentIdleTime { get; set; }
        public UInt32 PercentInterruptTime { get; set; }
        public UInt32 PercentPrivilegedTime { get; set; }
        public UInt32 PercentProcessorTime { get; set; }
        public UInt32 PercentUserTime { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}