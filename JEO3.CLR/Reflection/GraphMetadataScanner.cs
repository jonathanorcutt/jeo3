using System.Collections;
using System.Reflection;

namespace JEO3.Clr
{
    /// <summary>
    /// Reflection-based scanner that builds a CLR object graph (<see cref="GraphType"/>s,
    /// properties, methods, and inferred relations) from a root type. Used to diagram and
    /// analyze object models — including dynamically emitted assemblies — where database
    /// attributes may be absent, so relation direction is inferred from property shape
    /// (collection vs. reference) rather than attributes.
    /// </summary>
    public sealed class GraphMetadataScanner
    {
        private readonly Dictionary<Type, GraphType> _discoveredTypes = new();
        private readonly List<(GraphType DeclaringType, GraphProperty Prop, Type TargetClrType, bool IsNullable, bool IsCollection)> _pendingRelations = new();
        private readonly NullabilityInfoContext _nullability = new();
        private int _nextTypeOrdinal = 1;

        /// <summary>
        /// Scans <paramref name="rootType"/> and all reachable CLR types, returning the discovered
        /// <see cref="IGraphType"/>s with relations wired between them.
        /// </summary>
        /// <param name="rootType">The type to start discovery from</param>
        /// <param name="traversalMode">Whether to follow child (collection) and/or parent (reference) navigations</param>
        /// <param name="maxDepth">Maximum navigation depth from the root</param>
        public IReadOnlyList<IGraphType> ScanRootType(Type rootType, RelationTraversalMode traversalMode = RelationTraversalMode.All, int maxDepth = int.MaxValue)
        {
            _discoveredTypes.Clear();
            _pendingRelations.Clear();
            _nextTypeOrdinal = 1;

            DiscoverTypes(rootType, traversalMode, maxDepth);
            BuildRelations();

            return _discoveredTypes.Values.ToList();
        }

        // Breadth-first so every type is expanded at its shallowest depth. Relation direction comes from the shape of the property
        // (collection = declaring type is the parent, single reference = target is the parent), not from attributes, because
        // types emitted into DynamicAsm may not carry [JeoParent].
        private void DiscoverTypes(Type rootType, RelationTraversalMode traversalMode, int maxDepth)
        {
            bool wantChildren = traversalMode == RelationTraversalMode.All || traversalMode.HasFlag(RelationTraversalMode.ChildrenOnly);
            bool wantParents = traversalMode == RelationTraversalMode.All || traversalMode.HasFlag(RelationTraversalMode.ParentsOnly);
            var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            var queue = new Queue<(Type Clr, int Depth)>();

            var root = RegisterType(rootType);
            if (root == null) return;
            queue.Enqueue((root, 0));

            while (queue.Count > 0)
            {
                var (clrType, depth) = queue.Dequeue();
                var graphType = _discoveredTypes[clrType];
                string typeOid = graphType.OID;
                int memberOrdinal = 1;

                foreach (var prop in clrType.GetProperties(flags))
                {
                    int propOrdinal = memberOrdinal++;
                    var graphProp = new GraphProperty
                    {
                        Ordinal = propOrdinal,
                        OID = $"{typeOid}.{propOrdinal}",
                        Name = prop.Name,
                        Type = prop.PropertyType.Name,
                        ClrType = prop.PropertyType,
                        Namespace = clrType.Namespace,
                        Assembly = clrType.Assembly.GetName().Name,
                        ObjectType = GraphObjectType.Property
                    };

                    graphType.PropertyList.Add(graphProp);

                    var (targetType, isNullable, isCollection) = UnwrapTargetType(prop);
                    if (IsLeafOrSystemType(targetType)) continue;
                    if (isCollection ? !wantChildren : !wantParents) continue;
                    if (depth >= maxDepth) continue;

                    _pendingRelations.Add((graphType, graphProp, targetType, isNullable, isCollection));

                    var discovered = RegisterType(targetType);
                    if (discovered != null) queue.Enqueue((discovered, depth + 1));
                }

                foreach (var method in clrType.GetMethods(flags).Where(m => !m.IsSpecialName))
                {
                    int methodOrdinal = memberOrdinal++;
                    graphType.MethodList.Add(new GraphMethod
                    {
                        Ordinal = methodOrdinal,
                        OID = $"{typeOid}.{methodOrdinal}",
                        Name = method.Name,
                        Type = method.ReturnType.Name,
                        ClrType = method.ReturnType,
                        Namespace = clrType.Namespace,
                        Assembly = clrType.Assembly.GetName().Name,
                        ObjectType = GraphObjectType.Method
                    });
                }
            }
        }

