namespace JEO3.Schema
{
    public class Relation : ObjectBase, IRelation
    {
        public override DatabaseObjectType ObjectType => DatabaseObjectType.ForeignKey;
        public bool IsNullable { get; internal init; }
        public bool IsNotTrusted { get; internal init; }
        public string KeyName { get; internal init; } = string.Empty;

        public long? RelationId { get; internal init; }
        public RelationType RelationType { get; internal init; }
        public ITable? ParentTable { get; internal init; }
        public ITable? ReferencingTable { get; internal init; }
        public long? ParentObjectId { get; internal init; }
        public long? ReferencedObjectId { get; internal init; }
        public IReadOnlyList<IRelationColumnPair> ColumnPairs { get; internal set; } = Array.Empty<IRelationColumnPair>();
        public bool IsDisabled { get; internal init; }
        public bool IsDeferrable { get; internal init; }
        public bool IsInitiallyDeferred { get; internal init; }
        public bool IsEnforced { get; internal init; }
        public override IObject? Parent { get; internal set; }
        public override IEnumerable<IChildGrouping> Children
        {
            get
            {
                var cols = ColumnPairs
                    .OrderBy(p => p.Ordinal)
                    .SelectMany(p => new[] { p.ParentColumn, p.ReferencingColumn })
                    .Where(c => c is not null)
                    .DistinctBy(c => c!.Name, StringComparer.OrdinalIgnoreCase)
                    .Cast<IColumn>()
                    .ToList();

                if (cols.Count > 0)
                {
                    yield return new ChildGrouping<IColumn>() { Name = "Columns", Children = cols };
                }
            }
        }
    }
}