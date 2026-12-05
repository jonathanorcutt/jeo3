using JEO3.Contracts;

namespace JEO3.Generation.Models
{
    public interface IQueryTracker
    {
        IQueryTable Root { get; }
        List<IQueryTable> Nodes { get; }
        List<TraversalEvent> Events { get; }
        QueryGenerationOptions Options { get; init; }
    }
}