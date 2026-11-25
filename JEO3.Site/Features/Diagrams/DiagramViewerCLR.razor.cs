using System.Reflection;
using Blazor.Diagrams;
using Blazor.Diagrams.Core.Models.Base;
using JEO3.Clr;
using JEO3.Code;
using JEO3.Compiler;
using JEO3.Diagrams;
using JEO3.Diagrams.Export;
using JEO3.Logging;
using JEO3.Site.Components.Diagram;
using JEO3.Site.Components.Navigation;
using JEO3.Site.Extensions;
using JEO3.Site.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;

namespace JEO3.Site.Dashboard
{
    public partial class DiagramViewerCLR : IDisposable
    {
        #region Properties
        [Inject] private WSWorkspace W { get; set; } = new();
        [Inject] private IJSRuntime JS { get; set; }
        [Parameter] public Assembly Assembly { get; set; }
        [Parameter] public EventCallback OnDiagramSettingChanged { get; set; }

        // Diagram Singletons
        public BlazorDiagram? ActiveDiagram3 { get; set; }
        private ElementReference _diagramContainer; 
        private ElementReference queryResultsPaneDiv;
        private CancellationTokenSource? _layoutCancellationTokenSource;
        private bool isRendered;
        private string DiagramStyle { get; set; } = "";
        private string DiagramBackgroundColor { get; set; } = "rgba(0,0,0,.9)";
        private GraphQueryTracker _tracker;
        private GraphTraversalOptions _options;
        private IReadOnlyList<IGraphType> _types;
        private readonly List<ToolRailItem> _railItems =
        [
            new ToolRailItem { Key = "options", Title = "Diagram Options", IconContent = RenderFragmentHelper.GetVSIcon("file_type_config", 25, 25), IsDividerAfter = true },
            new ToolRailItem { Key = "visio",  Title = "Export to Visio", IconContent = RenderFragmentHelper.GetVSIcon("file_type_excel2", 25, 25), },
            new ToolRailItem { Key = "svg",  Title = "Export to SVG", IconContent = RenderFragmentHelper.GetVSIcon("file_type_svg", 25, 25), }
        ];

        #endregion

        #region Initialization
        protected override void OnInitialized()
        {
            W.OnDashboardStateChanged += HandleStateChanged;
            if (ActiveDiagram3 != null)
            {
                ActiveDiagram3.SelectionChanged += OnDiagramSelectionChanged;
            }
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                isRendered = true;

                await ReloadDiagram();
                StateHasChanged();
            }
        }
        private async void HandleStateChanged()
        {
            await InvokeAsync(StateHasChanged);
        }
        protected override void OnParametersSet()
        {
            if (ActiveDiagram3 == null && isRendered && W.UI.Appearance.IsSchemaLoaded)
            {
                ActiveDiagram3 = new BlazorDiagram();
                ActiveDiagram3?.RegisterComponent<GraphTypeNodeModel, ClrTableNode>();
                DiagramBuilder.SetViewport(ActiveDiagram3, W.UI.ClrDiagram.DiagramZoom, 100, 180);
                ActiveDiagram3?.Refresh();

                // Ensure event is attached upon creation
                ActiveDiagram3.SelectionChanged += OnDiagramSelectionChanged;
            }
        }
        public void Dispose()
        {
            if (W != null)
            {
                W.OnDashboardStateChanged -= HandleStateChanged;
            }
            if (ActiveDiagram3 != null)
            {
                ActiveDiagram3.SelectionChanged -= OnDiagramSelectionChanged;
            }

            _layoutCancellationTokenSource?.Cancel();
            _layoutCancellationTokenSource?.Dispose();
        }

        #endregion

