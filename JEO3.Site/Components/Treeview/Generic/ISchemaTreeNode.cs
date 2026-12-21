using JEO3.Schema;

namespace JEO3.Site.Components.Treeview.Generic
{
    public interface ISchemaTreeNode
    {
        string Name { get; }
        string? Icon { get; }
        bool HasChildren { get; }
        Task<IEnumerable<ISchemaTreeNode>> GetChildrenAsync();
    }
}
