namespace JEO3.Clr
{
    public enum GraphObjectType
    {
        Unknown = 0,
        Type,
        Property,
        Method
    }
    public enum GraphRelationType
    {
        Unknown = 0,
        Reference
    }
    public enum GraphTraversalDirection
    {
        Root,
        Up,
        Down
    }
    public enum GraphDiscoveryMode
    {
        WideNetExtended
    }

    [Flags]
    public enum RelationTraversalMode
    {
        ChildrenOnly = 1,                  // Follows ICollection<T> (Downstream blast radius)
        ParentsOnly = 2,                   // Follows [JeoParent] (Upstream dependencies)
        All = ChildrenOnly | ParentsOnly   // Full connected component (67 nodes)
    }
}
