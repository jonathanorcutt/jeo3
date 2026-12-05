using System.Diagnostics;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Generation.Models;
using JEO3.Schema;

namespace JEO3.Generation
{
    public sealed class QueryTracker : IQueryTracker
    {
        #region Properties

        // DO NOT INCREASE ABOVE 3000!!!!!
        private const int MAX_NODE_LIMIT = 2500;
        private const bool DEBUG = true;

        public IQueryTable Root { get; }
        public List<IQueryTable> Nodes { get; } = [];

        // Events Halting Traversal
        public List<TraversalEvent> Events { get; } = [];
        // Options
        public QueryGenerationOptions Options { get; init; }
        //Aliasing
        private TableAliasGenerator _aliasGenerator { get; init; }
        // Informational Only
        private HashSet<int> VisitedRelations { get; } = [];

        #endregion

        #region Initialization

        public QueryTracker(ITable rootTable, QueryGenerationOptions options)
        {
            Options = options;
            _aliasGenerator = new TableAliasGenerator();

            var root = new QueryTable()
            {
                Depth = 0,
                Direction = TraversalDirection.Root,
                Table = rootTable,
                Alias = _aliasGenerator.Next(rootTable.SchemaName, rootTable.Name)
            };

            Root = root;
            Nodes.Add(root);
        }

        #endregion

        #region Event Checks

        internal QueryTable TryAddVisit(IQueryTable node, IRelation relation, TraversalDirection direction, bool enforceGlobalDedup)
        {
            var isSelfNullable = relation.IsNullable;
            var parentRequiresLeft = node.RequiresLeftJoin;

            var schema = direction == TraversalDirection.Up ? relation.ParentTable.SchemaName : relation.ReferencingTable.SchemaName;
            var name = direction == TraversalDirection.Up ? relation.ParentTable.Name : relation.ReferencingTable.Name;

            var newNode = new QueryTable()
            {
                Table = (direction == TraversalDirection.Up ? relation.ParentTable : relation.ReferencingTable) ?? new Table(),
                Parent = node,
                Relationship = relation,
                Direction = direction,
                Depth = node.Depth + 1,
                RequiresLeftJoin = parentRequiresLeft || isSelfNullable,
                Alias = _aliasGenerator.Next(schema, name)
            };

            Nodes.Add(newNode);
            VisitedRelations.Add(relation.ObjectId.GetValueOrDefault());

            return newNode;
        }

        internal bool CheckMaxDepthReached(IQueryTable current, TraversalDirection direction, int levelsRemaining)
        {
            if (levelsRemaining <= 0)
            {
                var evnt = new TraversalEvent(current.Parent?.TableObjectId ?? 0, current.TableObjectId, current.RelationshipObjectId, TraversalStopReason.MaxDepth, direction, current.Depth);
                Events.Add(evnt);
                return true;
            }

            // HARD LIMIT: Prevent runaway graph explosion by limiting the number of nodes tracked
            if (Nodes.Count > MAX_NODE_LIMIT)
            {
                var evnt = new TraversalEvent(current.Parent?.TableObjectId ?? 0, current.TableObjectId, current.RelationshipObjectId, TraversalStopReason.MaxDepth, direction, current.Depth);
                Events.Add(evnt);
                // Debugging Ceiling
                if (DEBUG && Nodes.Count % 200 == 0) { Trace.WriteLine($"Ceiling reached: Stopping traversal to prevent graph explosion. {Nodes.Count}"); }
                return true;
            }
            return false;
        }

        internal bool CheckStopTraversal(HashSet<string> sharedBranchPath, IQueryTable current, IRelation relationship, TraversalDirection direction)
        {
            var targetTable = direction == TraversalDirection.Up
                ? relationship.ParentTable
                : relationship.ReferencingTable;

            var exclusionReason = IsRelationExcluded(relationship);

            if (exclusionReason != TraversalStopReason.None)
            {
                var evnt = new TraversalEvent(
                    current.TableObjectId,
                    targetTable?.ObjectId ?? 0,
                    relationship.ObjectId ?? 0,
                    exclusionReason,
                    direction,
                    current.Depth
                );
                Events.Add(evnt);
                return true;
            }

            // Read-only cycle validation against our current line-of-sight path
            if (sharedBranchPath.Contains(relationship.KeyName))
            {
                var evnt = new TraversalEvent(
                    (int)current.Table.ObjectId,
                    targetTable?.ObjectId ?? 0,
                    relationship.ObjectId.GetValueOrDefault(),
                    TraversalStopReason.CycleDetected,
                    direction,
                    current.Depth
                );
                Events.Add(evnt);
                return true;
            }

            return false;
        }


