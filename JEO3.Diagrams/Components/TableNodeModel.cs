using Blazor.Diagrams.Core.Geometry;
using JEO3.Schema;

namespace JEO3.Diagrams
{
    public class TableNodeModel : BaseNodeModel
    {
        private const double HeaderHeight = 26;
        private const double RowHeight = 20;
        private const double NodeWidth = 110;

        private const double ErHeaderHeight = 25;
        private const double ErRowHeight = 19;
        private const double ErNodeWidth = 150;

        public ITable? Table { get; private set; }
        public IReadOnlyList<IColumn> OrderedColumns { get; private set; } = [];

        public TableNodeModel(Point position, ITable? table = null) : base(position)
        {
            if (table != null)
            {
                PopulateColumnInfo(table, useErSizing: false);
            }
        }

        public void PopulateColumnInfo(ITable table, bool useErSizing = true)
        {
            if (table?.Columns == null) return;

            Table = table;
            OrderedColumns = table.Columns
                .OrderByDescending(c => c.IsPrimaryKey)
                .ToList();

            var width = useErSizing ? ErNodeWidth : NodeWidth;
            var header = useErSizing ? ErHeaderHeight : HeaderHeight;
            var row = useErSizing ? ErRowHeight : RowHeight;

            this.Size = new Size(width, header + (OrderedColumns.Count * row));
        }
    }
}