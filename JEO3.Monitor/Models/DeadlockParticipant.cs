using System.Text.Json.Serialization;
using JEO3.Contracts;
using JEO3.Providers.Extensions;

namespace JEO3.Monitor
{
    [JeoTable(nameof(DeadlockParticipant), Schema = "Prod")]
    public sealed class DeadlockParticipant : IDeadlockParticipant
    {
        [JeoKey(IsDbGenerated = false, IsPrimaryKey = true, Name = nameof(Timestamp))]
        [JsonPropertyName("PT")]
        public DateTime Timestamp { get; set; }
        [JsonPropertyName("S")]
        [JeoKey(IsDbGenerated = false, IsPrimaryKey = true, Name = nameof(SessionId))]
        public int SessionId { get; init; }
        [JsonPropertyName("PI")]
        [JeoKey(IsDbGenerated = false, IsForeignKey = true, Name = nameof(DeadlockEventId))]
        public long DeadlockEventId { get; set; }
        [JsonPropertyName("L")]
        public string LoginName { get; init; } = string.Empty;
        [JsonPropertyName("H")]
        public string HostName { get; init; } = string.Empty;
        [JsonPropertyName("PP")]
        public string ProgramName { get; init; } = string.Empty;
        [JsonPropertyName("LS")]
        public string LastStatement { get; init; } = string.Empty;
        [JsonPropertyName("I")]
        public bool IsVictim { get; init; }
    }
}
