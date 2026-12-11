
namespace JEO3.Generation.Hydration
{
    public sealed class HydrationOptions
    {
        public int Seed { get; init; } = 1;
        public int DefaultRows { get; init; } = 25;
        public int BatchSize { get; init; } = 500;
        /// <summary>Per-table row counts keyed by "schema.table" (case-insensitive). Tables not listed get DefaultRows.</summary>
        public IReadOnlyDictionary<string, int> RowCounts { get; init; } = new Dictionary<string, int>();
    }

}
