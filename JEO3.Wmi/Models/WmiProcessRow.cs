using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiProcessRow : IWmiProcessRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt32 CreatingProcessID { get; set; }
        public UInt64 ElapsedTime { get; set; }
        public UInt32 HandleCount { get; set; }
        public UInt32 IDProcess { get; set; }
        public UInt64 IODataBytesPersec { get; set; }
        public UInt64 IODataOperationsPersec { get; set; }
        public UInt64 IOOtherBytesPersec { get; set; }
        public UInt64 IOOtherOperationsPersec { get; set; }
        public UInt64 IOReadBytesPersec { get; set; }
        public UInt64 IOReadOperationsPersec { get; set; }
        public UInt64 IOWriteBytesPersec { get; set; }
        public UInt64 IOWriteOperationsPersec { get; set; }
        public String Name { get; set; }
        public UInt32 PageFaultsPersec { get; set; }
        public UInt64 PageFileBytes { get; set; }
        public UInt64 PageFileBytesPeak { get; set; }
        public UInt64 PercentPrivilegedTime { get; set; }
        public UInt64 PercentProcessorTime { get; set; }
        public UInt64 PercentUserTime { get; set; }
        public UInt32 PoolNonpagedBytes { get; set; }
        public UInt32 PoolPagedBytes { get; set; }
        public UInt32 PriorityBase { get; set; }
        public UInt64 PrivateBytes { get; set; }
        public UInt32 ThreadCount { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
        public UInt64 VirtualBytes { get; set; }
        public UInt64 VirtualBytesPeak { get; set; }
        public UInt64 WorkingSet { get; set; }
        public UInt64 WorkingSetPeak { get; set; }
    }
}