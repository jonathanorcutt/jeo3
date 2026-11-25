namespace JEO3.Clr
{
    public sealed class GraphExecutionPlanStrategy
    {
        public required string StrategyName { get; init; }
        public required GraphDiscoveryMode DiscoveryMode { get; init; }
        public GraphEdgeSelectionPolicy EdgePolicy { get; init; } = new();
        public Action<GraphQueryTracker>? PostTraversalCompression { get; init; }
    }
}
