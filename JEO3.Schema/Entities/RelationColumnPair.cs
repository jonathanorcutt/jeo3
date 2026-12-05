namespace JEO3.Schema
{
    public sealed class RelationColumnPair : IRelationColumnPair
    {
        public bool IsComposite { get; internal init; }
        public bool IsNullable { get; internal init; }

        public long? RelationId { get; internal init; }
        public int Ordinal { get; internal init; }
        public long? ParentColumnId { get; internal init; }
        public long? ReferencingColumnId { get; internal init; }
        public string? ParentColumnName { get; internal init; }
        public string? ReferencingColumnName { get; internal init; }
        public string? ParentTableName { get; internal init; }
        public string? ReferencingTableName { get; internal init; }

        public IColumn? ParentColumn { get; set; }
        public IColumn? ReferencingColumn { get; set; }
        public IForeignKey? ForeignKey { get; internal set; }
    }
}