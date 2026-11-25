using Blazor.Diagrams.Core.Models;
using JEO3.Clr;

namespace JEO3.Diagrams
{
    public sealed class GraphPropertyNodeModel : NodeModel
    {
        public string Name { get; }
        //public string DataType { get; }
        //public bool IsPrimaryKey { get; }
        //public bool IsForeignKey { get; }

        public GraphPropertyNodeModel(IGraphProperty property, Blazor.Diagrams.Core.Geometry.Point position) : base(position)
        {
            Name = property.Name;
            //DataType = column.DataType;       // rename to real property
            //IsPrimaryKey = column.IsPrimaryKey;
            //IsForeignKey = column.IsForeignKey;
        }
    }
}
