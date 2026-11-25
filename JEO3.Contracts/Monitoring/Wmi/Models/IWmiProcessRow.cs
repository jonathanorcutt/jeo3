using System;
using System.Collections.Generic;
using System.Text;
namespace JEO3.Contracts
{
    public interface IWmiProcessRow
    {
        string Name { get; }
        uint IDProcess { get; }
        uint CreatingProcessID { get; }
        uint PriorityBase { get; }
        uint HandleCount { get; }
        uint ThreadCount { get; }
        uint PageFaultsPersec { get; }

        ulong ElapsedTime { get; }
        ulong PercentProcessorTime { get; }
        ulong PercentUserTime { get; }
        ulong PercentPrivilegedTime { get; }
        ulong PrivateBytes { get; }
        ulong WorkingSet { get; }
        ulong WorkingSetPeak { get; }
        ulong VirtualBytes { get; }
        ulong VirtualBytesPeak { get; }
        ulong PageFileBytes { get; }
        ulong PageFileBytesPeak { get; }

        ulong IODataBytesPerSec { get; }
        ulong IOReadBytesPerSec { get; }
        ulong IOWriteBytesPerSec { get; }
        ulong IOOtherBytesPerSec { get; }
        ulong IODataOperationsPerSec { get; }
        ulong IOReadOperationsPerSec { get; }
        ulong IOWriteOperationsPerSec { get; }
        ulong IOOtherOperationsPerSec { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }
}