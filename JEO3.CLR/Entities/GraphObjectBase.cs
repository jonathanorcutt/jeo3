namespace JEO3.Clr
{
    public abstract class GraphObjectBase : IGraphObject
    {
        public int? Ordinal { get; init; }
        public string? OID { get; init; }
        public required string Name { get; init; }
        public Type? ClrType { get; init; }
        public string? Type { get; init; }
        public string? Namespace { get; init; }
        public string? Assembly { get; init; }
        public GraphObjectType ObjectType { get; init; }
    }
}
