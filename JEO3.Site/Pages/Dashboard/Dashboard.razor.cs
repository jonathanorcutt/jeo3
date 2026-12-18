using System.Data;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using JEO3.Code;
using JEO3.Compiler;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Extensions;
using JEO3.Generation;
using JEO3.Generation.DDL;
using JEO3.Generation.Models;
using JEO3.Logging;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using JEO3.Schema;
using JEO3.Site.Components;
using JEO3.Site.Components.Charting;
using JEO3.Charts.Schema;
using JEO3.Site.Extensions;
using JEO3.Site.Infrastructure;
using JEO3.Site.Models;
using JEO3.Site.Pages.Dashboard.Models;
using JEO3.Site.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PanoramicData.ECharts;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Site.Dashboard
{
    public partial class Dashboard : IDisposable
    {
        #region Properties

        [Inject] private WSWorkspace W { get; set; } = new();
        [Inject] private RuntimeInitialization Runtime { get; set; } = default!;
        [Inject] private IJSRuntime JS { get; set; }
        [Inject] private DialogService DialogService { get; set; }
        [Inject] private NavigationManager UriHelper { get; set; }
        [Inject] private ConnectionService ConnectionService { get; set; }
        [Inject] private ISchemaCacheService SchemaService { get; set; }
        [Inject] private IMonitorChartDataService DataService { get; set; } = default!;
        [Inject] private LoadProgress Progress { get; set; }

        [Parameter]
        [SupplyParameterFromQuery]
        public string? View { get; set; } = "";

        // Components
        private RadzenSplitter outerSplitter;
        private RadzenSplitter innerSplitter;
        private QueryEditor queryEditor;
        private SQLCodeGen sqlCodeGen;
        private DiagramViewerDatabase diagramViewer;
        private DiagramViewerJarvis diagramViewer2;
        private DiagramViewerCLR diagramViewer3;
        private CubeSchema3D _cubesSchema;
        private CubeTables3D _cubesTables;
        private Landing _landing;
        private DashboardNav _nav;

        private IQueryTable _root =>
            W.Result.DiagramResultDatabase?.Tracker?.Root?.Table?.Columns?.Count > 0
            && W.Result.DiagramResultDatabase.Tracker?.Nodes?.Count > 0 ? W.Result.DiagramResultDatabase.Tracker?.Root : null;
        private IReadOnlyList<IQueryTable> _nodes =>
            W.Result.DiagramResultDatabase?.Tracker?.Root?.Table?.Columns?.Count > 0
            && W.Result.DiagramResultDatabase.Tracker?.Nodes?.Count > 0 ? W.Result.DiagramResultDatabase.Tracker?.Nodes : null;

        // Flags
        private bool _rendered { get; set; }
        private bool _connectionsChecked { get; set; }

        // Charts
        private List<ITable> _treeTables { get; set; } = new();
        private Assembly _assembly { get; set; }

        // Default Database Properties 
        private const string _defaultSelectedTableName = "salesorderdetail"; // AW2025
        private const string _defaultConnectionStringName = "adventureworks"; // enterprisetorture, adventureworks, sportsdb, graphtorture, graphintelligence, monitor, wwi

        // Context Menu
        private string _codeGenSql = string.Empty;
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
                Progress.Begin(("Checking Connections", 1), ("Loading Database Metadata", 4), ("Generating Schema Metrics", 4), ("Generating CLR Assembly", 3), ("Hooking Up API", 1));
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
                    _rendered = true;
                    await InvokeAsync(StateHasChanged);
                }
            }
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
        private async Task GenerateMissingDatabaseIndexesToEditor()
        {
            await GenerateDatabaseIndexesToEditor(true);
        }
        private async Task GenerateAllDatabaseIndexesToEditor()
        {
            await GenerateDatabaseIndexesToEditor(false);
        }
        private async Task GenerateDatabaseIndexesToEditor(bool missingOnly)
        {
            var content = IndexCodeStringGenerator.GetDatabaseMissingIndexesSql(W.Context, W.Result.QueryEditorResult, missingOnly);
            await queryEditor.UpdateEditorQuery(content);
        }
        private async Task GenerateSQLProceduresToEditor()
        {
            var sql = ProcedureCodeGenerator.GenerateProcedures(W.SelectedTable) + Environment.NewLine;
            var idxGen = IndexCodeStringGenerator.GetDatabaseMissingIndexesSql(W.Context, W.Result.QueryEditorResult);
            string content = "-- Generated Procedures:" + Environment.NewLine + sql + Environment.NewLine +
                "-- Generated Query:" + Environment.NewLine + W.Result.QueryEditorResult.GeneratedQuery + Environment.NewLine +
                "-- " + Environment.NewLine + idxGen + Environment.NewLine;
            await queryEditor.UpdateEditorQuery(content);
        }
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
