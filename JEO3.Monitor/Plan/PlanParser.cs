using System.Globalization;
using System.Xml.Linq;

namespace JEO3.Monitor
{
    public static class PlanParser
    {
        public static PlanStatementModel? Parse(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return null;
            var doc = XDocument.Parse(xml.Trim());
            var stmt = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.StartsWith("Stmt") && e.Elements().Any(c => c.Name.LocalName == "QueryPlan"));
            var relOp = stmt?.Elements().First(c => c.Name.LocalName == "QueryPlan").Elements().FirstOrDefault(c => c.Name.LocalName == "RelOp");
            if (stmt is null || relOp is null) return null;
            var root = Build(relOp);
            return new PlanStatementModel
            {
                StatementText = Attr(stmt, "StatementText") ?? "",
                StatementType = Attr(stmt, "StatementType") ?? "",
                StatementCost = Num(stmt, "StatementSubTreeCost"),
                EarlyAbortReason = Attr(stmt, "StatementOptmEarlyAbortReason"),
                NodeCount = Count(root),
                Root = root
            };
        }

        private static PlanNode Build(XElement relOp)
        {
            // All <Object> elements owned directly by this RelOp (excluding nested child RelOps)
            var ownedObjects = relOp.Descendants()
                .Where(e => e.Name.LocalName == "Object"
                         && e.Ancestors().FirstOrDefault(a => a.Name.LocalName == "RelOp") == relOp)
                .ToList();

            static string? FormatTarget(XElement? obj)
            {
                if (obj is null) return null;
                var schema = Clean(Attr(obj, "Schema"));
                var table = Clean(Attr(obj, "Table"));
                if (string.IsNullOrEmpty(table)) return null;
                return string.IsNullOrEmpty(schema) ? table : $"{schema}.{table}";
            }

            var primaryObj = ownedObjects.FirstOrDefault(o => !string.IsNullOrEmpty(Clean(Attr(o, "Table"))));
            var target = FormatTarget(primaryObj);

            var node = new PlanNode
            {
                NodeId = (int)Num(relOp, "NodeId"),
                PhysicalOp = Attr(relOp, "PhysicalOp") ?? "",
                LogicalOp = Attr(relOp, "LogicalOp") ?? "",
                EstimateRows = Num(relOp, "EstimateRows"),
                SubtreeCost = Num(relOp, "EstimatedTotalSubtreeCost"),
                Target = target,
                IndexName = primaryObj is null ? null : Clean(Attr(primaryObj, "Index")),
                HasWarnings = relOp.Elements().Any(e => e.Name.LocalName == "Warnings")
            };

            // If a single RelOp references additional distinct tables (e.g., prefetch/lookup objects), preserve them
            foreach (var extraObj in ownedObjects.Skip(1))
            {
                var extraTarget = FormatTarget(extraObj);
                if (!string.IsNullOrEmpty(extraTarget) && !string.Equals(extraTarget, target, StringComparison.OrdinalIgnoreCase))
                {
                    node.Children.Add(new PlanNode
                    {
                        NodeId = node.NodeId,
                        PhysicalOp = node.PhysicalOp,
                        LogicalOp = node.LogicalOp,
                        EstimateRows = node.EstimateRows,
                        SubtreeCost = 0,
                        OperatorCost = 0,
                        Target = extraTarget,
                        IndexName = Clean(Attr(extraObj, "Index"))
                    });
                }
            }

            // All immediate child <RelOp> nodes at any XML wrapper depth
            var childRelOps = relOp.Descendants()
                .Where(e => e.Name.LocalName == "RelOp"
                         && e.Ancestors().FirstOrDefault(a => a.Name.LocalName == "RelOp") == relOp);

            foreach (var child in childRelOps)
            {
                node.Children.Add(Build(child));
            }

            node.OperatorCost = Math.Max(0, node.SubtreeCost - node.Children.Sum(c => c.SubtreeCost));
            return node;
        }

        private static int Count(PlanNode n) => 1 + n.Children.Sum(Count);
        private static string? Attr(XElement e, string name) => (string?)e.Attribute(name);
        private static string? Clean(string? s) => s?.Trim('[', ']');
        private static double Num(XElement e, string name) => double.TryParse((string?)e.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }
}