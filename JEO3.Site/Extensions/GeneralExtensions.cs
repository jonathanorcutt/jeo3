using JEO3.Clr;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Monitor;
using JEO3.Schema;
using JEO3.Site.Dashboard;

namespace JEO3.Site.Extensions
{
    internal static class GeneralExtensions
    {
        internal static QueryGenerationOptions ToGenerationOptions(this WSDiagramSettingsState settings)
            => settings.ToGenerationOptions(new List<GraphRelationConstraint>(), GenerationMethod.PlanDrivenExecution);
        internal static QueryGenerationOptions ToGenerationOptions(this WSDiagramSettingsState settings, List<GraphRelationConstraint> activeConstraints, GenerationMethod method = GenerationMethod.PlanDrivenExecution)
        {
            var options = new QueryGenerationOptions(
                strategy: method,
             enableGraphGeneration: settings.FlagAutoGenerateQueries,
             routingMode: ExecutionRoutingMode.EnforceSelectedUiSettings, // Every engine call is direct now
             retrieval: new ProjectionSettings(settings.RootSelectPolicy, settings.JoinSelectPolicy, settings.LeftJoinsOnly, settings.ColumnsPerTableLimit, settings.IncludeCTEs),
             formatting: new FormattingSettings(settings.AdvancedAnnotations, settings.PutTableSelectsSingleLinePerTable, settings.BreadcrumbPaddingRight),
             traversal: new TraversalSettings(
                 levelsUp: settings.LevelsUp,
                 levelsDown: settings.LevelsDown,
                 stopOnCycles: settings.StopOnCycles,
                 ignoreNullableForeignKeys: settings.IgnoreNullableForeignKeys,
                 ignoreTablesWithZeroRows: settings.IgnoreTablesWithZeroRows,
                 preventRootTypeRecursion: settings.PreventRootTypeRecursion,
                 strictIndexMatchingOnly: settings.StrictIndexMatchingOnly,
                 biasSmallerTableScans: settings.BiasSmallerTableScans,
                 enforceStrictCyclePath: settings.EnforceStrictCyclePath,
                 enforceStrictLeafCollapse: settings.EnforceStrictLeafCollapse,
                 enforceStrictDepthLimit: settings.EnforceStrictDepthLimit,
                 omitFromSelectsList: SQLFormattingHelper.GetSqlColumnNameListFromText(settings.ColumnsToOmitFromSelectText),
                 relationConstraints: activeConstraints ?? [] //.Concat(remaining) //.Concat(blindInferredConstraints) INNFERRED RELATIONS INJECTION EXISTS HERE!
                                                              // Commented For Now. Debug Only. Do Not Delete!
             )
         );
            return options;
        }
        internal static QueryGenerationOptions Clone(this QueryGenerationOptions options, GenerationMethod newMethod)
        {
            var newOptions = new QueryGenerationOptions(newMethod, options.EnableGraphGeneration, options.Retrieval.IncludeCTEs, options.RoutingMode, new ProjectionSettings(options.Retrieval.RootSelectPolicy, options.Retrieval.JoinSelectPolicy, options.Retrieval.LeftJoinsOnly, options.Retrieval.ColumnsPerTableLimit, options.Retrieval.IncludeCTEs),
                new FormattingSettings(options.Formatting.AdvancedAnnotations, options.Formatting.SingleLinePerTable, options.Formatting.BreadcrumbPaddingRight),
                new TraversalSettings(options.Traversal.LevelsUp, options.Traversal.LevelsDown, options.Traversal.StopOnCycles, options.Traversal.IgnoreNullableForeignKeys, options.Traversal.IgnoreTablesWithZeroRows, options.Traversal.PreventRootTypeRecursion, options.Traversal.StrictIndexMatchingOnly, options.Traversal.BiasSmallerTableScans, options.Traversal.OmitFromSelectsList, options.Traversal.RelationConstraints));

            return newOptions;
        }
        internal static GraphTraversalOptions Convert(QueryGenerationOptions? options)
        {
            if (options?.Traversal is not { } t)
                return new GraphTraversalOptions();

            var result = new GraphTraversalOptions
            {
                LevelsUp = t.LevelsUp,
                LevelsDown = t.LevelsDown,
                EnableWideNetExtended = options.ExecutionPlan == DiscoveryMode.WideNetExtended,
                PreventRootTypeRecursion = t.PreventRootTypeRecursion,
                StopOnCycles = t.StopOnCycles,
                IgnoreNullableForeignKeys = t.IgnoreNullableForeignKeys,
                IgnoreNullableReferences = t.IgnoreNullableForeignKeys,
                IgnoreTablesWithZeroRows = t.IgnoreTablesWithZeroRows,
                StrictIndexMatchingOnly = t.StrictIndexMatchingOnly,
                BiasSmallerTableScans = t.BiasSmallerTableScans,
                EnforceStrictCyclePath = t.EnforceStrictCyclePath,
                EnforceStrictLeafCollapse = t.EnforceStrictLeafCollapse
            };

            result.EnforceStrictness();
            return result;
        }
        internal static IQueryTracker? Convert(this PlanStatementModel? model, IReadOnlyList<ITable> tables)
        {
            if (model?.Root == null || tables.Count == 0)
                return null;

            // 1. Case-insensitive lookup for "Schema.Table"
            var tableLookup = new Dictionary<string, ITable>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in tables)
            {
                tableLookup[$"{t.SchemaName}.{t.Name}"] = t;
            }

