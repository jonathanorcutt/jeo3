using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using JEO3.Code;
using JEO3.Compiler;
using JEO3.Contracts;
using JEO3.Extensions;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Logging;
using JEO3.Monitor;
using JEO3.Providers;
using JEO3.Schema;
using JEO3.Site.Components;
using JEO3.Site.Components.Charting;
using JEO3.Site.Extensions;
using JEO3.Site.Infrastructure;
using JEO3.Site.Models;
using JEO3.Site.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using Radzen.Documents.Markdown;

namespace JEO3.Site.Dashboard
{
    public partial class Dashboard : IDisposable
    {
        #region Properties

        [Inject] private WSWorkspace W { get; set; } = new();
        [Inject] private LoadProgress Progress { get; set; }
        [Inject] private IJSRuntime JS { get; set; }
        [Inject] private NavigationManager UriHelper { get; set; }
        [Inject] private DialogService DialogService { get; set; }
        [Inject] private IOptions<MonitorSettings> MonitorOptions { get; set; }
        [Inject] private RuntimeInitialization Runtime { get; set; } = default!;
        [Inject] private ConnectionService ConnectionService { get; set; }
        [Inject] private ICacheService SchemaService { get; set; }
        [Inject] private IMonitorChartDataService DataService { get; set; } = default!;
        [Inject] private IVisitorLogService VisitorLogService { get; set; } = default!;

        [Parameter]
        [SupplyParameterFromQuery]
        public string? View { get; set; } = "";

        // Components
        private QueryEditor queryEditor;
        private SQLCodeGen sqlCodeGen;
        private DiagramViewerDatabase diagramViewer;
        private DiagramViewerJarvis diagramViewer2;
        private DiagramViewerCLR diagramViewer3;
        private CubeDatabase3D _cubesDatabase;
        private GenericEditor _databaseGraphTableAEditor;
        private GenericEditor _databaseGraphTableBEditor;
        private DashboardNav _nav;

        // Flags
        private bool _rendered { get; set; }
        private bool _connectionsChecked { get; set; }

        // Default Database Properties 
        private const string _defaultSelectedTableName = "salesorderdetail"; // AW2025
        private const string _defaultConnectionStringName = "adventureworks"; // enterprisetorture, adventureworks, sportsdb, graphtorture, graphintelligence, monitor, wwi

        // Main Chart Tracker
        private IQueryTracker _tracker => W.Result.DiagramResultDatabase?.Tracker;
        private IQueryTable _root => _tracker?.Root?.Table?.Columns?.Count > 0 && _tracker?.Nodes?.Count > 0 ? _tracker?.Root : null;
        private IReadOnlyList<IQueryTable> _nodes => _tracker?.Root?.Table?.Columns?.Count > 0 && _tracker?.Nodes?.Count > 0 ? _tracker?.Nodes : null;

        // Charts
        private List<ITable> _treeTables { get; set; } = new();
        private Assembly _assembly { get; set; }

        // Database 3D Graph
        private QueryGenerationResult _resultA;
        private QueryGenerationResult _resultB;
        private const string _graphDatabasePaneDefaultSize = "320px";
        private string _graphDatabasePaneSize = _graphDatabasePaneDefaultSize;
        private bool _graphDatabaseCollapsed = true;

        // Context Menu
        private string _codeGenSql = "Click Run";
        private bool _codeGenUseAscii = true;

        #endregion

