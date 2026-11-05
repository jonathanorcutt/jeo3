namespace JEO3.Generation.Models
{
    public sealed class ExecutionPlanStrategy
    {
        public required string StrategyName { get; init; }
        public required DiscoveryMode DiscoveryMode { get; init; }
        public EdgeSelectionPolicy EdgePolicy { get; init; } = new();
        public Action<IQueryTracker>? PostTraversalCompression { get; init; }
    }
}
