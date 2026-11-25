using Blazor.Diagrams;
using Blazor.Diagrams.Core.Geometry;
using GraphShape.Algorithms.Layout;
using GraphShape.Algorithms.OverlapRemoval;
using QuikGraph;

namespace JEO3.Diagrams
{
    public static partial class DiagramBuilder
    {
        public static async Task ApplyGraphShapeLayoutKamadaKawai(BlazorDiagram diagram, KkParameters parameters)
        {
            if (!diagram.Nodes.Any()) return;

            //var w = Constants.GetDefaultWidth(parameters.UseEntityRelationMode);
            //var h = Constants.GetDefaultHeight(parameters.UseEntityRelationMode);

            var w = parameters.DiagramType == DiagramType.Er ? 110 : 70;
            var h = parameters.DiagramType == DiagramType.Er ? 50 : 30;

            if (parameters.DiagramType == DiagramType.Er)
            {
                // Inflate canvas bounds based on table count so KK doesn't force 60+ cards into 800x400
                double canvasScale = Math.Max(2.5, Math.Sqrt(diagram.Nodes.Count) * 0.4);
                parameters.CanvasWidth = parameters.CanvasWidth * canvasScale;
                parameters.CanvasHeight = parameters.CanvasHeight * canvasScale;

                // Define center and radius of the initial placement ring
                double centerX = parameters.CanvasWidth / 2.0;
                double centerY = parameters.CanvasHeight / 2.0;
                double ringRadius = Math.Min(parameters.CanvasWidth, parameters.CanvasHeight) * 0.35;

                // Move every node out of the (30,30) top-left corner onto the ring
                int index = 0;
                foreach (var node in diagram.Nodes)
                {
                    // Calculate equal slice of 360 degrees (2 * PI in radians) for each node
                    double theta = (2.0 * Math.PI / diagram.Nodes.Count) * index;

                    // Assign initial (X, Y) coordinates around the center point
                    double xPos = centerX + (ringRadius * Math.Cos(theta));
                    double yPos = centerY + (ringRadius * Math.Sin(theta));

                    node.Position = new Point(xPos, yPos);
                    index++;
                }
            }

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

            var canvasW = parameters.DiagramType == DiagramType.Er ? parameters.CanvasWidth * 1.1 : parameters.CanvasWidth * 1.1;
            var canvasH = parameters.DiagramType == DiagramType.Er ? parameters.CanvasHeight * 1.1 : parameters.CanvasHeight * 1.1;

            // KK requires explicit bounding space limits to distribute its spring formulas evenly
            var parametersNew = new KKLayoutParameters
            {
                Width = canvasW,
                Height = canvasH,
                MaxIterations = parameters.MaxIterations,
                DisconnectedMultiplier = parameters.DisconnectedMultiplier, // Controls how far completely independent table islands sit from each other
                K = parameters.K,
                LengthFactor = parameters.LengthFactor,
                ExchangeVertices = parameters.ExchangeVertices
            };

            var factory = new StandardLayoutAlgorithmFactory<BaseNodeModel, Edge<BaseNodeModel>, BidirectionalGraph<BaseNodeModel, Edge<BaseNodeModel>>>();
            var algorithm = factory.CreateAlgorithm("KK", context, parametersNew);
            await ComputeQueryNodeAlgorithm(algorithm);

            // Map node coordinates and physical sizes into a GraphShape Rect layout dictionary
            var rectangles = algorithm.VerticesPositions.ToDictionary(
                kvp => (BaseNodeModel)kvp.Key,
                kvp => new GraphShape.Rect(
                    kvp.Value.X,
                    kvp.Value.Y,
                    (int)(kvp.Key.Size?.Width ?? w),
                    (int)(kvp.Key.Size?.Height ?? h)
                )
            );

            // Pass the rectangles directly into the FSAAlgorithm constructor
            var overlapParameters = new OverlapRemovalParameters { HorizontalGap = h, VerticalGap = h };
            var overlapAlgorithm = new FSAAlgorithm<BaseNodeModel>(rectangles, overlapParameters);

            // Run the heavy lifting on a background thread
            await Task.Run(() =>
            {
                // existing algorithm code here
                overlapAlgorithm.Compute();
            });

            // Update positions on the Blazor canvas using the adjusted layout results
            diagram.Batch(() =>
            {
                foreach (var kvp in overlapAlgorithm.Rectangles)
                {
                    BaseNodeModel uiComponentNode = kvp.Key;
                    GraphShape.Rect safeBox = kvp.Value;

                    uiComponentNode.SetPosition(safeBox.X, safeBox.Y);
                }
            });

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