        #region Initialization
        protected override async Task OnInitializedAsync()
        {
            if (W.Context != null) return;
            W.OnMainLayoutStateChanged -= OnGlobalWorkspaceUpdated;
            W.OnMainLayoutStateChanged += OnGlobalWorkspaceUpdated;

            if (!_connectionsChecked)
            {
                Progress.Begin(("Checking Connections", 1), ("Loading Database Metadata", 4), ("Generating Schema Metrics", 4), ("Generating CLR Assembly", 3), ("Initializing Middle-Out Compression", 1), ("Hooking Up API", 1));
                await Task.Yield();
                Progress.Report("Checking Connections", 0, "Validating connection settings");
                _connectionsChecked = true;
                if (System.Configuration.ConfigurationManager.ConnectionStrings.Count == 0) throw new Exception("Exception: No Connection Strings.");
            }

            var defaultConn = ConnectionService.ConnectionSettings.FirstOrDefault(v => v.Name.Equals(View ?? _defaultConnectionStringName, StringComparison.OrdinalIgnoreCase));
            var prov = defaultConn?.ToDatabaseProvider();
            if (prov == null) { Progress.Complete(); UriHelper.NavigateTo("/not-found"); return; }
            Progress.Report("Checking Connections", 1, defaultConn!.Name);
            var key = defaultConn.Name;

            try
            {
                await Progress.StageAsync("Loading Database Metadata", async () => { var context = await Runtime.GetOrCreateAsync($"schema:{key}", () => SchemaService.GetDatabaseSchemaAsync(prov)); W.LoadSchemaContext(context, prov); }, "Reading schema");
                if (W.Result.Databars == null)
                {
                    await Progress.StageAsync("Generating Schema Metrics", async () => await PopulateDatabarsGrids());
                }
                if (_assembly == null)
                {
                    await Progress.StageAsync("Generating CLR Assembly", async () => { var ctx = W.Context; var bars = W.Result.Databars.Results; _assembly = await Runtime.GetOrCreateAsync($"clr:{key}", () => Task.Run(() => CompileClr(ctx, bars))); });
                }
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); }

            Progress.Report("Initializing Middle-Out Compression", 1, "Traversing topology");
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                // Check Mobile Device
                var isMobile = await JS.InvokeAsync<bool>("isMobileDevice", 768);
                if (isMobile)
                {
                    UriHelper.NavigateTo("/mobile", replace: true);
                }

