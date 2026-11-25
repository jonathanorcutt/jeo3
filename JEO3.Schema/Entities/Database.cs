namespace JEO3.Schema
{
    public sealed class Database : ObjectBase, IDatabase
    {
        public override DatabaseObjectType ObjectType => DatabaseObjectType.Database;
        public DateTime? CreateDate { get; internal init; }
        public string? CollationName { get; internal init; }
        public short CompatibilityLevel { get; internal init; }
        public bool? IsReadSnapshotCommitted { get; internal init; }

        public IReadOnlyList<ITable> Tables => Schemas.SelectMany(v => v.Tables).OrderBy(v => v.SchemaName).ThenBy(v => v.Name).ToList();
        public IReadOnlyList<ISchema> Schemas { get; internal set; } = Array.Empty<ISchema>();

        public override IObject? Parent { get; internal set; }
        public override IEnumerable<IChildGrouping> Children => new IChildGrouping[]
        {
            new ChildGrouping<ITable> { Name = "Schemas", Children = Schemas }
        };
    }
}
