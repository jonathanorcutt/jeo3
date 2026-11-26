using System.Reflection;

namespace JEO3.Orm
{
    // One foreign key = one relation. The FK is seen up to twice in the CLR model: as a reference on the child (ParentProperty, [JeoParent]) and as a collection on the parent
    // (ChildrenProperty). Either side may be missing; a missing side just can't be hydrated.
    public sealed class RelationMetadata
    {
        public required string UniqueName { get; init; }
        public required TableMetadata Parent { get; init; }
        public required TableMetadata Child { get; init; }
        public required IReadOnlyList<ColumnMetadata> ParentKeyColumns { get; init; }
        public required IReadOnlyList<ColumnMetadata> ChildKeyColumns { get; init; }
        public PropertyInfo? ParentProperty { get; private set; }
        public PropertyInfo? ChildrenProperty { get; private set; }
        public bool IsNullable => ChildKeyColumns.Any(c => c.IsNullable);
        public bool IsSelfReference => Parent == Child;

        internal Action<object, object?>? ParentSetter { get; private set; }
        internal Func<object, object?>? ParentGetter { get; private set; }
        internal ICollectionAssigner? ChildrenAssigner { get; private set; }

        internal void BindParent(PropertyInfo p)
        {
            if (p.SetMethod == null) throw new InvalidOperationException($"{p.DeclaringType!.Name}.{p.Name} is a reference navigation without a setter.");
            ParentProperty = p; ParentSetter = Accessors.Setter(p); ParentGetter = Accessors.Getter(p);
        }

        internal void BindChildren(PropertyInfo p, Type elementType) { ChildrenProperty = p; ChildrenAssigner = CollectionAssigner.Create(p, elementType); }
        public override string ToString() => UniqueName;
    }

    internal interface ICollectionAssigner { void Assign(object owner, IReadOnlyList<object> items); }

    internal static class CollectionAssigner
    {
        internal static ICollectionAssigner Create(PropertyInfo p, Type elementType) => (ICollectionAssigner)Activator.CreateInstance(typeof(CollectionAssigner<>).MakeGenericType(elementType), p)!;
    }

    internal sealed class CollectionAssigner<E> : ICollectionAssigner
    {
        private readonly PropertyInfo _property;
        private readonly Func<object, object?> _get;
        private readonly Action<object, object?>? _set;
        private readonly Func<IReadOnlyList<object>, object>? _build;

        public CollectionAssigner(PropertyInfo p)
        {
            _property = p; _get = Accessors.Getter(p);
            var pt = p.PropertyType;
            if (p.SetMethod == null)
            {
                // Getter-only collection (initialised by the entity itself): fill what is already there
                if (!typeof(ICollection<E>).IsAssignableFrom(pt)) throw new NotSupportedException($"{p.DeclaringType!.Name}.{p.Name} has no setter and is not an ICollection<{typeof(E).Name}>.");
                return;
            }
            _set = Accessors.Setter(p);
            if (pt.IsArray) _build = items => { var a = new E[items.Count]; for (int i = 0; i < a.Length; i++) a[i] = (E)items[i]; return a; };
            else if (pt.IsAssignableFrom(typeof(List<E>))) _build = items => { var l = new List<E>(items.Count); foreach (var i in items) l.Add((E)i); return l; };
            else if (pt.IsAssignableFrom(typeof(HashSet<E>))) _build = items => { var s = new HashSet<E>(); foreach (var i in items) s.Add((E)i); return s; };
            else if (!pt.IsAbstract && !pt.IsInterface && typeof(ICollection<E>).IsAssignableFrom(pt) && pt.GetConstructor(Type.EmptyTypes) != null) _build = items => { var c = (ICollection<E>)Activator.CreateInstance(pt)!; foreach (var i in items) c.Add((E)i); return c; };
            else throw new NotSupportedException($"Unsupported collection type {pt} on {p.DeclaringType!.Name}.{p.Name}.");
        }

        public void Assign(object owner, IReadOnlyList<object> items)
        {
            if (_set != null) { _set(owner, _build!(items)); return; }
            var existing = _get(owner) as ICollection<E> ?? throw new InvalidOperationException($"{_property.DeclaringType!.Name}.{_property.Name} is null and has no setter.");
            foreach (var i in items) existing.Add((E)i);
        }
    }
}