            ITable? ResolveTable(string? target)
            {
                if (string.IsNullOrWhiteSpace(target)) return null;
                var cleaned = target.Replace("[", "").Replace("]", "").Trim();
                return tableLookup.TryGetValue(cleaned, out var found) ? found : null;
            }

            static bool IsRightJoin(PlanNode node) =>
                node.LogicalOp.Contains("Right Outer Join", StringComparison.OrdinalIgnoreCase) ||
                node.LogicalOp.Contains("Right Semi Join", StringComparison.OrdinalIgnoreCase) ||
                node.LogicalOp.Contains("Right Anti Semi Join", StringComparison.OrdinalIgnoreCase);

            static bool IsLeftJoin(PlanNode node) =>
                node.LogicalOp.Contains("Left Outer Join", StringComparison.OrdinalIgnoreCase) ||
                node.LogicalOp.Contains("Left Semi Join", StringComparison.OrdinalIgnoreCase) ||
                node.LogicalOp.Contains("Left Anti Semi Join", StringComparison.OrdinalIgnoreCase);

            // 2. Follow the preserved (driving) branch down to the true root table (e.g. Sales.SalesOrderDetail)
            PlanNode? FindDrivingTableNode(PlanNode node)
            {
                if (ResolveTable(node.Target) != null)
                    return node;

                if (node.Children.Count == 0)
                    return null;

                int drivingIndex = (IsRightJoin(node) && node.Children.Count > 1) ? 1 : 0;

                var primary = FindDrivingTableNode(node.Children[drivingIndex]);
                if (primary != null)
                    return primary;

                for (int i = 0; i < node.Children.Count; i++)
                {
                    if (i == drivingIndex) continue;
                    var fallback = FindDrivingTableNode(node.Children[i]);
                    if (fallback != null) return fallback;
                }

                return null;
            }

            var primaryPlanNode = FindDrivingTableNode(model.Root);
            var rootTable = ResolveTable(primaryPlanNode?.Target);
            if (rootTable == null)
                return null;

            var options = new QueryGenerationOptions(GenerationMethod.JEO3);
            var tracker = new QueryTracker(rootTable, options);

            static IEnumerable<IRelation> FindRelations(ITable a, ITable b)
            {
                var fromA = a.ForeignKeys?.Where(fk => fk.ReferencingTable == b || fk.ParentTable == b) ?? [];
                var fromB = b.ForeignKeys?.Where(fk => fk.ReferencingTable == a || fk.ParentTable == a) ?? [];
                return fromA.Concat(fromB).Distinct();
            }

