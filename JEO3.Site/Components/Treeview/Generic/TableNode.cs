
using JEO3.Schema;

namespace JEO3.Site.Components.Treeview.Generic
{
    public class TableNode : ISchemaTreeNode
    {
        private readonly ITable _table;
        public TableNode(ITable table) => _table = table;

        public string Name => _table.Name;
        public string? Icon => "🗂";
        public bool HasChildren => _table.Columns.Count > 0;

        public Task<IEnumerable<ISchemaTreeNode>> GetChildrenAsync() =>
            Task.FromResult(_table.Columns.Select(c => (ISchemaTreeNode)new ColumnNode(c)));
    }
}
