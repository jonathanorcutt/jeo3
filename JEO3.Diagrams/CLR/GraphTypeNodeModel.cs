using Blazor.Diagrams.Core.Geometry;
using Blazor.Diagrams.Core.Models.Base;
using JEO3.Clr;

namespace JEO3.Diagrams
{
    public class GraphTypeNodeModel : BaseNodeModel
    {
        public IGraphType GraphType { get; }

        // Snapshot anchor to measure real spatial distance delta
        private Point _lastKnownPosition;

        private const double HeaderHeight = 26;
        private const double RowHeight = 20;
        private const double NodeWidth = 110;

        public List<GraphPropertyNodeModel> ColumnNodes { get; } = [];

        public GraphTypeNodeModel(Point position, IGraphType table = null) : base(position)
        {
            _lastKnownPosition = position;

            if (table?.Properties != null)
            {
                foreach (var column in table.Properties.OrderBy(c => c.OID))
                {
                    // position is nominal — these aren't independently rendered/dragged,
                    // they exist for sizing + future column-anchor links, not standalone display
                    ColumnNodes.Add(new GraphPropertyNodeModel(column, position));
                }

                // This is the part that actually matters for FSA/KK overlap removal:
                // real height in, real overlap detection out.
                double estimatedWidth = (table?.Name?.Length ?? 0) * 6.5 + 16;
                double width = Math.Max(110, estimatedWidth);

                this.Size = new Size(width, 26);
            }
        }

        // New method only — existing constructor and all its current callers untouched.
        public List<IGraphProperty> ColumnInfos { get; private set; } = [];
        public IGraphType Table { get; set; }

        private const double ErHeaderHeight = 25;
        private const double ErRowHeight = 19;
        private const double ErNodeWidth = 150;

        public void PopulateColumnInfo(IGraphType table)
        {
            if (table?.Properties == null) return;
            Table = table;
            ColumnInfos = table.Properties
                .OrderBy(c => c.OID)
                .Select(c => c)
                .ToList();

            this.Size = new Size(ErNodeWidth, ErHeaderHeight + (ColumnInfos.Count * ErRowHeight));
        }
    }
}