        // SLOW
        // NEW: sibling to TryAddVisit, not a replacement. Adds a node that is meant to
        // terminate immediately - the caller never recurses into what this returns.
        // Used by DiagramDrivenGraphGenerator to surface one-hop parent lookups off
        // down-pass nodes (e.g. the lookup table a junction table points at) without
        // opening full bidirectional recursion. Deliberately skips VisitedRelations /
        // dedup bookkeeping since these nodes are diagram-only and are never walked
        // into or joined in generated SQL text.
        internal QueryTable TryAddReferenceLeaf(IQueryTable node, IRelation relation, TraversalDirection direction)
        {
            var schema = direction == TraversalDirection.Up ? relation.ParentTable.SchemaName : relation.ReferencingTable.SchemaName;
            var name = direction == TraversalDirection.Up ? relation.ParentTable.Name : relation.ReferencingTable.Name;

            var newNode = new QueryTable()
            {
                Table = (direction == TraversalDirection.Up ? relation.ParentTable : relation.ReferencingTable) ?? new Table(),
                Parent = node,
                Relationship = relation,
                Direction = direction,
                Depth = node.Depth + 1,
                RequiresLeftJoin = node.RequiresLeftJoin || relation.IsNullable,
                Alias = _aliasGenerator.Next(schema, name),
                IsReferenceLeaf = true
            };

            Nodes.Add(newNode);
            return newNode;
        }

        // MORE ACCURATE
        //internal QueryTable? TryAddReferenceLeaf(QueryTable node, IRelation relation, TraversalDirection direction)
        //{
        //    var targetId = direction == TraversalDirection.Up ? relation.ParentTable?.ObjectId : relation.ReferencingTable?.ObjectId;

        //    if (targetId == null) return null;

        //    // FIX: Scope the check to the current lineage line-of-sight instead of globally killing the node
        //    var lineageCheck = node;
        //    while (lineageCheck != null)
        //    {
        //        if (lineageCheck.TableObjectId == targetId)
        //        {
        //            return null; // Truly a cycle within this specific branch context
        //        }
        //        lineageCheck = lineageCheck.Parent;
        //    }

        //    var newNode = new QueryTable()
        //    {
        //        Table = (direction == TraversalDirection.Up ? relation.ParentTable : relation.ReferencingTable) ?? new Table(),
        //        Parent = node,
        //        Relationship = relation,
        //        Direction = direction,
        //        Depth = node.Depth + 1,
        //        RequiresLeftJoin = node.RequiresLeftJoin || relation.IsNullable,
        //        Alias = _aliasGenerator.Next(direction == TraversalDirection.Up ? relation.ParentTable.Name : relation.ReferencingTable.Name),
        //        IsReferenceLeaf = true
        //    };

        //    Nodes.Add(newNode);
        //    return newNode;
        //}
        #endregion

        #region Traversal Checks

        internal TraversalStopReason IsRelationExcluded(IRelation relation)
        {
            var uqColNames = relation.ColumnPairs.Select(v => v.ParentColumnName).Concat(relation.ColumnPairs.Select(v => v.ReferencingColumnName)).Distinct().ToList();
            // Look inside the options block to see if this specific relation is marked IsDisabled
            bool isBlacklisted = Options.Traversal.RelationConstraints.Any(c => c.KeyName == relation.KeyName && c.IsDisabled)
                || (Options.Traversal.OmitFromSelectsList.Count > 0 && Options.Traversal.OmitFromSelectsList.Any(c => uqColNames.Contains(c)));
            return isBlacklisted
                ? TraversalStopReason.RelationExcludedOmitted
                : (relation.IsNullable && Options.Traversal.IgnoreNullableForeignKeys)
                ? TraversalStopReason.RelationExcludedNullableKey : TraversalStopReason.None;
        }

        internal bool IsPathAllowed(IRelation relation, bool movingToChild)
        {
            // A. Re-use existing firewall blacklist/nullable key filtering
            if (IsRelationExcluded(relation) != TraversalStopReason.None)
            {
                return false;
            }

            var targetTable = movingToChild ? relation.ReferencingTable : relation.ParentTable;

            // Check PreventRootTypeRecursion: If we're moving to a child and the target table is the same as the root table, we should prevent recursion.
            if (Options.Traversal.PreventRootTypeRecursion && movingToChild && targetTable.ObjectId == Root.Table.ObjectId)
            {
                return false;
            }

            // Check IgnoreTablesWithZeroRows: If the target table has zero rows and the option is set, we should ignore this path.
            return (targetTable?.Rows) != 0 || !Options.Traversal.IgnoreTablesWithZeroRows;
        }

        #endregion
    }
}
