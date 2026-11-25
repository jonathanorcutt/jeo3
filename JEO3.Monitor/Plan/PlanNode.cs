namespace JEO3.Monitor
{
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
}