                Progress.Report("Hooking Up API", 0, "Selecting default table");
                try
                {
                    var defaultTbl = W.UI.Grids.Core.Tables.FirstOrDefault();
                    // Send Some Data To The Data Display Tab
                    ITable? tbl = W.UI.Grids.Core.Tables.FirstOrDefault(v => v.Name.ToLower() == _defaultSelectedTableName) ?? defaultTbl;

                    // AW Only
                    if (tbl != null)
                    {
                        await SelectedTableChanged(tbl);
                    }

                    _resultA = W.Result.Databars.Results.OrderByDescending(v => v.Tracker?.Nodes?.Count)?.FirstOrDefault();

                    // Set Monaco Theme
                    await this.SetTheme();
                }
                catch (Exception ex)
                {
                    await ExceptionUtility.LogExceptionAsync(ex);
                }
                finally
                {
                    Trace.WriteLine($"DASHBOARD LOADED!");
                    Progress.Report("Hooking Up API", 0.5, "Starting data service");
                    await DataService.EnsureStartedAsync();
                    Progress.Complete();
                    LogVisit();
                    _rendered = true;
                    await InvokeAsync(StateHasChanged);
                }
            }
        }
        private async Task LogVisit()
        {
            var provider = DatabaseProvider.From(MonitorOptions.Value.ProviderName, MonitorOptions?.Value?.ConnectionString);
            await VisitorLogService.LogVisitAsync(provider, UriHelper.ToBaseRelativePath(UriHelper.BaseUri));
        }
        private static Assembly CompileClr(DatabaseContext ctx, List<QueryGenerationResult> bars)
        {
            var settings = new CodeGenerationSettings() { IncludeTableKeyAttributes = true, IncludeParentNavigationProperties = true, IncludeParentNavigationPropertyAttribute = true };
            return new CodeCompiler().Compile(new CodeContextGenerator(ctx, bars, settings).Generate());
        }
        public void Dispose()
        {
            if (W != null)
            {
                W.OnMainLayoutStateChanged -= OnGlobalWorkspaceUpdated;
            }
        }
        #endregion

        #region Monaco
        private async Task SetTheme()
        {
            var as400Theme = GetTheme();

            // Define the theme payload in JS and force the switch
            await JS.InvokeVoidAsync("monacoInterop.defineAndSetTheme", "as400", as400Theme);
        }
        private MonacoThemeData GetTheme()
        {
            return new MonacoThemeData
            {
                Base = "vs-dark",
                Inherit = true,
                Colors = new Dictionary<string, string>
                {
                    { "editor.background", "#000000" },
                    { "editor.foreground", "#00FF00" },
                    { "editorCursor.foreground", "#00FF00" },
                    { "editor.lineHighlightBackground", "#000000" }
                },
                Rules = new List<MonacoTokenRule>
                {
                    new MonacoTokenRule { Token = "", Foreground = "00FF00" }
                }
            };
        }
        #endregion

        #region Global Events
        private async void OnGlobalWorkspaceUpdated()
        {
            await SelectedTableChanged(W.SelectedTable);
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Query Editor
        private async Task GenerationSettingChanged()
        {
            await this.SelectedTableChanged(W.SelectedTable);
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Grid Events
        // ************************************************************
        public async Task SelectedTableChanged(ITable selectedTable)
        {
            if (W.UI.Settings == null || selectedTable == null || !W.UI.Settings.FlagAutoGenerateQueries) return;
            W.UI.Appearance.IsShowingPageLoadAsciiArt = W.UI.Appearance.IsShowingPageLoadAsciiArt && W.UI.Appearance.IsMonacoEditorReady ? false : W.UI.Appearance.IsShowingPageLoadAsciiArt;
            W.UI.Appearance.IsQueryBusy = true;

            try
            {
                await PacManimation();

                // If Selected Table Has Changed, Reset the options so we dont go berserk if this is a highly connected table
                var selectedTableChanged = W.SelectedTable == null || selectedTable != W.SelectedTable;
                W.SelectTable(selectedTable);

                // Run Engine
                var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
                var gen = new DiagramDrivenGraphGenerator();

                // Set Database Result here - Other components / charts reference it.
                // And with main vertical nav tab control rendermode set to Server...
                // Doesnt reload diagram in component until Diagram tab opened. Revisit...
                W.Result.DiagramResultDatabase = await Task.Run(() => gen.Generate(selectedTable, options));

                // 3D Graph Update
                await GraphTableChanged(selectedTable);

                if (W.UI.Appearance.IsSchemaLoaded)
                {
                    if (diagramViewer != null && W.UI.Nav.SelectedView == NavViewType.EntityRelationDiagram)
                    {
                        await diagramViewer.ReloadDiagram(selectedTable, options);
                    }
                    if (diagramViewer3 != null && W.UI.Nav.SelectedView == NavViewType.ClrDiagram)
                    {
                        await diagramViewer3.ReloadDiagram();
                    }
                    if (diagramViewer2 != null && W.UI.Nav.SelectedView == NavViewType.NodeDiagram)
                    {
                        await diagramViewer2.ReloadDiagram(selectedTable, options);
                    }
                    if (queryEditor != null && W.UI.Appearance.IsMonacoEditorReady && W.UI.Nav.SelectedView == NavViewType.EntityRelationDiagram)
                    {
                        gen = new DiagramDrivenGraphGenerator();
                        var jarvisResult = gen.Generate(selectedTable, options);
                        if (jarvisResult == null) return;
                        jarvisResult.Coverage = CoverageCalculator.CalculateCoverage(selectedTable, W.Context.Tables, W.Context.Relations);
                        W.Result.QueryEditorResult = jarvisResult;
                        //W.UI.Grids.ActiveConstraints = jarvisResult.ExecutionNodes.ToGraphRelationConstraintList();

                        await queryEditor.UpdateEditorQuery(jarvisResult.GeneratedQuery);
                    }
                    //+"\r\n\r\n" + "-- GPT: " + selectedTable.Name + "\r\n\r\n--" + string.Join("\r\n", jarvisResult.Tracker.Events.OrderBy(v => v.Timestamp).Select(v => $"-- Time: {v.Timestamp.ToShortTimeString()} - Depth: {v.Depth} Direction: {v.Direction} From: {v.FromTableId} To: {v.ToTableId} Relation: {v.RelationId} Reason: {v.Reason}").ToList()));
                }
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
            finally
            {
                if (W?.UI?.Appearance != null)
                {
                    W.UI.Appearance.IsQueryBusy = false;
                    var nodeCount = W.Result.QueryEditorResult?.Tracker?.Nodes?.Count;
                    const int limit = 300;
                    if (nodeCount > limit && W.UI.Nav.SelectedView == NavViewType.EntityRelationDiagram)
                    {
                        await DialogService.Confirm($"You are getting close to the pre-defined traversal limits ({nodeCount} / {limit} nodes). Proceed with caution", "WARNING!");
                    }
                }

                //await SelectTop1000(selectedTable);
                W.NotifyDashboardStateChanged();
            }
        }
        #endregion

        #region Databars
        private async Task PopulateDatabarsGrids()
        {
            var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
            options.Formatting.AdvancedAnnotations = AnnotationVerbosity.None;
            var results = await W.Context.GetAllTablesResult(options, new());

            W.Result.Databars = new DataBarViewModel(W.Context, results.ToList());
            await W.Result.Databars.Populate();

            // Treemap
            _treeTables = W.Context.Tables.ToList();
        }
        private async Task DrillDownTableSelected(object x)
        {
            if (typeof(int).IsAssignableFrom(x?.GetType()) == false) { return; }
            var table = W.UI.Grids.Core.Tables.FirstOrDefault(v => v.ObjectId == (int)x);
            if (table != null)
            {
                await SelectedTableChanged(table);
            }
        }
        private async Task HandleTableGridDrillDown((object? Id, string? Name) args)
        {
            if (args.Id == null || typeof(int?).IsAssignableFrom(args.Id.GetType()) == false) { return; }
            await HandleDrillDown((int?)args.Id);
        }
        private async Task HandleDrillDown(int? id)
        {
            if (id == null) { return; }
            var table = W.UI.Grids.Core.Tables.FirstOrDefault(v => v.ObjectId == id);
            if (table == null) { return; }
            W.SelectTable(table);
            await this.SelectedTableChanged(table);
        }
        #endregion

        #region Navigation
        private async Task OnNavigation()
        {
            W.NotifyDashboardStateChanged();
            await InvokeAsync(StateHasChanged);
        }
        private async Task OnNavigationToggled()
        {
            W.UI.Appearance.IsNavigationExpanded = !W.UI.Appearance.IsNavigationExpanded;
            await InvokeAsync(StateHasChanged);
        }
        private async Task LandingNavigate((NavType, NavViewType) type)
        {
            if (type.Item2 == NavViewType.ObjectExplorer)
            {
                W.UI.Nav.ShowObjectExplorerPane = true;
            }
            else if (type.Item2 == NavViewType.QueryGeneration)
            {
                await _nav.SetCurrentView(NavType.Diagrams, NavViewType.EntityRelationDiagram);
            }
            else
            {
                await _nav.SetCurrentView(type.Item1, type.Item2);
            }
        }
        #endregion

        #region Context Menu
        private async Task ArchiveGeneratorSelected(GenerationMethod method)
        {
            var selectedTable = W.SelectedTable;

            // Run Engine
            var options = W.UI.Settings.ToGenerationOptions(W.UI.Grids.ActiveConstraints);
            QueryGenerationResult jarvisResult = null;// = await GenerationService.GoJarvis(selectedTable, options);

            switch (method)
            {
                case GenerationMethod.PlanDrivenExecution:
                    jarvisResult = new PlanDrivenQueryGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.FullGraph:
                    jarvisResult = new FullGraphGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.RootSplit:
                    jarvisResult = new RootSplitGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.UpThenDown:
                    jarvisResult = new UpThenDownGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.ExtendedDiscovery:
                    jarvisResult = new ExtendedDiscoveryCompressionGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.Backtracking:
                    jarvisResult = new BacktrackingSymmetricGenerator().Generate(selectedTable, options);
                    break;
                case GenerationMethod.JEO3:
                    jarvisResult = new JEO3Generator().Generate(selectedTable, options);
                    break;
                default:
                    break;
            }
            if (jarvisResult == null) return;
            jarvisResult.Coverage = CoverageCalculator.CalculateCoverage(selectedTable, W.Context.Tables, W.Context.Relations);
            W.Result.QueryEditorResult = jarvisResult;

            if (diagramViewer != null)
            {
                await diagramViewer.ReloadDiagram(selectedTable, options);
            }
            if (diagramViewer2 != null)
            {
                await diagramViewer2.ReloadDiagram(selectedTable, options);
            }
            if (queryEditor != null)
            {
                try
                {
                    await queryEditor.UpdateEditorQuery(jarvisResult.GeneratedQuery);
                }
                catch (Exception ex) { }
            }
        }
        private async Task TreeObjectSelectedToEditor((DatabaseObjectType, string) item)
        {
            _codeGenSql = item.Item2;
            _codeGenUseAscii = false;
            if (W.UI.Nav.SelectedView != NavViewType.GenerateSqlCode)
            {
                await _nav.SetCurrentView(NavType.GenerateCode, NavViewType.GenerateSqlCode);
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await sqlCodeGen.WriteSqlToEditor(_codeGenSql);
            }
        }
        #endregion

        #region Charts
        private static IReadOnlyList<string> MetricNames => GetTableCaps().Keys.ToList();
        private double GetContourNormalizedMetric(ITable t, string metric)
        {
            double raw = metric switch
            {
                "Columns" => t.Columns.Count,
                "Indexes" => t.Indexes.Count,
                "Foreign Keys" => t.ForeignKeys.Count,
                "Referenced By FKs" => t.ReferencedByForeignKeys.Count,
                "Triggers" => t.Triggers.Count,
                "Check Constraints" => t.CheckConstraints.Count,
                "Parents" => t.ParentRelations.Count,
                "Children" => t.ChildRelations.Count,
                "Statistics" => t.Statistics.Count,
                "Missing Indexes" => t.MissingIndexes.Count,
                _ => 0
            };

            return Math.Min(1.0, raw / GetTableCaps()[metric]);
        }
        private static Dictionary<string, double> GetTableCaps()
        {
            return new()
            {
                ["Columns"] = 50,
                ["Indexes"] = 15,
                ["Foreign Keys"] = 15,
                ["Referenced By FKs"] = 15,
                ["Triggers"] = 10,
                ["Check Constraints"] = 10,
                ["Parents"] = 15,
                ["Children"] = 15,
                ["Statistics"] = 15,
                ["Missing Indexes"] = 10
            };
        }
        #endregion

        #region Database 3D Graph
        private async Task GraphTableChanged(ITable table)
        {
            if (table == null) return;

            var result = W.Result.Databars.Results.FirstOrDefault(v => v.Tracker.Root.Table.ObjectId == table.ObjectId);

            if (result == null) return;

            if (_cubesDatabase?.SelectType == CubeDatabase3D.TableSelectType.A)
            {
                _resultA = result;
                _databaseGraphTableAEditor?.UpdateEditorQuery(_resultA.GeneratedQuery);
            }
            else if (_cubesDatabase?.SelectType == CubeDatabase3D.TableSelectType.B)
            {
                _resultB = result;
                _databaseGraphTableBEditor?.UpdateEditorQuery(_resultB.GeneratedQuery);
            }

            _graphDatabaseCollapsed = false;
            _graphDatabasePaneSize = _graphDatabasePaneDefaultSize;
        }

        // PaneIndex 1 is the Execution Plan pane. Radzen has no CollapsedChanged, so keep our flag in sync here.
        private void OnGraphSplitterExpand(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 1) { _graphDatabaseCollapsed = false; }
        }
        private void OnGraphSplitterCollapse(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 1) { _graphDatabaseCollapsed = true; }
        }
        private void OnGraphSplitterResize(RadzenSplitterResizeEventArgs args)
        {
            // A click on the bar without dragging reports the main pane's untouched 100% (and "200px" as 200%), so ignore it.
            if (args.PaneIndex == 0 && args.NewSize >= 100) { args.Cancel = true; return; }

            // Remember the dragged size, otherwise the next render puts the pane back to its old Size.
            if (args.PaneIndex == 1) { _graphDatabasePaneSize = args.NewSize.ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
        }
        #endregion

        #region Splitters
        private void OnSplitterCollapse(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 0)
            {
                W.UI.Nav.ShowObjectExplorerPane = false;
            }
        }
        private void OnSplitterExpand(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 0)
            {
                W.UI.Nav.ShowObjectExplorerPane = true;
            }
        }
        #endregion

        #region Animations
        private async Task PacManimation()
        {
            if (W.UI.Appearance.IsSchemaLoaded && W.UI.Appearance.IsShowingPageLoadAsciiArt == false)
            {
                await JS.InvokeVoidAsync("bob.play", "JumpEscalation");
                await JS.InvokeVoidAsync("bob.play", "NavigatorClimb");
            }
        }
        #endregion
    }
}
