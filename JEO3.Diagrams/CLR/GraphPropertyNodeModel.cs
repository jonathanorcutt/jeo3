using Blazor.Diagrams.Core.Models;
using JEO3.Clr;

namespace JEO3.Diagrams
{
    public sealed class GraphPropertyNodeModel : NodeModel
    {
        public string Name { get; }

        public GraphPropertyNodeModel(IGraphProperty property, Blazor.Diagrams.Core.Geometry.Point position) : base(position)
        {
            Name = property.Name;
        }
    }
}
