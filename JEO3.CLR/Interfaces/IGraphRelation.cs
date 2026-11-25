namespace JEO3.Clr
{
    public interface IGraphRelation : IGraphObject
    {
        string UniqueName { get; }
        GraphRelationType RelationType { get; }
        string? ParentTypeOID { get; }
        string? ReferencedTypeOID { get; }
        bool IsNullable { get; }
        IGraphProperty? ParentProperty { get; }
        IGraphType? ParentType { get; }
        IGraphType? ReferencedType { get; }
    }
}
