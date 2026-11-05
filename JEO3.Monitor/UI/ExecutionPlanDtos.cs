using System.Globalization;
using System.Xml.Linq;

namespace JEO3.Monitor;

public sealed class PlanNode
{
    public int NodeId { get; init; }
    public string PhysicalOp { get; init; } = "";
    public string LogicalOp { get; init; } = "";
    public double EstimateRows { get; init; }
    public double SubtreeCost { get; init; }
    public double OperatorCost { get; set; }
    public string? Target { get; init; }
    public string? IndexName { get; init; }
    public bool HasWarnings { get; init; }
    public List<PlanNode> Children { get; } = new();
}

public sealed class PlanStatementModel
{
    public string StatementText { get; init; } = "";
    public string StatementType { get; init; } = "";
    public double StatementCost { get; init; }
    public string? EarlyAbortReason { get; init; }
    public int NodeCount { get; init; }
    public PlanNode? Root { get; init; }
}

public static class PlanParser
{
    // Accepts a full ShowPlanXML document (batch or statement plan). Returns the first statement that has a QueryPlan, or null if there is none.
    public static PlanStatementModel? Parse(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        var doc = XDocument.Parse(xml.Trim());
        var stmt = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.StartsWith("Stmt") && e.Elements().Any(c => c.Name.LocalName == "QueryPlan"));
        var relOp = stmt?.Elements().First(c => c.Name.LocalName == "QueryPlan").Elements().FirstOrDefault(c => c.Name.LocalName == "RelOp");
        if (stmt is null || relOp is null) return null;
        var root = Build(relOp);
        return new PlanStatementModel { StatementText = Attr(stmt, "StatementText") ?? "", StatementType = Attr(stmt, "StatementType") ?? "", StatementCost = Num(stmt, "StatementSubTreeCost"), EarlyAbortReason = Attr(stmt, "StatementOptmEarlyAbortReason"), NodeCount = Count(root), Root = root };
    }

    private static PlanNode Build(XElement relOp)
    {
        // the operator-specific element (IndexScan, TableScan, ...) holds the Object; child RelOps sit under the operator element (NestedLoops, Hash, Top, Sort, ...)
        var obj = relOp.Elements().SelectMany(e => e.Elements()).FirstOrDefault(o => o.Name.LocalName == "Object");
        var target = obj is null ? null : string.Join(".", new[] { Clean(Attr(obj, "Schema")), Clean(Attr(obj, "Table")) }.Where(s => !string.IsNullOrEmpty(s)));
        var node = new PlanNode { NodeId = (int)Num(relOp, "NodeId"), PhysicalOp = Attr(relOp, "PhysicalOp") ?? "", LogicalOp = Attr(relOp, "LogicalOp") ?? "", EstimateRows = Num(relOp, "EstimateRows"), SubtreeCost = Num(relOp, "EstimatedTotalSubtreeCost"), Target = string.IsNullOrEmpty(target) ? null : target, IndexName = obj is null ? null : Clean(Attr(obj, "Index")), HasWarnings = relOp.Elements().Any(e => e.Name.LocalName == "Warnings") };
        foreach (var child in relOp.Elements().SelectMany(e => e.Elements().Where(c => c.Name.LocalName == "RelOp"))) node.Children.Add(Build(child));
        node.OperatorCost = Math.Max(0, node.SubtreeCost - node.Children.Sum(c => c.SubtreeCost));
        return node;
    }

    private static int Count(PlanNode n) => 1 + n.Children.Sum(Count);
    private static string? Attr(XElement e, string name) => (string?)e.Attribute(name);
    private static string? Clean(string? s) => s?.Trim('[', ']');
    private static double Num(XElement e, string name) => double.TryParse((string?)e.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
}