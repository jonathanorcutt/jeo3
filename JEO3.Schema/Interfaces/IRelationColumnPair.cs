namespace JEO3.Schema
{
    public interface IRelationColumnPair
    {
        bool IsComposite { get; }
        bool IsNullable { get; }

        long? RelationId { get; }
        int Ordinal { get; }
        long? ParentColumnId { get; }
        long? ReferencingColumnId { get; }
        string? ParentColumnName { get; }
        string? ReferencingColumnName { get; }
        string? ParentTableName { get; }
        string? ReferencingTableName { get; }

        IColumn? ParentColumn { get; set; }

        IColumn? ReferencingColumn { get; set; }

        IForeignKey? ForeignKey { get; }
    }
}
