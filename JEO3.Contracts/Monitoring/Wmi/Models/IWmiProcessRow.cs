using System;
using System.Collections.Generic;
using System.Text;
namespace JEO3.Contracts
{
    public interface IWmiProcessRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt32 CreatingProcessID { get; }
        UInt64 ElapsedTime { get; }
        UInt32 HandleCount { get; }
        UInt32 IDProcess { get; }
        UInt64 IODataBytesPersec { get; }
        UInt64 IODataOperationsPersec { get; }
        UInt64 IOOtherBytesPersec { get; }
        UInt64 IOOtherOperationsPersec { get; }
        UInt64 IOReadBytesPersec { get; }
        UInt64 IOReadOperationsPersec { get; }
        UInt64 IOWriteBytesPersec { get; }
        UInt64 IOWriteOperationsPersec { get; }
        String Name { get; }
        UInt32 PageFaultsPersec { get; }
        UInt64 PageFileBytes { get; }
        UInt64 PageFileBytesPeak { get; }
        UInt64 PercentPrivilegedTime { get; }
        UInt64 PercentProcessorTime { get; }
        UInt64 PercentUserTime { get; }
        UInt32 PoolNonpagedBytes { get; }
        UInt32 PoolPagedBytes { get; }
        UInt32 PriorityBase { get; }
        UInt64 PrivateBytes { get; }
        UInt32 ThreadCount { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
        UInt64 VirtualBytes { get; }
        UInt64 VirtualBytesPeak { get; }
        UInt64 WorkingSet { get; }
        UInt64 WorkingSetPeak { get; }
    }
}