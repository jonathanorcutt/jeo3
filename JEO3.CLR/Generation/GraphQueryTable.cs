namespace JEO3.Clr
{
    public class GraphQueryTable
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string TypeOID => Type?.OID ?? string.Empty;
        public string RelationshipOID => Relationship?.OID ?? string.Empty;
        public required IGraphType Type { get; init; }
        public GraphQueryTable? Parent { get; init; }
        public IGraphRelation? Relationship { get; init; }
        public GraphTraversalDirection Direction { get; init; }
        public int Depth { get; init; }
        public bool IsReferenceLeaf { get; init; }
    }
}
