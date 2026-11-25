namespace JEO3.Schema
{
    public sealed class Schema : ObjectBase, ISchema
    {
        public override DatabaseObjectType ObjectType => DatabaseObjectType.Schema;
        public DateTime? CreateDate { get; internal init; }
        public string? CollationName { get; internal init; }
        public short CompatibilityLevel { get; internal init; }
        public bool? IsReadSnapshotCommitted { get; internal init; }

        public IDatabase? Database { get; internal set; }
        public IReadOnlyList<ITable> Tables
        {
            get;
            internal set;
        } = Array.Empty<ITable>();
        public IReadOnlyList<IView> Views { get; internal set; } = Array.Empty<IView>();
        public IReadOnlyList<IProcedure> Procedures { get; internal set; } = Array.Empty<IProcedure>();
        public IReadOnlyList<IFunction> Functions { get; internal set; } = Array.Empty<IFunction>();

        public override IObject? Parent { get; internal set; }
        public override IEnumerable<IChildGrouping> Children => new IChildGrouping[]
        {
            new ChildGrouping<ITable> { Name = "Tables", Children = Tables },
            new ChildGrouping<ITable> { Name = "Views", Children = Views },
            new ChildGrouping<ITable> { Name = "Stored Procedures", Children = Procedures },
            new ChildGrouping<ITable> { Name = "Functions", Children = Functions }
        };
    }
}
