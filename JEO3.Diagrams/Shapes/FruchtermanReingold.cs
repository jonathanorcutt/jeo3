using Blazor.Diagrams;
using Blazor.Diagrams.Core;
using Blazor.Diagrams.Core.Models;
using GraphShape.Algorithms.Layout;
using GraphShape.Algorithms.OverlapRemoval;
using QuikGraph;

namespace JEO3.Diagrams
{
    public static partial class DiagramBuilder
    {
        // FruchtermanReingold


        public static async Task ApplyGraphShapeLayoutFruchtermanReingold(BlazorDiagram diagram, FruchtermanReingoldParameters parameters)
        {
            if (!diagram.Nodes.Any()) return;

            var w = Constants.GetDefaultWidth(parameters.DiagramType);
            var h = Constants.GetDefaultHeight(parameters.DiagramType);

            //var origW = parameters.CanvasWidth;
            //var origH = parameters.CanvasHeight;

            //if (parameters.DiagramType == DiagramType.Clr)
            //{
            //    parameters.CanvasWidth *= 1.6;
            //    parameters.CanvasHeight *= 1.6;
            //}

            // BUILD THE QUIKGRAPH RELATION MATRIX
            var quikGraph = new BidirectionalGraph<NodeModel, Edge<NodeModel>>();

            foreach (var node in diagram.Nodes)
            {
                quikGraph.AddVertex(node);
            }

            foreach (var link in diagram.Links)
            {
                NodeModel? sourceNode = link.Source?.Model as NodeModel;
                NodeModel? targetNode = link.Target?.Model as NodeModel;

                if (sourceNode != null && targetNode != null)
                {
                    quikGraph.AddEdge(new Edge<NodeModel>(sourceNode, targetNode));
                }
            }

            if (parameters.DiagramType == DiagramType.Node)
            {
                await PerformFRAlgoritm(diagram, parameters, quikGraph, w, h, 65, 65);
            }

            await PerformFRAlgoritm(diagram, parameters, quikGraph, w, h, 30, 30);

            if (parameters.DiagramType == DiagramType.Node)
            {
                await PerformFRAlgoritm(diagram, parameters, quikGraph, w, h, 10, 10);
            }

            //parameters.CanvasWidth = origW;
            //parameters.CanvasHeight = origH;
        }

        private static async Task PerformFRAlgoritm(BlazorDiagram diagram, FruchtermanReingoldParameters parameters, 
            BidirectionalGraph<NodeModel, Edge<NodeModel>> quikGraph, int w, int h, int gapH, int gapV)
        {
            // INITIALIZE BOUNDS MAPPING CONTEXT
            var positions = diagram.Nodes.ToDictionary(
                node => node,
                node => new GraphShape.Point(node.Position.X, node.Position.Y)
            );

            var sizes = diagram.Nodes.ToDictionary(
                node => node,
                node => new GraphShape.Size(node.Size?.Width ?? w, node.Size?.Height ?? h)
            );

            var context = new LayoutContext<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>(
                quikGraph, positions, sizes, LayoutMode.Simple
            );

            var factory = new StandardLayoutAlgorithmFactory<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>();

            var parametersNew = new FreeFRLayoutParameters()
            {
                AttractionMultiplier = parameters.AttractionMultiplier,
                CoolingFunction = parameters.CoolingFunction == DiagramCoolingFunction.Exponential ? FRCoolingFunction.Exponential : FRCoolingFunction.Linear,
                IdealEdgeLength = parameters.IdealEdgeLength,
                Lambda = parameters.Lambda,
                MaxIterations = parameters.MaxIterations,
                RepulsiveMultiplier = parameters.RepulsiveMultiplier
            };

            // Pass "FR" as the target algorithm string parameter matching the FRAlgorithm registration map
            var algorithm = factory.CreateAlgorithm("FR", context, parametersNew);
            await ComputeNodeAlgorithm(algorithm);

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
            var overlapParameters = new OverlapRemovalParameters { HorizontalGap = gapH, VerticalGap = gapV };
            var overlapAlgorithm = new FSAAlgorithm<BaseNodeModel>(rectangles, overlapParameters);

            // Execute the Force-directed Semantic Adjustment (FSA) pipeline
            await ComputeQueryNodeOverlapAlgorithm(overlapAlgorithm);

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

            // FLUSH COORDINATES TO INTERACTIVE BLAZOR CANVAS
            diagram.Batch(() =>
            {
                foreach (var kvp in algorithm.VerticesPositions)
                {
                    NodeModel uiComponentNode = kvp.Key;
                    GraphShape.Point calculatedCoord = kvp.Value;

                    uiComponentNode.SetPosition(calculatedCoord.X, calculatedCoord.Y);
                }
            });
        }

