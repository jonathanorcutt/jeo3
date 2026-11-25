namespace JEO3.Clr
{
    public interface IGraphType : IGraphObject
    {
        IReadOnlyList<IGraphProperty> Properties { get; }
        IReadOnlyList<IGraphRelation> Relations { get; }
        IReadOnlyList<IGraphRelation> ChildRelations { get; }
        IReadOnlyList<IGraphRelation> ParentRelations { get; }
        // Extra
        IReadOnlyList<IGraphMethod> Methods { get; }
    }
}
