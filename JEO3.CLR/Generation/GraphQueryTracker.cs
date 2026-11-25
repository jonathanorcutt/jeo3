using System.Diagnostics;

namespace JEO3.Clr
{
    public sealed class GraphQueryTracker
    {
        // DO NOT INCREASE ABOVE 3000!!!!!
        private const int MAX_NODE_LIMIT = 2500;
        private const bool DEBUG = true;
        public GraphQueryTable Root { get; }
        public List<GraphQueryTable> Nodes { get; } = [];
        public GraphTraversalOptions Options { get; }

        // Informational Only (tracks visited relation OIDs)
        private HashSet<string> VisitedRelations { get; } = new(StringComparer.OrdinalIgnoreCase);
        public GraphQueryTracker(IGraphType rootType, GraphTraversalOptions options)
        {
            Options = options;
            var root = new GraphQueryTable
            {
                Depth = 0,
                Direction = GraphTraversalDirection.Root,
                Type = rootType
            };
            Root = root;
            Nodes.Add(root);
        }

        internal GraphQueryTable TryAddVisit(GraphQueryTable node, IGraphRelation relation, GraphTraversalDirection direction)
        {
            var targetType = direction == GraphTraversalDirection.Up ? relation.ParentType : relation.ReferencedType;

            var newNode = new GraphQueryTable
            {
                Type = targetType!,
                Parent = node,
                Relationship = relation,
                Direction = direction,
                Depth = node.Depth + 1,
                IsReferenceLeaf = false
            };

            Nodes.Add(newNode);
            if (!string.IsNullOrEmpty(relation.OID))
            {
                VisitedRelations.Add(relation.OID);
            }

            return newNode;
        }

        internal bool CheckMaxDepthReached(int levelsRemaining)
        {
            if (levelsRemaining <= 0)
            {
                return true;
            }

            if (Nodes.Count > MAX_NODE_LIMIT)
            {
                if (DEBUG && Nodes.Count % 200 == 0)
                {
                    Trace.WriteLine($"Ceiling reached: Stopping traversal to prevent graph explosion. {Nodes.Count}");
                }
                return true;
            }

            return false;
        }

        internal bool CheckStopTraversal(HashSet<string> sharedBranchPath, IGraphRelation relationship)
        {
            if (IsRelationExcluded(relationship))
            {
                return true;
            }

            if (sharedBranchPath.Contains(relationship.UniqueName))
            {
                return true;
            }

            return false;
        }

        internal GraphQueryTable? TryAddReferenceLeaf(GraphQueryTable node, IGraphRelation relation, GraphTraversalDirection direction)
        {
            var targetType = direction == GraphTraversalDirection.Up
                ? relation.ParentType
                : relation.ReferencedType;

            if (targetType == null || string.IsNullOrEmpty(targetType.OID))
                return null;

            var lineageCheck = node;
            while (lineageCheck != null)
            {
                if (lineageCheck.TypeOID == targetType.OID)
                {
                    return null;
                }
                lineageCheck = lineageCheck.Parent;
            }

            var newNode = new GraphQueryTable
            {
                Type = targetType,
                Parent = node,
                Relationship = relation,
                Direction = direction,
                Depth = node.Depth + 1,
                IsReferenceLeaf = true
            };

            Nodes.Add(newNode);
            return newNode;
        }

        internal bool IsRelationExcluded(IGraphRelation relation)
        {
            if (Options.ExcludedRelationKeys.Contains(relation.UniqueName))
                return true;

            if (relation.IsNullable && Options.IgnoreNullableReferences)
                return true;

            return false;
        }

        internal bool IsPathAllowed(IGraphRelation relation, bool movingToChild)
        {
            if (IsRelationExcluded(relation))
                return false;

            var targetType = movingToChild ? relation.ReferencedType : relation.ParentType;
            if (targetType == null)
                return false;

            if (Options.PreventRootTypeRecursion && movingToChild && targetType.OID == Root.TypeOID)
            {
                return false;
            }

            return true;
        }
    }
}
