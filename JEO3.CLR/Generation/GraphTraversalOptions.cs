using JEO3.Generation;
using JEO3.Generation.Models;

namespace JEO3.Clr
{
    public sealed class GraphTraversalOptions
    {
        public int LevelsUp { get; set; } = 12;
        public int LevelsDown { get; set; } = 12;
        public bool EnableWideNetExtended { get; set; } = true;
        public bool PreventRootTypeRecursion { get; set; } = true;
        public bool IgnoreNullableReferences { get; set; } = false;
        public bool StopOnCycles { get; set; } = true;
        public bool IgnoreNullableForeignKeys { get; set; } = true;
        public bool IgnoreTablesWithZeroRows { get; set; } = false;
        public bool StrictIndexMatchingOnly { get; set; } = true;
        public bool BiasSmallerTableScans
        {
            get => StrictIndexMatchingOnly ? false : field;
            set;
        } = true;
        public bool EnforceStrictCyclePath
        {
            get => StrictIndexMatchingOnly ? true : field;
            set;
        } = true;
        public bool EnforceStrictLeafCollapse
        {
            get => StrictIndexMatchingOnly ? true : field;
            set;
        } = true;

        public void EnforceStrictness()
        {
            if (StrictIndexMatchingOnly)
            {
                BiasSmallerTableScans = false;
                EnforceStrictCyclePath = true;
                EnforceStrictLeafCollapse = true;
            }
        }
        public HashSet<string> ExcludedRelationKeys { get; } = new(StringComparer.OrdinalIgnoreCase);

        private GraphExecutionPlanStrategy _ExecutionPlanStrategy;
        public GraphExecutionPlanStrategy ExecutionPlanStrategy
        {
            get
            {
                return _ExecutionPlanStrategy;
            }
            set
            {
                _ExecutionPlanStrategy = value;
            }
        }

        public static GraphTraversalOptions Convert(QueryGenerationOptions? options)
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
