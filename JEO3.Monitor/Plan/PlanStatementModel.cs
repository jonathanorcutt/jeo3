namespace JEO3.Monitor
{
    public sealed class PlanStatementModel
    {
        public string StatementText { get; init; } = "";
        public string StatementType { get; init; } = "";
        public double StatementCost { get; init; }
        public string? EarlyAbortReason { get; init; }
        public int NodeCount { get; init; }
        public PlanNode? Root { get; init; }
    }
}
