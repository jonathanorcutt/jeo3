using JEO3.Contracts;

namespace JEO3.Generation.Models
{
    public sealed class QueryGenerationResult
    {
        #region Properties

        public Guid Id => Guid.NewGuid();
        public GenerationMethod Strategy { get; private init; }
        public string StrategyLabel => Strategy switch
        {
            GenerationMethod.FullGraph => "Full Graph",
            GenerationMethod.UpThenDown => "Up Then Down",
            GenerationMethod.RootSplit => "Root Split",
            GenerationMethod.Backtracking => "Backtracking",
            GenerationMethod.JEO3 => "JEO3",
            GenerationMethod.ExtendedDiscovery => "Extended Discovery",
            GenerationMethod.PlanDrivenExecution => "JEO3 Metric",
            _ => "Constrained Recursive Normalization"
        };
        public string MatrixEvaluationLabel
        {
            get
            {
                return $"{StrategyLabel} ({Metrics?.JoinCount ?? 0} Joins)";
            }
        }

        public string GeneratedQuery { get; init; } = string.Empty;

        public QueryGenerationResultMetric Metrics { get; init; } = new(0, 0, 0, false, 0, new());
        public SchemaCoverageMetrics Coverage { get; set; } = new();
        public IQueryTracker Tracker { get; init; }

        #endregion

        #region Initialization
        public QueryGenerationResult() { }

        public QueryGenerationResult(
            string generatedQuery,
            QueryGenerationResultMetric metrics,
            IQueryTracker tracker,
            GenerationMethod method)
        {
            GeneratedQuery = generatedQuery;
            Metrics = metrics;
            Tracker = tracker;
            Strategy = method;
        }

        #endregion
    }
}