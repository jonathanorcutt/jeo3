namespace JEO3.Contracts
{
    public interface IWaitRateSample
    {
        DateTime Timestamp { get; }
        double TotalWaitMsPerSec { get; }
        double TotalWaitingTasksPerSec { get; }
        double ElapsedSeconds { get; }
        IReadOnlyList<IWaitTypeRate> TopWaits { get; }
    }
}
