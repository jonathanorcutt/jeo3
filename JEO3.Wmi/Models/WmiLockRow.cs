using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiLockRow : IWmiLockRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public String Name { get; set; }
        public UInt32 AverageWaitTime { get; set; }
        public UInt32 AverageWaitTimeBase { get; set; }
        public UInt32 LockRequestsPersec { get; set; }
        public UInt32 LockTimeoutsPersec { get; set; }
        public UInt32 LockWaitsPersec { get; set; }
        public UInt32 NumberofDeadlocksPersec { get; set; }
        public UInt32 NumberofLockConversionsPersec { get; set; }
        public UInt32 NumberofLockRequestsPersec { get; set; }
        public UInt32 NumberofTimeoutsPersec { get; set; }
        public UInt32 NumberofWaitsPersec { get; set; }
        public UInt32 PercentLockRequestsTimeOut { get; set; }
        public UInt32 PercentofLockWaits { get; set; }
        public UInt32 TotalNumberofDeadlocks { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}