namespace JEO3.Contracts
{
    public interface IDeadlockEvent
    {
        long DeadlockEventId { get; set; }
        DateTime Timestamp { get; }
        string VictimSessionId { get; }
        IReadOnlyList<IDeadlockParticipant> Participants { get; }
        string RawXml { get; }
    }
}
