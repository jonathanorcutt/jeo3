namespace JEO3.Schema
{
    public interface ISchema : IObject
    {
        short CompatibilityLevel { get; }
        bool? IsReadSnapshotCommitted { get; }
        IReadOnlyList<ITable> Tables { get; }
        IReadOnlyList<IView> Views { get; }
        IReadOnlyList<IProcedure> Procedures { get; }
        IReadOnlyList<IFunction> Functions { get; }
    }
}