        public static async Task ApplyGraphShapeLayoutFruchtermanReingold2(BlazorDiagram diagram, FruchtermanReingoldParameters parameters)
        {
            if (!diagram.Nodes.Any()) return;

            var w = Constants.GetDefaultWidth(parameters.DiagramType);
            var h = Constants.GetDefaultHeight(parameters.DiagramType);

            // BUILD THE QUIKGRAPH RELATION MATRIX
            var quikGraph = new BidirectionalGraph<NodeModel, Edge<NodeModel>>();

            foreach (var node in diagram.Nodes)
            {
                quikGraph.AddVertex(node);
            }

            foreach (var link in diagram.Links)
            {
                NodeModel? sourceNode = link.Source?.Model as NodeModel;
                NodeModel? targetNode = link.Target?.Model as NodeModel;

                if (sourceNode != null && targetNode != null)
                {
                    quikGraph.AddEdge(new Edge<NodeModel>(sourceNode, targetNode));
                }
            }

            // INITIALIZE BOUNDS MAPPING CONTEXT
            var positions = diagram.Nodes.ToDictionary(
                node => node,
                node => new GraphShape.Point(node.Position.X, node.Position.Y)
            );

            var sizes = diagram.Nodes.ToDictionary(
                node => node,
                node => new GraphShape.Size(node.Size?.Width ?? w, node.Size?.Height ?? h)
            );

            var context = new LayoutContext<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>(
                quikGraph, positions, sizes, LayoutMode.Simple
            );

            var factory = new StandardLayoutAlgorithmFactory<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>();

            var parametersNew = new FreeFRLayoutParameters()
            {
                AttractionMultiplier = parameters.AttractionMultiplier,
                CoolingFunction = parameters.CoolingFunction == DiagramCoolingFunction.Exponential ? FRCoolingFunction.Exponential : FRCoolingFunction.Linear,
                IdealEdgeLength = parameters.IdealEdgeLength,
                Lambda = parameters.Lambda,
                MaxIterations = parameters.MaxIterations,
                RepulsiveMultiplier = parameters.RepulsiveMultiplier
            };

            // Pass "FR" as the target algorithm string parameter matching the FRAlgorithm registration map
            var algorithm = factory.CreateAlgorithm("FR", context, parametersNew);
            await ComputeNodeAlgorithm(algorithm);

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
            var overlapParameters = new OverlapRemovalParameters { HorizontalGap = 10, VerticalGap = 10 };
            var overlapAlgorithm = new FSAAlgorithm<BaseNodeModel>(rectangles, overlapParameters);

            // Execute the Force-directed Semantic Adjustment (FSA) pipeline
            await ComputeQueryNodeOverlapAlgorithm(overlapAlgorithm);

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

            // FLUSH COORDINATES TO INTERACTIVE BLAZOR CANVAS
            diagram.Batch(() =>
            {
                foreach (var kvp in algorithm.VerticesPositions)
                {
                    NodeModel uiComponentNode = kvp.Key;
                    GraphShape.Point calculatedCoord = kvp.Value;

                    uiComponentNode.SetPosition(calculatedCoord.X, calculatedCoord.Y);
                }
            });
        }
    }
}