        #region Load Diagram
        public async Task ReloadDiagram()
        {
            if (isRendered == false) { return; }

            try
            {
                var type = Assembly.GetType($"{"JEO3"}.{W.SelectedTable.SchemaName}.{W.SelectedTable.Name}");

                var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
                _options = GraphTraversalOptions.Convert(options);

                var scanner = new GraphMetadataScanner();
                _types = scanner.ScanRootType(type, RelationTraversalMode.All, Math.Max(_options.LevelsUp, _options.LevelsDown));
                
                await Task.Run(async () => await GoJarvis());
                await DebouncedReRunLayout();
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        private async Task DebouncedReRunLayout()
        {
            _layoutCancellationTokenSource?.Cancel();
            _layoutCancellationTokenSource?.Dispose();
            _layoutCancellationTokenSource = new System.Threading.CancellationTokenSource();

            var token = _layoutCancellationTokenSource.Token;

            try
            {
                await Task.Delay(1, token);

                await InvokeAsync(StateHasChanged);

                if (_tracker != null)
                {
                    await Task.Run(async () =>
                    {
                        token.ThrowIfCancellationRequested();
                        await ProcessJarvisDiagram(token);
                    }, token);
                }
            }
            catch (TaskCanceledException)
            {
                return;
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    await InvokeAsync(() =>
                    {
                        StateHasChanged();
                    });
                }
            }
        }
        private async Task ProcessJarvisDiagram(CancellationToken token)
        {
            var finalNodes = _tracker.Nodes; // GetFinalExecutionNodes(_tracker);
            var diagram = DiagramBuilder.CreateDiagramFromCLRGraphTables(finalNodes, W.UI.Appearance.ClrDiagramTheme == SqlEditorTheme.Light);

            var size = await JS.InvokeAsync<ElementSize>("getElementSize", _diagramContainer);
            var width = ActiveDiagram3?.Container?.Width ?? size.Width;
            var height = ActiveDiagram3?.Container?.Height ?? size.Height;

            if (W.UI.ClrDiagram.ActiveParameters == null)
            {
                W.UI.ClrDiagram.ApplyPreset(LayoutPresetType.JEO);
            }
            else
            {
                W.UI.ClrDiagram.ActiveParameters.CanvasWidth = width;
                W.UI.ClrDiagram.ActiveParameters.CanvasHeight = height;
            }

            var parameters = W.UI.ClrDiagram.ActiveParameters;
            parameters?.DiagramType = DiagramType.Clr;
            token.ThrowIfCancellationRequested();

            await DiagramBuilder.ApplyLayoutShape(diagram, parameters, W.UI.ClrDiagram.LayoutShape, width, height);

            token.ThrowIfCancellationRequested();

            await InvokeAsync(() =>
            {
                if (ActiveDiagram3 != null)
                {
                    ActiveDiagram3.Links.Clear();
                    ActiveDiagram3.Nodes.Clear();

                    foreach (var node in diagram.Nodes) ActiveDiagram3.Nodes.Add(node);
                    foreach (var link in diagram.Links) ActiveDiagram3.Links.Add(link);

                    DiagramBuilder.SetViewport(ActiveDiagram3, W.UI.ClrDiagram.DiagramZoom, 50, 180);
                    ActiveDiagram3.Refresh();
                }
                else
                {
                    ActiveDiagram3 = diagram;
                    ActiveDiagram3.RegisterComponent<GraphTypeNodeModel, ClrTableNode>();
                    ActiveDiagram3.SelectionChanged += OnDiagramSelectionChanged;
                    DiagramBuilder.SetViewport(ActiveDiagram3, W.UI.ClrDiagram.DiagramZoom, 50, 180);
                    ActiveDiagram3.Refresh();
                }
            });
        }
        #endregion

        #region Themes
        public async Task ApplySqlTheme()
        {
            if (DiagramBackgroundColor != "#DFF2FC" || DiagramStyle != "")
            {
                DiagramBackgroundColor = "#DFF2FC";
                DiagramStyle = "";
                await InvokeAsync(StateHasChanged);
            }
            await Task.CompletedTask;
        }
        private async Task ApplyAs400Theme()
        {
            if (DiagramBackgroundColor != "black" || DiagramStyle != "")
            {
                DiagramBackgroundColor = "black";
                DiagramStyle = "";
                await InvokeAsync(StateHasChanged);
            }
            await Task.CompletedTask;
        }
        private async Task OnThemeChange(SqlEditorTheme sqlEditorTheme)
        {
            if (W.UI.Appearance.IsSchemaLoaded && sqlEditorTheme == SqlEditorTheme.AS400)
            {
                await ApplyAs400Theme();
            }
            else if (sqlEditorTheme == SqlEditorTheme.Light)
            {
                await ApplySqlTheme();
            }
            W.NotifyMainLayoutStateChanged();
        }
        #endregion

        #region Events
        private async Task OnDiagramLayoutShapeChanged(object shape)
        {
            await OnDiagramSettingChanged.InvokeAsync();
        }
        private void OnDiagramSelectionChanged(SelectableModel model)
        {
            if (model is GraphTypeNodeModel clickedTable)
            {
                DiagramBuilder.HandleClusterSelection(ActiveDiagram3, clickedTable);
            }
        }
        private async Task OnPresetChanged(object selectedPreset)
        {
            if (selectedPreset is LayoutPresetType preset)
            {
                W.UI.ClrDiagram.ApplyPreset(preset);
                await DebouncedReRunLayout();
            }
        }
        private async Task ExportDiagram()
        {
            if (ActiveDiagram3 == null) { return; }
            byte[] fileBytes = VisioDiagramExporter.Export(ActiveDiagram3);

            // 2. Convert to a Base64 string directly in C# to safely feed into JS 
            // (This protects against SignalR byte-array fragmentation)
            var base64Data = Convert.ToBase64String(fileBytes);

            await JS.InvokeVoidAsync("downloadBase64File", "application/vnd.ms-visio.drawing", base64Data, "Diagram.vsdx");
        }
        private async Task OnDiagramZoomChanged(double value)
        {
            if (ActiveDiagram3 == null) { return; }
            DiagramBuilder.SetViewport(ActiveDiagram3, Math.Abs(value));
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Toggle
        private void ToggleDiagramSidebar()
        {
            W.UI.Appearance.IsSidebarExpandedClrDiagram = !W.UI.Appearance.IsSidebarExpandedClrDiagram;
        }
        private async Task TogglePaneExpansionFullScreen()
        {
            W.UI.Appearance.IsPaneFullScreenResults = !W.UI.Appearance.IsPaneFullScreenResults;
            var isFullscreen = await JS.InvokeAsync<bool>("eval", "document.fullscreenElement != null");

            if (isFullscreen)
            {
                await JS.InvokeVoidAsync("toggleElementFullscreen", queryResultsPaneDiv, false);
            }
            else
            {
                await JS.InvokeVoidAsync("toggleElementFullscreen", queryResultsPaneDiv, true);
            }
        }
        #endregion

        #region Settings
        private async Task HandleRailItemClick(ToolRailItem item)
        {
            switch (item.Key)
            {
                case "options":
                    ToggleDiagramSidebar();
                    break;
                case "visio":
                    await ExportDiagram();
                    break;
                case "svg":
                    if (ActiveDiagram3 == null) { return; }
                    var data = SvgDiagramExporter.Export(ActiveDiagram3);
                    var base64Data = Convert.ToBase64String(data);
                    await JS.InvokeVoidAsync("downloadBase64File", "image/svg+xml", base64Data, "Diagram.svg");
                    break;
            }
        }
        #endregion

        public async Task GoJarvis()
        {
            var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
            _options = GraphTraversalOptions.Convert(options);
            //_options.ExecutionPlanStrategy = new GraphExecutionPlanStrategy()
            //{
            //    StrategyName = "Jarvis Execution Plan Discovery",
            //    DiscoveryMode = GraphDiscoveryMode.WideNetExtended,
            //    EdgePolicy = new GraphEdgeSelectionPolicy
            //    {
            //        SortByIndexWeight = true,
            //        FilterUnindexedHazards = _options.StrictIndexMatchingOnly,
            //    },

            //    PostTraversalCompression = (tracker) =>
            //    {
            //        // Do not touch! Kills Diagrams
            //        if (!_options.EnforceStrictLeafCollapse) return;

            //        // PHASE 2: Trim the fat using our strategy compression pass!
            //        // Group all discovered nodes by their physical table ID
            //        var tableGroups = tracker.Nodes
            //            .Where(n => n.Direction != GraphTraversalDirection.Root)
            //            .GroupBy(n => n.TypeOID)
            //            .ToList();

            //        // Do not touch! Kills Diagrams
            //        var parentIds = tracker.Nodes.Where(n => n.Parent != null).Select(n => n.Parent.Id).ToHashSet();

            //        foreach (var group in tableGroups)
            //        {
            //            if (group.Count() > 1)
            //            {
            //                // In CLR graphs, rank paths by shortest Depth, then prefer non-nullable references, then Ordinal
            //                var optimalNode = group
            //                    .Select(node =>
            //                    {
            //                        int totalPathPenalty = 0;
            //                        var current = node;
            //                        while (current?.Relationship != null)
            //                        {
            //                            // Optional penalty for nullable reference hops vs required properties
            //                            totalPathPenalty += current.Relationship.IsNullable ? 2 : 1;
            //                            current = current.Parent;
            //                        }
            //                        return (Node: node, Depth: node.Depth, PathPenalty: totalPathPenalty);
            //                    })
            //                    .OrderBy(tuple => tuple.PathPenalty)
            //                    .ThenBy(tuple => tuple.Depth)
            //                    .Select(tuple => tuple.Node)
            //                    .First();

            //                // Cleanly remove any redundant duplicate nodes
            //                foreach (var redundantNode in group)
            //                {
            //                    if (redundantNode != optimalNode)
            //                    {
            //                        // Do not touch! Kills Diagrams
            //                        //if (redundantNode != optimalNode && !parentIds.Contains(redundantNode.Id)) tracker.Nodes.Remove(redundantNode);
            //                        tracker.Nodes.Remove(redundantNode);
            //                    }
            //                }
            //            }
            //        }
            //    }
            //};

            var type = _types.Where(v => v.Namespace == $"JEO3.{W.SelectedTable.SchemaName}" && v.Name == W.SelectedTable.Name).FirstOrDefault();
            _tracker = new GraphDiagramGenerator().Generate(type, _options);
        }
        public List<GraphQueryTable> GetFinalExecutionNodes(GraphQueryTracker result)
        {
            var allNodes = result.Nodes;
            if (allNodes == null || !allNodes.Any())
                return [];

            var activeGraph = DiagramBuilder.BuildActiveGraph(result);
            var sourceNodeIdsWithChildren = activeGraph.Edges.Select(edge => edge.SourceNodeId).ToHashSet();
            var terminalLeafNodes = activeGraph.Nodes.Where(node => !sourceNodeIdsWithChildren.Contains(node.NodeId)).ToList();
            var activePathNodeIds = new HashSet<Guid>();

            foreach (var leaf in terminalLeafNodes)
            {
                var current = leaf;
                activePathNodeIds.Add(current.NodeId);

                while (true)
                {
                    var incomingEdge = activeGraph.Edges.FirstOrDefault(edge => edge.TargetNodeId == current.NodeId);
                    if (incomingEdge == null)
                        break;

                    var parentNode = activeGraph.Nodes.FirstOrDefault(node => node.NodeId == incomingEdge.SourceNodeId);
                    if (parentNode == null)
                        break;

                    activePathNodeIds.Add(parentNode.NodeId);
                    current = parentNode;
                }
            }

            return allNodes.Where(node => activePathNodeIds.Contains(node.Id)).ToList();
        }
    }
}