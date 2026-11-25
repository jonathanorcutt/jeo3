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

        [Parameter]
        [SupplyParameterFromQuery]
        public string? View { get; set; } = "";
        [Inject] private IJSRuntime JS { get; set; }
        [Inject] private DialogService DialogService { get; set; }
        [Inject] private NavigationManager UriHelper { get; set; }
        [Inject] private WSWorkspace W { get; set; } = new();
        [Inject] private ConnectionService ConnectionService { get; set; }
        [Inject] private ISchemaCacheService SchemaService { get; set; }
        [Inject] private IMonitorChartDataService DataService { get; set; } = default!;
        [Inject] private LoadProgress Progress { get; set; }

        // Components
        private RadzenSplitter outerSplitter;
        private RadzenSplitter innerSplitter;
        private QueryEditor queryEditor;
        private DiagramViewerDatabase diagramViewer;
        private DiagramViewerJarvis diagramViewer2;
        private DiagramViewerCLR diagramViewer3;
        private CubeSchema3D _cubesSchema;
        private CubeTables3D _cubesTables;
        private Landing _landing;

        // Flags
        private bool _rendered { get; set; }

        // Charts
        private List<ITable> _treeTables { get; set; } = new();
        private Assembly _assembly { get; set; }

        // Default Database Properties 
        private const string _defaultSelectedTableName = "salesorderdetail"; // AW2025
        private const string _defaultConnectionStringName = "adventureworks"; // enterprisetorture, adventureworks, sportsdb, graphtorture, graphintelligence, monitor, wwi

        #endregion

        #region Initialization
        protected override async Task OnInitializedAsync()
        {
            W.OnMainLayoutStateChanged += OnGlobalWorkspaceUpdated;
            // Weights are relative. These are guesses: run once, read the "[load]" lines in the Output window, then use the real milliseconds.
            Progress.Begin(("Checking Connections", 1), ("Loading Database Metadata", 4), ("Generating Schema Metrics", 4), ("Generating CLR Assembly", 3), ("Hooking Up API", 1));
            await Task.Yield(); // lets the modal render at 0% before any heavy work starts

            // Stage 1: connections
            Progress.Report("Checking Connections", 0, "Validating connection settings");
            if (System.Configuration.ConfigurationManager.ConnectionStrings.Count == 0) throw new Exception("Exception: No Connection Strings.");
            var defaultConn = ConnectionService.ConnectionSettings.FirstOrDefault(v => v.Name.ToLower() == (View ?? _defaultConnectionStringName).ToLower());
            var prov = defaultConn?.ToDatabaseProvider();
            if (prov == null) { Progress.Complete(); UriHelper.NavigateTo("/not-found"); return; } // never leave progress active on an early exit
            Progress.Report("Checking Connections", 1, defaultConn!.Name);

            try
            {
                // Set Default View
                await SetCurrentView(NavType.Overview, NavViewType.Landing);

                // Stages 2-4. StageAsync reports the start, yields so the UI paints it, runs the work, reports the end, and traces the time.
                await Progress.StageAsync("Loading Database Metadata", async () => { var context = await SchemaService.GetDatabaseSchemaAsync(prov); W.LoadSchemaContext(context, prov); }, "Reading schema");
                await Progress.StageAsync("Generating Schema Metrics", async () => await PopulateDatabarsGrids());
                await Progress.StageAsync("Generating CLR Assembly", LoadCLRAssembly); // was fire-and-forget: it has no awaits inside, so it already ran inline, but now it's awaited and honest
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                // Stage 5: the rest of the startup lives here because it needs the first render to have happened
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
                    await Task.Delay(250); // optional: lets the user actually see 100% before the modal goes away
                    _rendered = true;
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        private async Task LoadCLRAssembly()
        {
            try
            {
                var settings = new CodeGenerationSettings() { IncludeTableKeyAttributes = true, IncludeParentNavigationProperties = true, IncludeParentNavigationPropertyAttribute = true };
                var ctxGen = new CodeContextGenerator(W.Context, W.Result.Databars.Results, settings);
                var code = ctxGen.Generate();

                _assembly = new CodeCompiler().Compile(code);
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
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
            W.SelectTable(selectedTable);

            try
            {
                await PacManimation();

                // If Selected Table Has Changed, Reset the options so we dont go berserk if this is a highly connected table
                var selectedTableChanged = W.SelectedTable == null || selectedTable != W.SelectedTable;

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
                        W.UI.Grids.ActiveConstraints = jarvisResult.ExecutionNodes.ToGraphRelationConstraintList();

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
                    var nodeCount = W.Result.QueryEditorResult?.ExecutionNodes?.Count;
                    const int limit = 300;
                    if (nodeCount > limit && W.UI.Nav.SelectedView == NavViewType.EntityRelationDiagram)
                    {
                        await DialogService.Confirm($"You are getting close to the pre-defined traversal limits ({nodeCount} / {limit} nodes). Proceed with caution", "WARNING!");
                    }
                }

                //await SelectTop1000(selectedTable);
                W.NotifyDashboardStateChanged();
                StateHasChanged();
            }
        }
        #endregion

        #region Traffic Stress
        private async Task GenerateTraffic()
        {
            if (W.Observation.Traffic.IsRunning) { return; }
            W.Observation.Traffic.IsRunning = true;

            try
            {
                var tables = W.Context.Tables.Where(t => t.Columns.Any(c => !c.IsIdentity && !c.IsComputed)).ToList();
                if (tables.Count < 2) { return; }

                int completed = 0;
                var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 4 };

                await System.Threading.Tasks.Parallel.ForEachAsync(tables, parallelOptions, async (tbl, token) =>
                {
                    int current = Interlocked.Increment(ref completed);
                    int pctCompleted = (int)((double)current / tables.Count * 100);
                    W.Observation.Traffic.CurrentTable = $"{tbl.SchemaName}.{tbl.Name}";
                    W.Observation.Traffic.PercentCompleted = $"{pctCompleted}%";
                    await InvokeAsync(StateHasChanged);

                    // Pick a partner table (preferably linked via FK, or adjacent in list) to create an A->B vs B->A lock cycle
                    var partner = tables[(current) % tables.Count];

                    // Run two opposing workers simultaneously on (tbl, partner) and (partner, tbl)
                    var workerA = TriggerCrossTableLockCycleAsync(tbl, partner);
                    var workerB = TriggerCrossTableLockCycleAsync(partner, tbl);

                    // Optional: Concurrent schema/index contention alongside DML transactions
                    var indexWorker = Task.Run(() =>
                    {
                        var idx = tbl.Indexes.FirstOrDefault();
                        if (idx != null)
                        {
                            try
                            {
                                // Offline rebuild acquires Sch-M lock, colliding with active DML locks
                                string ddl = $"ALTER INDEX [{idx.Name}] ON [{tbl.SchemaName}].[{tbl.Name}] REBUILD;";
                                W.Context.Provider.ExecuteNonQuery(ddl);
                            }
                            catch { /* Expected deadlock victim (Error 1205) or lock timeout */ }
                        }
                    }, token);

                    await Task.WhenAll(workerA, workerB, indexWorker);
                });
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
            finally
            {
                W.Observation.Traffic.IsRunning = false;
                await InvokeAsync(StateHasChanged);
            }
        }
        private async Task TriggerCrossTableLockCycleAsync(ITable first, ITable second)
        {
            // Build a harmless self-assignment UPDATE on an existing column so no data is corrupted
            var col1 = first.Columns.FirstOrDefault(c => !c.IsIdentity && !c.IsComputed && !c.IsPrimaryKey);
            var col2 = second.Columns.FirstOrDefault(c => !c.IsIdentity && !c.IsComputed && !c.IsPrimaryKey);
            if (col1 == null || col2 == null) { return; }

            string deadlockSql = $@"
        SET DEADLOCK_PRIORITY NORMAL;
        BEGIN TRY
            BEGIN TRAN;
            UPDATE TOP (1) [{first.SchemaName}].[{first.Name}] WITH (UPDLOCK, ROWLOCK)
            SET [{col1.Name}] = [{col1.Name}];

            WAITFOR DELAY '00:00:01';

            UPDATE TOP (1) [{second.SchemaName}].[{second.Name}] WITH (UPDLOCK, ROWLOCK)
            SET [{col2.Name}] = [{col2.Name}];

            COMMIT TRAN;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRAN;
            -- Swallow Error 1205 (Deadlock Victim) so traffic generator keeps hammering
            IF ERROR_NUMBER() <> 1205 THROW;
        END CATCH;";

            try
            {
                await W.Context.Provider.GetDataTable(deadlockSql);
            }
            catch
            {
                // Expected when SQL Server kills this session as the deadlock victim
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
        private async Task SetCurrentCategory(NavType type)
        {
            W.UI.Nav.SelectedCategory = type;
        }
        private async Task SetCurrentView(NavViewType viewType)
        {
            await CheckGraphDestroyOrReInit(viewType);

            if (W.UI.Nav.ViewInitializedStates[viewType] == false)
            {
                W.UI.Nav.ViewInitializedStates[viewType] = true;
            }
            W.UI.Nav.SelectedView = viewType;
            W.UI.Nav.ShowObjectExplorerPane = WSNavState.ShouldShowObjectExplorer(viewType);
        }
        private async Task SetCurrentView(NavType type, NavViewType viewType)
        {
            await SetCurrentCategory(type);
            await SetCurrentView(viewType);
        }
        private async Task CheckGraphDestroyOrReInit(NavViewType viewType)
        {
            if (W.UI.Nav.SelectedView == NavViewType.Landing && viewType != NavViewType.Landing
                && W.UI.Nav.ViewInitializedStates[NavViewType.Landing] == true && _landing?.CubesTables?.IsPaused == false)
            {
                _landing?.CubesTables?.DestroyGraph();
            }
            else if (W.UI.Nav.SelectedView != NavViewType.Landing && viewType == NavViewType.Landing
                && W.UI.Nav.ViewInitializedStates[NavViewType.Landing] == true && _landing?.CubesTables?.IsPaused == true)
            {
                _landing?.CubesTables?.BuildCubeTreeAsync();
            }

            if (W.UI.Nav.SelectedView == NavViewType.Cube3DSchema && viewType != NavViewType.Cube3DSchema
                && W.UI.Nav.ViewInitializedStates[NavViewType.Cube3DSchema] == true && _cubesSchema?.IsPaused == false)
            {
                _cubesSchema?.DestroyGraph();
            }
            else if (W.UI.Nav.SelectedView != NavViewType.Cube3DSchema && viewType == NavViewType.Cube3DSchema
                && W.UI.Nav.ViewInitializedStates[NavViewType.Cube3DSchema] == true && _cubesSchema?.IsPaused == true)
            {
                _cubesSchema?.BuildCubeGraphAsync();
            }

            if (W.UI.Nav.SelectedView == NavViewType.Cube3DTables && viewType != NavViewType.Cube3DTables
                && W.UI.Nav.ViewInitializedStates[NavViewType.Cube3DTables] == true && _cubesTables?.IsPaused == false)
            {
                _cubesTables?.DestroyGraph();
            }
            else if (W.UI.Nav.SelectedView != NavViewType.Cube3DTables && viewType == NavViewType.Cube3DTables
                && W.UI.Nav.ViewInitializedStates[NavViewType.Cube3DTables] == true && _cubesTables?.IsPaused == true)
            {
                _cubesTables?.BuildCubeTreeAsync();
            }
        }
        private async Task LandingNavigate((NavType, NavViewType) type)
        {
            if (type.Item2 == NavViewType.ObjectExplorer)
            {
                W.UI.Nav.ShowObjectExplorerPane = true;
                StateHasChanged();
            }
            else if (type.Item2 == NavViewType.QueryGeneration)
            {
                await this.SetCurrentView(NavType.Diagrams, NavViewType.EntityRelationDiagram);
            }
            else
            {
                await this.SetCurrentView(type.Item1, type.Item2);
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
                await queryEditor.UpdateEditorQuery(jarvisResult.GeneratedQuery);
            }
        }
        private async Task TreeObjectSelectedToEditor(string value)
        {
            if (queryEditor != null)
            {
                await queryEditor.UpdateEditorQuery(value);
            }
        }
        private async Task GenerateAllTableClassesToEditor()
        {
            var classesString = string.Empty;
            foreach (var table in W.Context.Tables)
            {
                var result = W.Result.Databars.Results.FirstOrDefault(v => v.Tracker.Root.Table.ObjectId == table.ObjectId);
                if (result == null) { continue; }
                var clsGenerator = new TableCodeGenerator(W.Context, table, new CodeGenerationSettings());
                classesString += clsGenerator.GenerateTableCode(result) + Environment.NewLine + Environment.NewLine;
            }
            await queryEditor.UpdateEditorQuery(classesString);
        }
        private async Task GenerateDbContextToEditor()
        {
            var ctxString = string.Empty;
            var ctxGen = new ContextCodeGenerator(W.Context.Provider);
            await ctxGen.GenerateCode();
            await queryEditor.UpdateEditorQuery(ctxString);
        }
        private async Task GenerateTableClassToEditor()
        {
            if (W.Result.QueryEditorResult.Metrics == null)
            {
                var options = W.UI.Settings.ToGenerationOptions();
                var gen = new DiagramDrivenGraphGenerator();
                W.Result.QueryEditorResult = gen.Generate(W.SelectedTable, options);
            }

            var clsGenerator = new TableCodeGenerator(W.Context, W.SelectedTable, new CodeGenerationSettings());
            var clsDef = clsGenerator.GenerateTableCode(W.Result.QueryEditorResult) + Environment.NewLine;
            await queryEditor.UpdateEditorQuery(clsDef);
        }
        private async Task GenerateProcedureModels()
        {
            var allCSharpClasses = string.Empty;

            foreach (var procedure in W.Context.Procedures)
            {
                if (procedure != null && new string[] { "insert", "update", "delete" }.Any(v => (procedure.Name ?? string.Empty).Trim().ToLower().Contains(v)) == false)
                {
                    var query = $"EXEC sys.sp_describe_first_result_set "
                        + $"N'EXEC {procedure.SchemaName}.{procedure.Name} {(string.Join(", ", procedure.Parameters.Select(v => $"{v.Name} = NULL")))}'";
                    procedure.OutputColumns = (await W.Context.Provider.GetInstances<DescribeFirstResultSet>(query)).ToList();
                    procedure.OutputCSharpDefinition = GenerateDescriptor(procedure.Name, procedure.OutputColumns);
                    allCSharpClasses += $"// Name: {procedure.SchemaName}.{procedure.Name}" + "\r\n"
                        + "// Parameters: " + string.Join(", ", procedure.Parameters.Select(v => v.Name + "(" + v.DataType + ")")) + "\r\n"
                        + "// Output Columns: " + string.Join(", ", procedure.OutputColumns.Select(v => v.name + "(" + v.system_type_name + ")")) + "\r\n"
                        + procedure.OutputCSharpDefinition + "\r\n";
                }
                else if (procedure != null && new string[] { "insert", "update" }.Any(v => procedure.Name.ToLower().Contains(v)) && procedure.Parameters.Any())
                {
                    var parameters = procedure.Parameters.Select(v => new DescribeFirstResultSet() { name = v.Name.TrimStart('@'), system_type_name = v.DataType, column_ordinal = v.Ordinal, is_nullable = v.IsNullable }).ToList();
                    procedure.OutputCSharpDefinition = GenerateDescriptor(procedure.Name, parameters);
                    allCSharpClasses += $"// Name: {procedure.SchemaName}.{procedure.Name}" + "\r\n"
                        + "// Parameters: " + string.Join(", ", procedure.Parameters.Select(v => v.Name + "(" + v.DataType + ")" + (v.IsNullable ? " NULL" : string.Empty))) + "\r\n"
                        + "// Output Columns: " + string.Join(", ", parameters.Select(v => v.name + "(" + v.system_type_name + ")")) + "\r\n"
                        + procedure.OutputCSharpDefinition + "\r\n";
                }
            }
            //System.IO.File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProcedureCodeDefinitions.txt"), allCSharpClasses);
        }
        private static string GenerateDescriptor(string className, IEnumerable<DescribeFirstResultSet> columns)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"public sealed class {className}");
            sb.AppendLine("{");

            foreach (var c in columns.OrderBy(x => x.column_ordinal))
            {
                var type = SQLTypeMapper.SqlTypeToClr(c.system_type_name, c.is_nullable.GetValueOrDefault());

                sb.AppendLine($"    public {type} {c.name} {{ get; init; }}");
            }

            sb.AppendLine("}");

            return sb.ToString();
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
