using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{ 
    public static class DeadlockGraphBuilder
    {
        private sealed record DeadlockProcess(string Id, string Spid, string Login, string Db, string WaitMs, bool Victim, string Sql);
        private sealed record DeadlockResource(string Id, string Kind, string Mode, string Obj, string Index, List<(string Id, string Mode)> Owners, List<(string Id, string Mode)> Waiters);

        public static string Hex(object color) => color?.ToString() ?? string.Empty;
        private static string Attr(XElement e, string name) => (string?)e.Attribute(name) ?? string.Empty;
        private static string Enc(string text) => WebUtility.HtmlEncode(text);
        private static string ShortName(string name) => string.Join(".", name.Split('.').TakeLast(2));
        private static List<(string Id, string Mode)> Participants(XElement resource, string list, string item) => resource.Element(list)?.Elements(item).Select(x => (Attr(x, "id"), Attr(x, "mode"))).ToList() ?? new List<(string Id, string Mode)>();

        public static void Apply(ChartOptions options, ChartTheme theme, string xml)
        {
            var (nodes, links) = Build(xml, theme);
            var series = (GraphSeries)options.Series![0];
            series.Data = nodes;
            series.Links = links;
        }
        public static (List<object> Nodes, List<object> Links) Build(string xml, ChartTheme theme)
        {
            var root = XDocument.Parse(xml).Descendants("deadlock").First();
            var victims = root.Element("victim-list")?.Elements("victimProcess").Select(v => Attr(v, "id")).ToHashSet() ?? new HashSet<string>();

            var processes = root.Element("process-list")!.Elements("process").Select(p => new DeadlockProcess(Attr(p, "id"), Attr(p, "spid"), Attr(p, "loginname"), Attr(p, "currentdbname"), Attr(p, "waittime"), victims.Contains(Attr(p, "id")), Regex.Replace(p.Element("inputbuf")?.Value ?? string.Empty, @"\s+", " ").Trim())).ToList();

            var resources = root.Element("resource-list")!.Elements()
                .Select(r =>
                {
                    var u = r.Element("UnderlyingResource")?.Elements().FirstOrDefault() ?? r;
                    return new DeadlockResource(
                        Attr(r, "id"),
                        r.Name.LocalName,
                        Attr(r, "mode"),
                        Attr(u, "objectname"),
                        Attr(u, "indexname"),
                        Participants(r, "owner-list", "owner"),
                        Participants(r, "waiter-list", "waiter"));
                })
                .GroupBy(r => r.Id)
                .Select(g =>
                {
                    var first = g.First();
                    return first with
                    {
                        Owners = g.SelectMany(x => x.Owners).Distinct().ToList(),
                        Waiters = g.SelectMany(x => x.Waiters).Distinct().ToList()
                    };
                })
                .ToList();

            // Nodes sit on an ellipse in cycle order, so the owns/waits arrows chase each other around the ring.
            var order = CycleOrder(processes, resources);
            var position = order.Select((id, i) => (id, angle: -Math.PI / 2 + 2 * Math.PI * i / order.Count)).ToDictionary(t => t.id, t => (X: Math.Round(300 * Math.Cos(t.angle), 1), Y: Math.Round(130 * Math.Sin(t.angle), 1)));

            var nodes = new List<object>();
            nodes.AddRange(processes.Select(p => new { id = p.Id, name = $"SPID {p.Spid}{(p.Victim ? "\nVICTIM" : string.Empty)}", category = p.Victim ? 1 : 0, symbol = "circle", symbolSize = 84, x = position[p.Id].X, y = position[p.Id].Y, tip = $"<b>SPID {Enc(p.Spid)}</b>{(p.Victim ? " (victim)" : string.Empty)}<br/>{Enc(p.Login)} · {Enc(p.Db)} · waited {Enc(p.WaitMs)} ms<br/>{Enc(p.Sql.Length > 500 ? p.Sql[..500] : p.Sql)}" }));
            nodes.AddRange(resources.Select(r => new { id = r.Id, name = $"{ShortName(r.Obj)}\n{r.Index}\n{r.Kind} · {r.Mode}", category = 2, symbol = "roundRect", symbolSize = new[] { 250, 66 }, x = position[r.Id].X, y = position[r.Id].Y, tip = $"<b>{Enc(r.Kind)}</b> {Enc(r.Obj)}<br/>{Enc(r.Index)}" }));

            var ownsColor = Hex(theme.SeriesPrimary);
            var waitsColor = Hex(theme.SeriesSecondary);
            var links = resources.SelectMany(r => r.Owners.Select(o => (object)new { source = r.Id, target = o.Id, label = $"owns · {o.Mode}", lineStyle = new { color = ownsColor } }).Concat(r.Waiters.Select(w => (object)new { source = w.Id, target = r.Id, label = $"waits · {w.Mode}", lineStyle = new { color = waitsColor } }))).ToList();

            return (nodes, links);
        }
        private static List<string> CycleOrder(List<DeadlockProcess> processes, List<DeadlockResource> resources)
        {
            var resourceById = resources.ToDictionary(r => r.Id);
            var waitsFor = new Dictionary<string, string>();

            foreach (var r in resources) foreach (var w in r.Waiters) waitsFor.TryAdd(w.Id, r.Id);

            var order = new List<string>();
            var seen = new HashSet<string>();
            var current = (processes.FirstOrDefault(p => p.Victim) ?? processes.FirstOrDefault())?.Id;

            while (current != null && !seen.Contains(current) && waitsFor.TryGetValue(current, out var resourceId))
            {
                seen.Add(current);
                order.Add(current);
                order.Add(resourceId);
                current = resourceById[resourceId].Owners.Select(o => o.Id).FirstOrDefault(id => !seen.Contains(id));
            }

            // Anything outside the cycle goes last.
            order.AddRange(processes.Select(p => p.Id));
            order.AddRange(resources.Select(r => r.Id));
            return order.Distinct().ToList();
        }
    }
}