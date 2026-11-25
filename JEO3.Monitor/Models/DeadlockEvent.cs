using System.Text.Json.Serialization;
using JEO3.Contracts;

namespace JEO3.Monitor
{
    public sealed class DeadlockEvent : IDeadlockEvent
    {
        [JsonPropertyName("I")]
        public long DeadlockEventId { get; set; }
        [JsonPropertyName("T")]
        public DateTime Timestamp { get; set; }
        [JsonPropertyName("V")]
        public string VictimSessionId { get; init; }
        [JsonPropertyName("P")]
        public IReadOnlyList<DeadlockParticipant> Participants { get; init; } = [];
        IReadOnlyList<IDeadlockParticipant> IDeadlockEvent.Participants => Participants;
        [JsonPropertyName("R")]
        public string RawXml { get; init; } = "";
    }
}
