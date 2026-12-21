using JEO3.Schema;

namespace JEO3.Site.Components.Treeview.Generic
{

    public class ColumnNode : ISchemaTreeNode
    {
        private readonly IColumn _column;
        public ColumnNode(IColumn column) => _column = column;

        public string Name => _column.Name;
        public string? Icon => "▫";
        public bool HasChildren => false;

        public Task<IEnumerable<ISchemaTreeNode>> GetChildrenAsync() => Task.FromResult(Enumerable.Empty<ISchemaTreeNode>());
    }
}
