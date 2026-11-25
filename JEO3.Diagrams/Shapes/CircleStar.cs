using Blazor.Diagrams;
using GraphShape.Algorithms.Layout;
using QuikGraph;

namespace JEO3.Diagrams
{
    public static partial class DiagramBuilder
    {
        public static async Task ApplyGraphShapeLayoutCircular(BlazorDiagram diagram, BaseLayoutParameters parameters)
        {
            if (!diagram.Nodes.Any()) return;

            var w = parameters.DiagramType == DiagramType.Er ? 200 : 70;
            var h = parameters.DiagramType == DiagramType.Er ? 175 : 20;

            var quikGraph = new BidirectionalGraph<BaseNodeModel, Edge<BaseNodeModel>>();
            foreach (var node in diagram.Nodes) quikGraph.AddVertex((BaseNodeModel)node);
            foreach (var link in diagram.Links)
            {
                if (link.Source?.Model is BaseNodeModel src && link.Target?.Model is BaseNodeModel tgt)
                    quikGraph.AddEdge(new Edge<BaseNodeModel>(src, tgt));
            }

            var context = new LayoutContext<BaseNodeModel, Edge<BaseNodeModel>, BidirectionalGraph<BaseNodeModel, Edge<BaseNodeModel>>>(
                quikGraph,
                diagram.Nodes.ToDictionary(n => (BaseNodeModel)n, n => new GraphShape.Point(n.Position.X, n.Position.Y)),
                diagram.Nodes.ToDictionary(n => (BaseNodeModel)n, n => new GraphShape.Size(n.Size?.Width ?? w, n.Size?.Height ?? h)),
                LayoutMode.Simple
            );

            // Circular layouts do not take dedicated parameters classes, pass null to use defaults
            var factory = new StandardLayoutAlgorithmFactory<BaseNodeModel, Edge<BaseNodeModel>, BidirectionalGraph<BaseNodeModel, Edge<BaseNodeModel>>>();
            var algorithm = factory.CreateAlgorithm("Circular", context, new CircularLayoutParameters());
            await ComputeQueryNodeAlgorithm(algorithm);

            diagram.Batch(() =>
            {
                foreach (var kvp in algorithm.VerticesPositions)
                {
                    kvp.Key.SetPosition(kvp.Value.X, kvp.Value.Y);
                }
            });
        }
    }
}
