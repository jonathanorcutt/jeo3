using System.Xml.Linq;
using JEO3.Monitor.Models;

namespace JEO3.Monitor
{
    /// <summary>Pure functions: deadlock XML to participants, and participants to deduplicated DB rows.</summary>
    internal static class DeadlockHydrator
    {
        public static DeadlockEvent Hydrate(DeadlockEvent evt)
        {
            if (string.IsNullOrWhiteSpace(evt.RawXml)) { return evt; }

            var root = XElement.Parse(evt.RawXml);
            var deadlock = root.Name.LocalName == "deadlock" ? root : root.Descendants("deadlock").FirstOrDefault();
            if (deadlock is null) { return evt; }

            var victimIds = deadlock.Element("victim-list")?.Elements("victimProcess").Select(v => v.Attribute("id")?.Value).Where(id => !string.IsNullOrEmpty(id)).ToHashSet() ?? [];

            var participants = deadlock.Element("process-list")?.Elements("process").Select(p => new DeadlockParticipant
            {
                DeadlockEventId = evt.DeadlockEventId,
                Timestamp = evt.Timestamp,
                SessionId = int.TryParse(p.Attribute("spid")?.Value, out var spid) ? spid : -1,
                LoginName = p.Attribute("loginname")?.Value ?? "",
                HostName = p.Attribute("hostname")?.Value ?? "",
                ProgramName = p.Attribute("clientapp")?.Value ?? "",
                LastStatement = p.Element("inputbuf")?.Value?.Trim() ?? "",
                IsVictim = victimIds.Contains(p.Attribute("id")?.Value ?? ""),
            }).ToList() ?? [];

            return new DeadlockEvent { DeadlockEventId = evt.DeadlockEventId, Timestamp = evt.Timestamp, VictimSessionId = evt.VictimSessionId, RawXml = evt.RawXml, Participants = participants };
        }

        /// <summary>Flattens participants across events, collapsing duplicates on (millisecond timestamp, session id) to match the table's primary key.</summary>
        public static List<DeadlockParticipant> ToRows(IEnumerable<DeadlockEvent> deadlocks)
        {
            return deadlocks
                .Where(d => d.Participants != null)
                .SelectMany(d => d.Participants!)
                .GroupBy(p => (Timestamp: TruncateToMilliseconds(p.Timestamp), p.SessionId))
                .Select(group =>
                {
                    var primary = group.FirstOrDefault(p => p.IsVictim) ?? group.First();
                    return new DeadlockParticipant
                    {
                        DeadlockEventId = primary.DeadlockEventId,
                        Timestamp = group.Key.Timestamp,
                        SessionId = primary.SessionId,
                        LoginName = primary.LoginName,
                        HostName = primary.HostName,
                        ProgramName = primary.ProgramName,
                        LastStatement = group.Select(p => p.LastStatement).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? primary.LastStatement,
                        IsVictim = group.Any(p => p.IsVictim)
                    };
                })
                .ToList();
        }

        private static DateTime TruncateToMilliseconds(DateTime t) => new(t.Ticks - (t.Ticks % TimeSpan.TicksPerMillisecond), t.Kind);
    }
}