        // Returns the normalized CLR type if newly registered, otherwise null (leaf/system type or already known)
        private Type? RegisterType(Type type)
        {
            var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
            if (IsLeafOrSystemType(underlyingType) || _discoveredTypes.ContainsKey(underlyingType)) return null;

            int typeOrdinal = _nextTypeOrdinal++;
            _discoveredTypes[underlyingType] = new GraphType
            {
                Ordinal = typeOrdinal,
                OID = typeOrdinal.ToString(),
                Name = underlyingType.Name,
                Type = underlyingType.FullName,
                ClrType = underlyingType,
                Namespace = underlyingType.Namespace,
                Assembly = underlyingType.Assembly.GetName().Name,
                ObjectType = GraphObjectType.Type
            };

            return underlyingType;
        }

        private void BuildRelations()
        {
            // Each FK is visible twice: as a reference on the child (SalesOrderDetail.SalesOrderHeader) and as a collection on the parent
            // (SalesOrderHeader.SalesOrderDetails). References are processed first and a collection is dropped while the parent/child pair
            // still has an unmatched reference, so two FKs between the same types (BillTo/ShipTo) still produce two edges.
            var referenceCounts = new Dictionary<(string ParentOid, string ChildOid), int>();
            var collectionCounts = new Dictionary<(string ParentOid, string ChildOid), int>();

            foreach (var (declaringType, prop, targetClrType, isNullable, isCollection) in _pendingRelations.OrderBy(r => r.IsCollection))
            {
                if (!_discoveredTypes.TryGetValue(targetClrType, out var targetType)) continue;

                var actualParent = isCollection ? declaringType : targetType;
                var actualChild = isCollection ? targetType : declaringType;
                var pair = (actualParent.OID, actualChild.OID);

                if (!isCollection)
                {
                    referenceCounts[pair] = referenceCounts.GetValueOrDefault(pair) + 1;
                }
                else
                {
                    int seen = collectionCounts.GetValueOrDefault(pair) + 1;
                    collectionCounts[pair] = seen;
                    if (seen <= referenceCounts.GetValueOrDefault(pair)) continue;
                }

                var relation = new GraphRelation
                {
                    Ordinal = prop.Ordinal,
                    OID = prop.OID,
                    Name = prop.Name,
                    UniqueName = $"{actualParent.Name}_{prop.Name}_{actualChild.Name}",
                    Type = actualChild.Name,
                    ClrType = actualChild.ClrType,
                    Namespace = declaringType.Namespace,
                    Assembly = declaringType.Assembly,
                    ObjectType = GraphObjectType.Property,
                    RelationType = GraphRelationType.Reference,
                    ParentTypeOID = actualParent.OID,
                    ReferencedTypeOID = actualChild.OID,
                    IsNullable = isNullable,
                    ParentProperty = prop,
                    ParentType = actualParent,
                    ReferencedType = actualChild
                };

                actualParent.RelationList.Add(relation);
                if (actualParent != actualChild) actualChild.RelationList.Add(relation);
            }
        }

        private (Type TargetType, bool IsNullable, bool IsCollection) UnwrapTargetType(PropertyInfo prop)
        {
            var propType = prop.PropertyType;
            var nullableUnderlying = Nullable.GetUnderlyingType(propType);
            bool isNullable = nullableUnderlying != null || IsNullableReference(prop);
            var target = nullableUnderlying ?? propType;
            bool isCollection = false;

            if (target != typeof(string) && target != typeof(byte[]) && typeof(IEnumerable).IsAssignableFrom(target))
            {
                isCollection = true;
                if (target.IsArray) target = target.GetElementType() ?? target;
                else if (target.IsGenericType) target = target.GetGenericArguments().Last();
            }

            return (Nullable.GetUnderlyingType(target) ?? target, isNullable, isCollection);
        }

        private static bool IsLeafOrSystemType(Type type)
        {
            if (type == null || type.IsPrimitive || type.IsEnum || type.IsGenericParameter) return true;
            if (type == typeof(string) || type == typeof(DateTime) || type == typeof(decimal) || type == typeof(Guid) || type == typeof(TimeSpan) || type == typeof(byte[])) return true;
            var ns = type.Namespace;
            return ns == "System" || ns == "Microsoft" || ns?.StartsWith("System.") == true || ns?.StartsWith("Microsoft.") == true;
        }

        private bool IsNullableReference(PropertyInfo prop) => _nullability.Create(prop).ReadState == NullabilityState.Nullable;
    }
}
