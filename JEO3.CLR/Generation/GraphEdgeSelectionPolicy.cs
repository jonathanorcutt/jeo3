namespace JEO3.Clr
{
    public sealed class GraphEdgeSelectionPolicy
    {
        public bool SortByIndexWeight { get; init; } = true;
        public bool FilterUnindexedHazards { get; init; }
        public bool FilterComputedRelationships { get; init; }
        public bool PreferIdentityKeys { get; init; }
    }
}
