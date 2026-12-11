using JEO3.Clr;
using JEO3.Core;
using JEO3.Generation;
using JEO3.Generation.Models;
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
    }
}
