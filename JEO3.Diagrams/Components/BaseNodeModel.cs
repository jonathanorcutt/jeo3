using Blazor.Diagrams.Core.Geometry;
using Blazor.Diagrams.Core.Models;
using Blazor.Diagrams.Core.Models.Base;

namespace JEO3.Diagrams
{
    public abstract class BaseNodeModel : NodeModel
    {
        public string BackgroundColor { get; set; } = "#ffffff";
        public string TextColor { get; set; } = "#111215";
        public int Depth { get; set; } = 0;
        public int FontSize { get; set; } = 0;
        public int Padding { get; set; } = 5;
        public int MinWidth { get; set; } = 40;
        public string CssClassName => $"jeo3-node-depth-{Depth}";
        public bool IsRootNode { get; set; } = false;
        public List<BaseNodeModel> ChildNodes { get; set; } = [];
        private Point _lastKnownPosition;

        protected BaseNodeModel(Point position) : base(position)
        {
            _lastKnownPosition = position;
            this.Changed += OnNodeChanged;
        }

        private void OnNodeChanged(Model model)
        {
            if (this.Position == null || _lastKnownPosition == null) return;

            double deltaX = this.Position.X - _lastKnownPosition.X;
            double deltaY = this.Position.Y - _lastKnownPosition.Y;

            if (Math.Abs(deltaX) < 0.01 && Math.Abs(deltaY) < 0.01) return;

            this.Changed -= OnNodeChanged;

            foreach (var child in ChildNodes)
            {
                if (child == null) continue;
                child.SetPosition(child.Position.X + deltaX, child.Position.Y + deltaY);
            }

            _lastKnownPosition = this.Position;
            this.Changed += OnNodeChanged;
        }
    }
}