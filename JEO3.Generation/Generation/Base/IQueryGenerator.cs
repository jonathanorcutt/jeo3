using JEO3.Generation.Models;
using JEO3.Schema;


namespace JEO3.Generation
{
    /// <summary>
    /// Strategy contract for query-graph generators. Implementations traverse the foreign-key
    /// relationships reachable from a root <see cref="ITable"/> and produce a
    /// <see cref="QueryGenerationResult"/> describing the discovered join graph.
    /// Concrete strategies include <see cref="JEO3Generator"/>, <see cref="PlanDrivenQueryGenerator"/>,
    /// and <see cref="DiagramDrivenGraphGenerator"/>.
    /// </summary>
    public interface IQueryGenerator
    {
        /// <summary>Generates a query graph from <paramref name="root"/> using default options.</summary>
        QueryGenerationResult Generate(ITable root);

        /// <summary>Generates a query graph from <paramref name="root"/> honoring the supplied traversal/generation options.</summary>
        QueryGenerationResult Generate(ITable root, QueryGenerationOptions options);
    }
}
