namespace JEO3.Clr
{
    public class IGraphQueryTable
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string? TypeOID => Type?.OID ?? string.Empty;
        public IGraphType Type { get; init; }
        public IGraphQueryTable? Parent { get; init; }
        public IGraphRelation? Relationship { get; init; }
        public GraphTraversalDirection Direction { get; init; }
        public int Depth { get; init; }
        public bool IsReferenceLeaf { get; init; }
    }
}
