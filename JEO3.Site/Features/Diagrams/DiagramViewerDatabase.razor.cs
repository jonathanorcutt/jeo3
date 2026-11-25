using Blazor.Diagrams;
using JEO3.Diagrams;
using JEO3.Diagrams.Export;
using JEO3.Generation.Models;
using JEO3.Logging;
using JEO3.Schema;
using JEO3.Site.Components.Database;
using JEO3.Site.Components.Navigation;
using JEO3.Site.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace JEO3.Site.Dashboard
{
    public partial class DiagramViewerDatabase : IDisposable
    {
        #region Properties
        [Inject] private WSWorkspace W { get; set; } = new();
        [Parameter] public EventCallback OnDiagramSettingChanged { get; set; }

        // Diagram Singletons
        public BlazorDiagram? ActiveDiagram2 { get; set; }
        private ElementReference queryResultsPaneDiv;
        private CancellationTokenSource? _layoutCancellationTokenSource;
        private bool isRendered;
        private string DiagramStyle { get; set; } = "";
        private string DiagramBackgroundColor { get; set; } = "rgba(0,0,0,.9)";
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
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                isRendered = true;

                if (W.SelectedTable != null && W.SelectedTable.DatabaseName != null)
                {
                    var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
                    
                    await ReloadDiagram(W.SelectedTable, options);
                }
                StateHasChanged();
            }
        }
        private async void HandleStateChanged()
        {
            await InvokeAsync(StateHasChanged);
        }
        protected override void OnParametersSet()
        {
            if (ActiveDiagram2 == null && W.Result.DiagramResultDatabase != null && isRendered && W.UI.Appearance.IsSchemaLoaded)
            {
                var dmg = DiagramBuilder.CreateDiagramFromQueryTablesFull(W.Result.DiagramResultDatabase.ExecutionNodes, W.UI.Appearance.ERDiagramTheme == SqlEditorTheme.Light);
                ActiveDiagram2 = dmg;
                ActiveDiagram2?.RegisterComponent<TableNodeModel, ErTableNode>();
                DiagramBuilder.SetViewport(ActiveDiagram2, W.UI.ERDiagram.DiagramZoom, 50, 100);
                ActiveDiagram2?.Refresh();
            }
        }
        public void Dispose()
        {
            if (W != null)
            {
                W.OnDashboardStateChanged -= HandleStateChanged;
            }

            _layoutCancellationTokenSource?.Cancel();
            _layoutCancellationTokenSource?.Dispose();
        }

        #endregion

        #region Load Diagram
        public async Task ReloadDiagram(ITable graphTable, QueryGenerationOptions options)
        {
            if (isRendered == false) { return; }

            try
            {
                options.Traversal.EnforceStrictness();

                //var gen = new DiagramDrivenGraphGenerator();
                //// Offload diagram generation to back to dashboard for global set as referenced in a few charts
                //W.Result.DiagramResultDatabase = await Task.Run(() => gen.Generate(graphTable, options));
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

                if (W.Result.DiagramResultDatabase != null)
                {
                    await Task.Run(async () =>
                    {
                        token.ThrowIfCancellationRequested();
                        await ProcessDatabaseDiagram(token);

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
        private async Task ProcessDatabaseDiagram(CancellationToken token)
        {
            // Extract the raw execution nodes
            var finalNodes = W.Result.DiagramResultDatabase.GetFinalExecutionNodes();
            var diagram = DiagramBuilder.CreateDiagramFromQueryTablesFull(finalNodes, W.UI.Appearance.ERDiagramTheme == SqlEditorTheme.Light);

            var width = ActiveDiagram2?.Container?.Width ?? 1570;
            var height = ActiveDiagram2?.Container?.Height ?? 870;

            // 2. Build the structural graph model to access Depth and Lineage
            var activeGraph = DiagramBuilder.BuildActiveGraph(W.Result.DiagramResultDatabase.Tracker);

            var parameters = W.UI.ERDiagram.ActiveParameters ?? new ERParameters();
            parameters.CanvasWidth = width;
            parameters.CanvasHeight = height;
            parameters.DiagramType = DiagramType.Er;

            token.ThrowIfCancellationRequested();

            // Pass the activeGraph alongside the diagram so ER2 can use real tracking depths and parents!
            await DiagramBuilder.ApplyGraphShapeLayoutER2(diagram, activeGraph, new ERParameters()
            {
                CanvasHeight = height,
                CanvasWidth = width,
                DiagramType = DiagramType.Er,
                IdealDistance = 250,
                ParentChildSpacing = 30,
                SiblingSpacing = 350
            });

            // ER By Default So Dont Run, Doesnt Come Out Right
            if (W.UI.ERDiagram.LayoutShape != GraphLayoutShape.EntityRelation)
            {
                await DiagramBuilder.ApplyLayoutShape(diagram, parameters, W.UI.ERDiagram.LayoutShape, width, height);
            }

            token.ThrowIfCancellationRequested();

            await InvokeAsync(() =>
            {
                if (ActiveDiagram2 != null)
                {
                    ActiveDiagram2.Links.Clear();
                    ActiveDiagram2.Nodes.Clear();

                    foreach (var node in diagram.Nodes) ActiveDiagram2.Nodes.Add(node);
                    foreach (var link in diagram.Links) ActiveDiagram2.Links.Add(link);

                    DiagramBuilder.SetViewport(ActiveDiagram2, W.UI.ERDiagram.DiagramZoom, 50, 100);
                    ActiveDiagram2.Refresh();
                }
                else
                {
                    ActiveDiagram2 = diagram;
                    ActiveDiagram2.RegisterComponent<TableNodeModel, ErTableNode>();
                    DiagramBuilder.SetViewport(ActiveDiagram2, W.UI.ERDiagram.DiagramZoom, 50, 100);
                    ActiveDiagram2.Refresh();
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
        private async Task OnPresetChanged(object selectedPreset)
        {
            if (selectedPreset is LayoutPresetType preset)
            {
                W.UI.ERDiagram.ApplyPreset(preset);
                await DebouncedReRunLayout();
            }
        }
        private async Task ExportDiagram()
        {
            if (ActiveDiagram2 == null) { return; }
            byte[] fileBytes = VisioDiagramExporter.Export(ActiveDiagram2);

            // 2. Convert to a Base64 string directly in C# to safely feed into JS 
            // (This protects against SignalR byte-array fragmentation)
            var base64Data = Convert.ToBase64String(fileBytes);

            await JS.InvokeVoidAsync("downloadBase64File", "application/vnd.ms-visio.drawing", base64Data, "Diagram.vsdx");
        }
        private async Task OnDiagramZoomChanged(double value)
        {
            if (ActiveDiagram2 == null) { return; }
            DiagramBuilder.SetViewport(ActiveDiagram2, Math.Abs(value));
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Toggle
        private void ToggleDiagramSidebar()
        {
            W.UI.Appearance.IsSidebarExpandedERDiagram = !W.UI.Appearance.IsSidebarExpandedERDiagram;

            var optionsItem = _railItems.FirstOrDefault(i => i.Key == "options");
            if (optionsItem != null)
            {
                optionsItem.IsActive = W.UI.Appearance.IsSidebarExpandedERDiagram;
            }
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
                    if (ActiveDiagram2 == null) { return; }
                    var data = SvgDiagramExporter.Export(ActiveDiagram2);
                    var base64Data = Convert.ToBase64String(data);
                    await JS.InvokeVoidAsync("downloadBase64File", "image/svg+xml", base64Data, "Diagram.svg");
                    break;
            }
        }
        #endregion
    }
}