namespace JEO3.Contracts
{
    public interface IWmiLockRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        String Name { get; }
        UInt32 AverageWaitTime { get; }
        UInt32 AverageWaitTimeBase { get; }
        UInt32 LockRequestsPersec { get; }
        UInt32 LockTimeoutsPersec { get; }
        UInt32 LockWaitsPersec { get; }
        UInt32 NumberofDeadlocksPersec { get; }
        UInt32 NumberofLockConversionsPersec { get; }
        UInt32 NumberofLockRequestsPersec { get; }
        UInt32 NumberofTimeoutsPersec { get; }
        UInt32 NumberofWaitsPersec { get; }
        UInt32 PercentLockRequestsTimeOut { get; }
        UInt32 PercentofLockWaits { get; }
        UInt32 TotalNumberofDeadlocks { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}