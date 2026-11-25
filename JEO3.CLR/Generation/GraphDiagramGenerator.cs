namespace JEO3.Clr
{
    public sealed class GraphDiagramGenerator
    {
        public GraphQueryTracker Generate(IGraphType root) => Generate(root, new GraphTraversalOptions());
        public GraphQueryTracker Generate(IGraphType root, GraphTraversalOptions options)
        {
            options.EnforceStrictness();
            var strategy = options.ExecutionPlanStrategy == null ? GraphStrategyCatalog.ExtendedDiscoveryCompression(options) : options.ExecutionPlanStrategy;
            var tracker = new GraphQueryTracker(root, options);
            var sharedBranchPath = new HashSet<string>();

            TraverseWide(tracker.Root, options.LevelsUp, sharedBranchPath, tracker, GraphTraversalDirection.Up);

            if (strategy.DiscoveryMode == GraphDiscoveryMode.WideNetExtended && options.EnableWideNetExtended)
            {
                var upstreamNodes = tracker.Nodes.ToList();
                foreach (var upstreamNode in upstreamNodes)
                {
                    sharedBranchPath.Clear();
                    TraverseWide(upstreamNode, options.LevelsDown, sharedBranchPath, tracker, GraphTraversalDirection.Down);
                }
            }

            strategy.PostTraversalCompression?.Invoke(tracker);

            return tracker;
        }

        private void TraverseWide(GraphQueryTable current, int depthRemaining, HashSet<string> sharedBranchPath, GraphQueryTracker tracker, GraphTraversalDirection direction)
        {
            if (tracker.CheckMaxDepthReached(depthRemaining))
            {
                return;
            }

            bool movingToChild = direction == GraphTraversalDirection.Down;
            var rawRelationships = direction == GraphTraversalDirection.Up
                ? current.Type.ParentRelations
                : current.Type.ChildRelations;

            var relationships = rawRelationships
                .Where(rel => tracker.IsPathAllowed(rel, movingToChild))
                .OrderBy(rel => rel.Ordinal)
                .ToList();

            foreach (var rel in relationships)
            {
                if (tracker.CheckStopTraversal(sharedBranchPath, rel))
                    continue;

                string? targetTypeOid = movingToChild ? rel.ReferencedTypeOID : rel.ParentTypeOID;
                bool isDuplicateLane = false;
                var lineageCheck = current;
                while (lineageCheck != null)
                {
                    if (lineageCheck.TypeOID == targetTypeOid)
                    {
                        isDuplicateLane = true;
                        break;
                    }
                    lineageCheck = lineageCheck.Parent;
                }

                var node = tracker.TryAddVisit(current, rel, direction);
                if (node == null)
                    continue;

                if (isDuplicateLane)
                    continue;

                if (movingToChild)
                {
                    AddReferenceLeaves(node, tracker);
                }

                sharedBranchPath.Add(rel.UniqueName);
                try
                {
                    TraverseWide(node, depthRemaining - 1, sharedBranchPath, tracker, direction);
                }
                finally
                {
                    sharedBranchPath.Remove(rel.UniqueName);
                }
            }
        }

        private void AddReferenceLeaves(GraphQueryTable node, GraphQueryTracker tracker)
        {
            var cameFromRelationOid = node.Relationship?.OID;

            var parentRelations = node.Type.ParentRelations
                .Where(rel => rel.OID != cameFromRelationOid)
                .Where(rel => tracker.IsPathAllowed(rel, movingToChild: false))
                .ToList();

            foreach (var rel in parentRelations)
            {
                tracker.TryAddReferenceLeaf(node, rel, GraphTraversalDirection.Up);
            }
        }
    }
}
