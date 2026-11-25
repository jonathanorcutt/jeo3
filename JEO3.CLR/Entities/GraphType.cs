namespace JEO3.Clr
{
    public class GraphType : GraphObjectBase, IGraphType
    {
        public List<IGraphProperty> PropertyList { get; } = new();
        public List<IGraphRelation> RelationList { get; } = new();
        public List<IGraphMethod> MethodList { get; } = new();
        public IReadOnlyList<IGraphProperty> Properties => PropertyList;
        public IReadOnlyList<IGraphRelation> Relations => RelationList;
        public IReadOnlyList<IGraphMethod> Methods => MethodList;
        public IReadOnlyList<IGraphRelation> ChildRelations => Relations.Where(r => r.ParentTypeOID == OID).ToList();
        public IReadOnlyList<IGraphRelation> ParentRelations => Relations.Where(r => r.ParentTypeOID != OID).ToList();
    }
}
