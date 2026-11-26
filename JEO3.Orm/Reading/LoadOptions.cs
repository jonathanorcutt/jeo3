namespace JEO3.Orm
{
    [Flags]
    public enum OrmTraversal
    {
        Parents = 1,   // follow reference navigations (child -> parent, [JeoParent])
        Children = 2,  // follow collection navigations (parent -> children)
        All = Parents | Children
    }

    public sealed class LoadOptions
    {
        // 0 = just the requested entities, 1 = plus their direct relations, and so on
        public int MaxDepth { get; init; } = 1;
        public OrmTraversal Traversal { get; init; } = OrmTraversal.All;
        // Optional per-relation filter, called as (relation, direction being followed)
        public Func<RelationMetadata, OrmTraversal, bool>? Include { get; init; }
        // Safety net: a few levels in both directions can reach most of the database
        public int MaxEntities { get; init; } = 100_000;

        public static LoadOptions Depth(int maxDepth, OrmTraversal traversal = OrmTraversal.All) => new() { MaxDepth = maxDepth, Traversal = traversal };

        // Follow only relations reached through these navigation property names
        public static LoadOptions Only(int maxDepth, params string[] navigationProperties)
        {
            var names = new HashSet<string>(navigationProperties, StringComparer.Ordinal);
            return new() { MaxDepth = maxDepth, Include = (r, dir) => names.Contains((dir == OrmTraversal.Parents ? r.ParentProperty?.Name : r.ChildrenProperty?.Name) ?? string.Empty) };
        }

        internal bool Allows(RelationMetadata relation, OrmTraversal direction) => Traversal.HasFlag(direction) && (Include?.Invoke(relation, direction) ?? true);
    }

    public sealed class OrmOptions
    {
        // Replaces the schema in every generated statement (same idea as EntityDescriptor.DefaultSchemaOverride, but per reader instead of static)
        public string? SchemaOverride { get; init; }
        // Defaults to the dialect matching provider.Connection.ProviderType
        public SqlDialect? Dialect { get; init; }
    }
}
