namespace JEO3.Clr
{
    public class GraphRelation : GraphObjectBase, IGraphRelation
    {
        public required string UniqueName { get; init; }
        public string KeyName => UniqueName;
        public GraphRelationType RelationType { get; init; } = GraphRelationType.Reference;

        public string? ParentTypeOID { get; init; }
        public string? ReferencedTypeOID { get; init; }
        public bool IsNullable { get; init; }

        public IGraphProperty? ParentProperty { get; init; }
        public IGraphType? ParentType { get; init; }
        public IGraphType? ReferencedType { get; init; }
    }
}
