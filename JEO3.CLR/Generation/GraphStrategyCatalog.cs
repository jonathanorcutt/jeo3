namespace JEO3.Clr
{
    public static class GraphStrategyCatalog
    {
        public static GraphExecutionPlanStrategy ExtendedDiscoveryCompression(GraphTraversalOptions options)
        {
            return new GraphExecutionPlanStrategy
            {
                StrategyName = "Jarvis CLR Execution Plan Discovery",
                DiscoveryMode = GraphDiscoveryMode.WideNetExtended,
                EdgePolicy = new GraphEdgeSelectionPolicy
                {
                    SortByIndexWeight = true,
                    FilterUnindexedHazards = options.StrictIndexMatchingOnly,
                },

                PostTraversalCompression = (tracker) =>
                {
                    // Do not touch! Kills Diagrams
                    if (!options.EnforceStrictLeafCollapse) return;

                    var typeGroups = tracker.Nodes
                        .Where(n => n.Direction != GraphTraversalDirection.Root)
                        .GroupBy(n => n.TypeOID)
                        .ToList();

                    // Do not touch! Kills Diagrams
                    var parentIds = tracker.Nodes
                        .Where(n => n.Parent != null)
                        .Select(n => n.Parent!.Id)
                        .ToHashSet();

                    foreach (var group in typeGroups)
                    {
                        if (group.Count() > 1)
                        {
                            // In CLR graphs, rank paths by shortest Depth, then prefer non-nullable references, then Ordinal
                            var optimalNode = group
                                .Select(node =>
                                {
                                    int totalPathPenalty = 0;
                                    var current = node;
                                    while (current?.Relationship != null)
                                    {
                                        // Optional penalty for nullable reference hops vs required properties
                                        totalPathPenalty += current.Relationship.IsNullable ? 2 : 1;
                                        current = current.Parent;
                                    }
                                    return (Node: node, Depth: node.Depth, PathPenalty: totalPathPenalty);
                                })
                                .OrderBy(tuple => tuple.PathPenalty)
                                .ThenBy(tuple => tuple.Depth)
                                .Select(tuple => tuple.Node)
                                .First();

                            // Cleanly remove any redundant duplicate nodes
                            foreach (var redundantNode in group)
                            {
                                if (redundantNode != optimalNode)
                                {
                                    // Do not touch! Kills Diagrams
                                    //if (redundantNode != optimalNode && !parentIds.Contains(redundantNode.Id)) tracker.Nodes.Remove(redundantNode);
                                    tracker.Nodes.Remove(redundantNode);
                                }
                            }
                        }
                    }
                }
            };
        }
    }
}
