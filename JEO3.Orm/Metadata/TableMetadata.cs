namespace JEO3.Orm
{
    public sealed class TableMetadata
    {
        private readonly List<RelationMetadata> _parentRelations = new();
        private readonly List<RelationMetadata> _childRelations = new();
        private readonly Dictionary<string, ColumnMetadata> _byProperty;

        public Type ClrType { get; }
        public string Schema { get; }
        public string Name { get; }
        public int Ordinal { get; }
        public IReadOnlyList<ColumnMetadata> Columns { get; }
        public IReadOnlyList<ColumnMetadata> PrimaryKey { get; }
        public IReadOnlyList<ColumnMetadata> ForeignKeyColumns { get; }

        // Relations in which this table is the child (it holds the FK and points "up" to a parent). Same naming as IGraphType.ParentRelations.
        public IReadOnlyList<RelationMetadata> ParentRelations => _parentRelations;
        // Relations in which this table is the parent (other tables point at it, "down" to children).
        public IReadOnlyList<RelationMetadata> ChildRelations => _childRelations;

        internal Func<object> Factory { get; }

        internal TableMetadata(Type clrType, string schema, string name, int ordinal, IReadOnlyList<ColumnMetadata> columns)
        {
            ClrType = clrType; Schema = schema; Name = name; Ordinal = ordinal; Columns = columns;
            PrimaryKey = columns.Where(c => c.IsPrimaryKey).ToList();
            ForeignKeyColumns = columns.Where(c => c.IsForeignKey).ToList();
            _byProperty = columns.ToDictionary(c => c.PropertyName);
            Factory = Accessors.Factory(clrType);
        }

        public ColumnMetadata? FindColumnByProperty(string propertyName) => _byProperty.GetValueOrDefault(propertyName);
        public ColumnMetadata? FindColumn(string columnName) => Columns.FirstOrDefault(c => string.Equals(c.ColumnName, columnName, StringComparison.OrdinalIgnoreCase));
        internal void AddParentRelation(RelationMetadata r) => _parentRelations.Add(r);
        internal void AddChildRelation(RelationMetadata r) => _childRelations.Add(r);
        public override string ToString() => $"{Schema}.{Name} ({ClrType.Name})";
    }
}