            // Track (ParentNodeId, RelationshipObjectId, ChildTableObjectId) so Key Lookups collapse
            // while distinct FK paths to the same table (role-playing joins) remain separate nodes
            var addedEdges = new HashSet<(Guid ParentId, int? RelId, int? ChildTableId)>();

            // 3. Traverse the preserved branch FIRST so parent tables are added before dependent tables
            void TraversePlan(PlanNode planNode, IQueryTable fallbackParent, bool inOuterBranch)
            {
                bool rightJoin = IsRightJoin(planNode);
                bool leftJoin = IsLeftJoin(planNode);

                var indices = Enumerable.Range(0, planNode.Children.Count).ToList();
                if (rightJoin && indices.Count > 1)
                {
                    indices.Remove(1);
                    indices.Insert(0, 1);
                }

                foreach (int i in indices)
                {
                    var childPlan = planNode.Children[i];
                    bool childIsOuter = inOuterBranch
                                     || (leftJoin && i > 0)
                                     || (rightJoin && i == 0);

                    var matchedTable = ResolveTable(childPlan.Target);

                    if (ReferenceEquals(childPlan, primaryPlanNode))
                    {
                        TraversePlan(childPlan, fallbackParent, childIsOuter);
                        continue;
                    }

                    if (matchedTable != null)
                    {
                        // Collapse Key Lookup / secondary index access directly on the same parent table
                        if (fallbackParent.Table == matchedTable)
                        {
                            TraversePlan(childPlan, fallbackParent, childIsOuter);
                            continue;
                        }

                        // Prefer attaching to an already-added node that shares a direct FK with matchedTable
                        IQueryTable parentQueryNode = fallbackParent;
                        IRelation? relation = FindRelations(fallbackParent.Table, matchedTable)
                            .FirstOrDefault(r => !addedEdges.Contains((fallbackParent.Id, r.ObjectId, matchedTable.ObjectId)));

                        if (relation == null)
                        {
                            foreach (var candidate in tracker.Nodes.AsEnumerable().Reverse())
                            {
                                var candidateRel = FindRelations(candidate.Table, matchedTable)
                                    .FirstOrDefault(r => !addedEdges.Contains((candidate.Id, r.ObjectId, matchedTable.ObjectId)));

                                if (candidateRel != null)
                                {
                                    parentQueryNode = candidate;
                                    relation = candidateRel;
                                    break;
                                }
                            }
                        }

                        // If this exact FK edge (e.g. Key Lookup on an already-joined table) was already recorded, reuse it
                        int relId = relation?.ObjectId ?? 0;
                        if (!addedEdges.Add((parentQueryNode.Id, relId, matchedTable.ObjectId)))
                        {
                            var existingNode = tracker.Nodes.FirstOrDefault(n =>
                                n.Parent?.Id == parentQueryNode.Id &&
                                n.Table == matchedTable &&
                                n.RelationshipObjectId == relId);

                            TraversePlan(childPlan, existingNode ?? parentQueryNode, childIsOuter);
                            continue;
                        }

                        var direction = relation != null && relation.ParentTable == matchedTable
                            ? TraversalDirection.Down
                            : TraversalDirection.Up;

                        var queryNode = new QueryTable
                        {
                            Table = matchedTable,
                            Parent = parentQueryNode,
                            Relationship = relation,
                            Direction = direction,
                            RequiresLeftJoin = childIsOuter,
                            Depth = parentQueryNode.Depth + 1,
                        };

                        tracker.Nodes.Add(queryNode);
                        TraversePlan(childPlan, queryNode, childIsOuter);
                    }
                    else
                    {
                        TraversePlan(childPlan, fallbackParent, childIsOuter);
                    }
                }
            }

            TraversePlan(model.Root, tracker.Root, inOuterBranch: false);
            return tracker;
        }
    }
}
