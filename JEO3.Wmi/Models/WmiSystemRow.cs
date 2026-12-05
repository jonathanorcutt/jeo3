using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiSystemRow : IWmiSystemRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt32 AlignmentFixupsPersec { get; set; }
        public UInt32 ContextSwitchesPersec { get; set; }
        public UInt32 ExceptionDispatchesPersec { get; set; }
        public UInt32 FileControlBytesPersec { get; set; }
        public UInt32 FileControlOperationsPersec { get; set; }
        public UInt32 FileDataOperationsPersec { get; set; }
        public UInt32 FileReadBytesPersec { get; set; }
        public UInt32 FileReadOperationsPersec { get; set; }
        public UInt32 FileWriteBytesPersec { get; set; }
        public UInt32 FileWriteOperationsPersec { get; set; }
        public UInt32 FloatingEmulationsPersec { get; set; }
        public UInt32 Processes { get; set; }
        public UInt32 ProcessorQueueLength { get; set; }
        public UInt32 SystemCallsPersec { get; set; }
        public UInt32 SystemUpTime { get; set; }
        public UInt32 Threads { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}