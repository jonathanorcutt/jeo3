using Blazor.Diagrams;
using Blazor.Diagrams.Core.Models;
using GraphShape.Algorithms.Layout;
using QuikGraph;

namespace JEO3.Diagrams
{
    public static partial class DiagramBuilder
    {
        public static async Task ApplyGraphShapeLayoutTreeBalloon(BlazorDiagram diagram, NodeModel? rootNode, TreeBalloonParameters parameters)
        {
            if (diagram.Nodes.Count == 0) return;

            // 1. Build undirected adjacency map (supports both PortModel and NodeModel anchors)
            var adj = diagram.Nodes.ToDictionary(n => n, _ => new HashSet<NodeModel>());
            foreach (var link in diagram.Links)
            {
                var s = link.Source?.Model is PortModel sp ? sp.Parent : link.Source?.Model as NodeModel;
                var t = link.Target?.Model is PortModel tp ? tp.Parent : link.Target?.Model as NodeModel;
                if (s != null && t != null && s != t && adj.ContainsKey(s) && adj.ContainsKey(t))
                {
                    adj[s].Add(t);
                    adj[t].Add(s);
                }
            }

            // 2. Pick root (selected node, or highest-degree hub)
            var root = (rootNode != null && adj.ContainsKey(rootNode))
                ? rootNode
                : adj.OrderByDescending(kv => kv.Value.Count).First().Key;

            // 3. Build cycle-free BFS tree
            var childrenMap = diagram.Nodes.ToDictionary(n => n, _ => new List<NodeModel>());
            var visited = new HashSet<NodeModel> { root };
            var queue = new Queue<NodeModel>();
            queue.Enqueue(root);

            while (queue.Count > 0)
            {
                var curr = queue.Dequeue();
                foreach (var next in adj[curr])
                {
                    if (visited.Add(next))
                    {
                        childrenMap[curr].Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            foreach (var orphan in diagram.Nodes.Where(n => !visited.Contains(n)))
                childrenMap[root].Add(orphan);

            // 4. Pass 1 (Bottom-Up): Keep leaves tight; scale hub separation from MinRadius
            var subtreeWeight = new Dictionary<NodeModel, double>();
            var hubRadius = new Dictionary<NodeModel, double>();

            double leafStep = Math.Max(42.0, 32.0 + parameters.Border * 0.8);
            double branchScale = Math.Max(60.0, parameters.MinRadius * 0.55);

            double ComputeWeights(NodeModel node)
            {
                var kids = childrenMap[node];
                if (kids.Count == 0)
                    return subtreeWeight[node] = 1.0;

                // Sort leaves first, heavy sub-hubs spaced evenly
                kids.Sort((a, b) => childrenMap[a].Count.CompareTo(childrenMap[b].Count));

                var kidWeights = kids.Select(ComputeWeights).ToList();
                double branchFactor = kidWeights.Sum(w => Math.Sqrt(w));

                // Tight balloon radius around this hub based on child count + border
                double ring = leafStep + (branchFactor * (10.0 + parameters.Border * 0.4)) / (2.0 * Math.PI);
                hubRadius[node] = ring;

                return subtreeWeight[node] = 1.0 + branchFactor * 0.45;
            }

            ComputeWeights(root);

            // 5. Pass 2 (Top-Down): Tight balloons for leaves, extended stems only for sub-hubs
            var positions = new Dictionary<NodeModel, (double X, double Y)> { [root] = (0, 0) };

            void PlaceChildren(NodeModel parent, double incomingAngle, bool isRoot)
            {
                var kids = childrenMap[parent];
                if (kids.Count == 0) return;

                double baseOrbit = hubRadius[parent];
                var weights = kids.Select(k => subtreeWeight[k]).ToList();
                double totalWeight = weights.Sum();

                bool isBalloonHub = isRoot || kids.Count >= 4;
                double sweep = isBalloonHub ? 2.0 * Math.PI : Math.PI * 1.15;
                double cursor = isRoot
                    ? 0.0
                    : (isBalloonHub ? incomingAngle + Math.PI : incomingAngle - sweep * 0.5);

                for (int i = 0; i < kids.Count; i++)
                {
                    var kid = kids[i];
                    int grandKids = childrenMap[kid].Count;

                    double wedge = sweep * (weights[i] / totalWeight);
                    double midAngle = cursor + wedge * 0.5;

                    double dist;
                    if (grandKids >= 3)
                    {
                        // Sub-hubs get pushed out by MinRadius so their own balloon doesn't overlap this hub
                        dist = baseOrbit + branchScale + hubRadius[kid] * 0.65;
                    }
                    else if (grandKids > 0)
                    {
                        // Short 1-2 child branch
                        dist = baseOrbit + leafStep * 0.65;
                    }
                    else
                    {
                        // Pure leaf: hug the hub tightly, staggered on 2 rings if crowded
                        double stagger = kids.Count >= 8 ? (i % 2 == 0 ? 0.78 : 1.12) : 0.95;
                        dist = baseOrbit * stagger;
                    }

                    double cx = positions[parent].X + dist * Math.Cos(midAngle);
                    double cy = positions[parent].Y + dist * Math.Sin(midAngle);
                    positions[kid] = (cx, cy);

                    PlaceChildren(kid, midAngle, isRoot: false);
                    cursor += wedge;
                }
            }

            PlaceChildren(root, 0, isRoot: true);

            // 6. Apply centered coordinates and switch to straight radial links
            diagram.Batch(() =>
            {
                foreach (var (node, pos) in positions)
                {
                    double w = node.Size?.Width ?? 120;
                    double h = node.Size?.Height ?? 28;
                    node.SetPosition(pos.X - w / 2.0, pos.Y - h / 2.0);
                }

                foreach (var link in diagram.Links)
                {
                    link.PathGenerator = new Blazor.Diagrams.Core.PathGenerators.StraightPathGenerator();
                }
            });

            await Task.CompletedTask;
        }

        //public static async Task ApplyGraphShapeLayoutTreeBalloon(BlazorDiagram diagram, NodeModel? selectedVertex, TreeBalloonParameters parameters)
        //{
        //    if (diagram.Nodes.Count == 0) return;

        //    var quikGraph = new BidirectionalGraph<NodeModel, Edge<NodeModel>>();
        //    foreach (var node in diagram.Nodes)
        //    {
        //        quikGraph.AddVertex(node);
        //    }

        //    static NodeModel? GetNode(Blazor.Diagrams.Core.Anchors.Anchor? anchor) => anchor?.Model switch
        //    {
        //        NodeModel n => n,
        //        PortModel p => p.Parent,
        //        _ => null
        //    };

        //    // Build a cycle-safe spanning tree rooted at selectedVertex
        //    var allEdges = new List<(NodeModel Source, NodeModel Target)>();
        //    foreach (var link in diagram.Links)
        //    {
        //        var src = GetNode(link.Source);
        //        var tgt = GetNode(link.Target);
        //        if (src != null && tgt != null && src != tgt)
        //        {
        //            allEdges.Add((src, tgt));
        //        }
        //    }

        //    selectedVertex ??= diagram.Nodes[0];
        //    if (!quikGraph.ContainsVertex(selectedVertex))
        //    {
        //        quikGraph.AddVertex(selectedVertex);
        //    }

        //    // BFS spanning tree prevents cycles and handles undirected/reverse FK links
        //    var visited = new HashSet<NodeModel> { selectedVertex };
        //    var queue = new Queue<NodeModel>();
        //    queue.Enqueue(selectedVertex);

        //    while (queue.Count > 0)
        //    {
        //        var current = queue.Dequeue();
        //        foreach (var (src, tgt) in allEdges)
        //        {
        //            NodeModel? neighbor = src == current ? tgt : (tgt == current ? src : null);
        //            if (neighbor != null && visited.Add(neighbor))
        //            {
        //                quikGraph.AddEdge(new Edge<NodeModel>(current, neighbor));
        //                queue.Enqueue(neighbor);
        //            }
        //        }
        //    }

        //    var positions = diagram.Nodes.ToDictionary(
        //        node => node,
        //        node => new GraphShape.Point(node.Position.X, node.Position.Y));

        //    // Account for rectangular table card size so balloons don't collide
        //    double maxHalfDiagonal = diagram.Nodes
        //        .Select(n => Math.Sqrt(Math.Pow(n.Size?.Width ?? 120, 2) + Math.Pow(n.Size?.Height ?? 50, 2)) / 2.0)
        //        .DefaultIfEmpty(60)
        //        .Max();

        //    var parametersNew = new BalloonTreeLayoutParameters
        //    {
        //        MinRadius = Math.Max(parameters.MinRadius, (int)Math.Ceiling(maxHalfDiagonal)),
        //        Border = Math.Max(parameters.Border, 20)
        //    };

        //    var algorithm = new BalloonTreeLayoutAlgorithm<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>(
        //        quikGraph,
        //        positions,
        //        selectedVertex,
        //        parametersNew);

        //    await Task.Run(() => algorithm.Compute());

        //    diagram.Batch(() =>
        //    {
        //        foreach (var kvp in algorithm.VerticesPositions)
        //        {
        //            if (visited.Contains(kvp.Key))
        //            {
        //                kvp.Key.SetPosition(kvp.Value.X, kvp.Value.Y);
        //            }
        //        }
        //    });
        //}

        //public static async Task ApplyGraphShapeLayoutTreeBalloon(BlazorDiagram diagram, NodeModel selectedVertex, TreeBalloonParameters parameters)
        //{
        //    var quikGraph = new BidirectionalGraph<NodeModel, Edge<NodeModel>>();

        //    foreach (var node in diagram.Nodes)
        //    {
        //        quikGraph.AddVertex(node);
        //    }

        //    foreach (var link in diagram.Links)
        //    {
        //        NodeModel? sourceNode = link.Source?.Model as NodeModel;
        //        NodeModel? targetNode = link.Target?.Model as NodeModel;

        //        if (sourceNode != null && targetNode != null)
        //        {
        //            quikGraph.AddEdge(new Edge<NodeModel>(sourceNode, targetNode));
        //        }
        //    }

        //    // INITIALIZE BOUNDS MAPPING CONTEXT
        //    var positions = diagram.Nodes.ToDictionary(
        //        node => node,
        //        node => new GraphShape.Point(node.Position.X, node.Position.Y)
        //    );

        //    // Map node sizes into the dictionary
        //    var sizes = diagram.Nodes.ToDictionary(
        //        node => node,
        //        node => new GraphShape.Size(node.Size?.Width ?? 100, node.Size?.Height ?? 40)
        //    );

        //    var parametersNew = new BalloonTreeLayoutParameters
        //    {
        //        MinRadius = parameters.MinRadius,
        //        Border = parameters.Border
        //    };

        //    // Graph, Positions, Root Node, and Parameters
        //    var algorithm = new GraphShape.Algorithms.Layout.BalloonTreeLayoutAlgorithm<NodeModel, Edge<NodeModel>, BidirectionalGraph<NodeModel, Edge<NodeModel>>>(
        //        quikGraph,
        //        positions,
        //        selectedVertex, // Argument 3: Must be the NodeModel root vertex
        //        parametersNew   // Argument 4: Layout parameters
        //    );


        //    // Await the task wrapping the synchronous GraphShape computation execution
        //    await Task.Run(() => algorithm.Compute());

        //    // MAP RESULTS INTO RECTANGLES USING CALCULATED POSITIONS
        //    var rectangles = algorithm.VerticesPositions.ToDictionary(
        //        kvp => kvp.Key,
        //        kvp => new GraphShape.Rect(
        //            kvp.Value.X,
        //            kvp.Value.Y,
        //            kvp.Key.Size?.Width ?? 100,
        //            kvp.Key.Size?.Height ?? 40
        //        )
        //    );

        //    // MAP RAW BALLOON POSITIONS DIRECTLY
        //    diagram.Batch(() =>
        //    {
        //        foreach (var kvp in rectangles)
        //        {
        //            kvp.Key.SetPosition(kvp.Value.X, kvp.Value.Y);
        //        }
        //    });
        //}
    }
}
