using System.Globalization;
using JEO3.Charts;
using JEO3.Charts.Monitoring;
using JEO3.Contracts;
using JEO3.Generation;
using JEO3.Generation.Models;
using JEO3.Logging;
using JEO3.Monitor;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using JEO3.Site.Dashboard;
using JEO3.Site.Extensions;
using JEO3.Site.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Site.Components.ECharts
{
    public partial class SqlMonitor
    {
        #region Properties

        [Inject] private ConnectionService ConnService { get; set; }
        [Inject] private DialogService DialogService { get; set; }
        [Inject] private IJSRuntime JS { get; set; }
        [Inject] private WSWorkspace W { get; set; }
        [Inject] private IOptions<MonitorSettings> MonitorOptions { get; set; }

        // Components
        private RadzenSplitter outerSplitter;
        private RadzenSplitter innerSplitter;

        private TopExpensiveQueriesGrid _gridTopExpensiveQueries;
        private ActiveRequestsGrid _gridActiveRequests;
        private BlockingGrid _gridBlocking;
        private DeadlockEventGrid _gridDeadlocks;

        // Editors
        private GenericEditor _editorTopExpensiveQueries;
        private GenericEditor _editorActiveRequests;
        private GenericEditor _editorBlocking;

        private IJSObjectReference? _scrollSpyModule;
        private string _normalModeClassName = "monitor-normal-mode";
        private ChartThemeType _selectedTheme = ChartThemeType.Default;
        private readonly HashSet<string> _expandedSqlHandleHexs = new();
        private string _deadlockXml { get; set; }
        private bool _isMonacoEditorReady = false;
        private string _selectedPlanXml;
        private bool _DemoWaitMode = true;

        // Sql Server
        private bool _overviewFullScreen = false;
        private bool _topExpensiveQueriesFullScreen = false;
        private bool _topExpensiveQueriesMinimized = false;
        private bool _activeRequestsFullScreen = false;
        private bool _blockingFullScreen = false;
        private bool _deadlocksFullScreen = false;
        private bool _waitMetricsFullScreen = false;
        private bool _databasesFullScreen = false;
        // System
        private bool _systemOverviewFullScreen = false;
        private bool _processesFullScreen = false;
        // Execution Plan
        private PlanStatementModel _plan;
        private IQueryTracker _planTracker;
        private bool _executionPlanFullScreen = false;
        private const string _executionPlanPaneDefaultSize = "170px";
        private string _executionPlanPaneSize = _executionPlanPaneDefaultSize;
        private const string _executionPlanPaneMinSize = "10px";
        private bool _executionPlanCollapsed = true;

        private ChartIntervalType _interval = ChartIntervalType.Raw;
        private ChartAggregationType _aggregation = ChartAggregationType.Average;
        private int _clearVersion;
        #endregion

        #region Initialization
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _selectedTheme = ChartThemeType.Default;

                _scrollSpyModule = await JS.InvokeAsync<IJSObjectReference>("import", "./js/site/sql-monitor.js");
                await _scrollSpyModule.InvokeVoidAsync("initialize");

                await InitializeDemoWaitMode(true);
            }
        }
        private async Task OnEditorInitialized()
        {
            _isMonacoEditorReady = true;
        }
        public async ValueTask DisposeAsync()
        {
            if (_scrollSpyModule is not null)
            {
                await _scrollSpyModule.InvokeVoidAsync("dispose");
                await _scrollSpyModule.DisposeAsync();
            }
        }
        private async Task InitializeDemoWaitMode(bool value)
        {
            try
            {
                var connectionString = MonitorOptions?.Value?.ConnectionString;
                if (string.IsNullOrWhiteSpace(connectionString))
                    return;

                var providerName = MonitorOptions.Value.ProviderName;
                var provider = DatabaseProvider.From(providerName, connectionString);
                var query = "EXEC " + SqlScaffoldingQueries.ProcedureUpdateDemoWaitFlagName + " @DemoWaitModeValue = " + (value ? 1 : 0);

                await provider.ExecuteNonQuery(query);
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }

        #endregion

        #region Events
        private async Task TopExpensiveQueriesDatasourceChanged(ITopExpensiveQueryRow row)
        {
            if (_isMonacoEditorReady == false || _editorTopExpensiveQueries == null) { return; }
            await _editorTopExpensiveQueries.UpdateEditorQuery(row?.QueryText ?? string.Empty);
        }
        private async Task DeadlocksDataChanged(IDeadlockEvent item)
        {
            if (item != null && (_deadlockXml == null || _deadlockXml == string.Empty))
            {
                _deadlockXml = item?.RawXml;
            }
        }

        private async Task OnIntervalSelected(ChartIntervalType type)
        {
            _interval = type;
            await InvokeAsync(StateHasChanged);
        }
        private async Task OnAggregationSelected(ChartAggregationType type)
        {
            _aggregation = type;
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Theme
        private async Task OnThemeChanged()
        {
        }
        #endregion

        #region Traffic Stress
        private async Task RunProcedureAsync(string procedure)
        {
            try
            {
                var connectionString = MonitorOptions?.Value?.ConnectionString;

                if (string.IsNullOrWhiteSpace(connectionString))
                    return;

                var providerName = MonitorOptions.Value.ProviderName;
                var provider = DatabaseProvider.From(providerName, connectionString);

                provider.ExecuteNonQuery($"EXEC Test.{procedure};");
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
        }
        private Task StartProcedureAsync(string procedure)
        {
            // ExecuteNonQuery is synchronous, so move each independent connection
            // onto its own worker thread.
            return Task.Run(() => RunProcedureAsync(procedure));
        }
        private async Task RunScenarioAsync(string scenario)
        {
            if (W.Observation.Traffic.IsRunning)
                return;

            W.Observation.Traffic.IsRunning = true;
            W.Observation.Traffic.CurrentTable = scenario;
            W.Observation.Traffic.PercentCompleted = "Running";

            await InvokeAsync(StateHasChanged);

            try
            {
                switch (scenario)
                {
                    case "TwoParty":
                        await Task.WhenAll(
                            StartProcedureAsync("DL_TwoParty_A"),
                            StartProcedureAsync("DL_TwoParty_B"));
                        break;

                    case "ThreeParty":
                        await Task.WhenAll(
                            StartProcedureAsync("DL_ThreeParty_A"),
                            StartProcedureAsync("DL_ThreeParty_B"),
                            StartProcedureAsync("DL_ThreeParty_C"));
                        break;

                    case "FourParty":
                        await Task.WhenAll(
                            StartProcedureAsync("DL_FourParty_A"),
                            StartProcedureAsync("DL_FourParty_B"),
                            StartProcedureAsync("DL_FourParty_C"),
                            StartProcedureAsync("DL_FourParty_D"));
                        break;

                    case "LockConversion":
                        await Task.WhenAll(
                            StartProcedureAsync("DL_LockConversion_A"),
                            StartProcedureAsync("DL_LockConversion_B"));
                        break;

                    case "MultiTable":
                        await Task.WhenAll(
                            StartProcedureAsync("DL_MultiTable_A"),
                            StartProcedureAsync("DL_MultiTable_B"));
                        break;

                    case "Crowded":
                        await RunCrowdedScenarioAsync();
                        break;

                    case "OneToMany":
                        await RunOneToManyScenarioAsync();
                        break;

                    case "BlockingChain":
                        await RunBlockingChainScenarioAsync();
                        break;
                }
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
            }
            finally
            {
                W.Observation.Traffic.IsRunning = false;
                W.Observation.Traffic.CurrentTable = string.Empty;
                W.Observation.Traffic.PercentCompleted = string.Empty;

                await InvokeAsync(StateHasChanged);
            }
        }
        private async Task RunCrowdedScenarioAsync()
        {
            var tasks = new List<Task>
            {
                StartProcedureAsync("DL_Crowded_A"),
                StartProcedureAsync("DL_Crowded_B")
            };

            await Task.Delay(500);

            for (var i = 0; i < 8; i++)
            {
                tasks.Add(StartProcedureAsync("DL_Crowded_Waiter"));
                await Task.Delay(100);
            }

            await Task.WhenAll(tasks);
        }
        private async Task RunOneToManyScenarioAsync()
        {
            var tasks = new List<Task>
            {
                StartProcedureAsync("BL_OneToMany_Blocker")
            };

            // Give the blocker time to acquire its exclusive lock.
            await Task.Delay(500);

            for (var i = 0; i < 8; i++)
            {
                tasks.Add(StartProcedureAsync("BL_OneToMany_Waiter"));
                await Task.Delay(100);
            }

            await Task.WhenAll(tasks);
        }
        private async Task RunBlockingChainScenarioAsync()
        {
            var tasks = new List<Task>();

            tasks.Add(StartProcedureAsync("BL_Chain_A"));
            await Task.Delay(500);

            tasks.Add(StartProcedureAsync("BL_Chain_B"));
            await Task.Delay(500);

            tasks.Add(StartProcedureAsync("BL_Chain_C"));

            await Task.WhenAll(tasks);
        }
        private async Task GenerateTrafficOld()
        {
            if (W.Observation.Traffic.IsRunning) { return; }
            W.Observation.Traffic.IsRunning = true;

            try
            {
                const int upLimit = 3;
                const int downLimit = 3;
                int idx = 0;
                System.Threading.Tasks.Parallel.ForEach(W.Context.Tables, new ParallelOptions() { MaxDegreeOfParallelism = 2 }, async (tbl) =>
                {
                    idx++;
                    int pctCompleted = (int)(((double)(idx) / (double)(W.Context.Tables.Count)) * 100);
                    W.Observation.Traffic.CurrentTable = tbl.SchemaName + "." + tbl.Name;
                    W.Observation.Traffic.PercentCompleted = pctCompleted + "%";
                    W.NotifyDashboardStateChanged();

                    for (var up = 1; up < upLimit; up++)
                    {
                        for (var down = 1; down < downLimit; down++)
                        {
                            var options = W.UI.Settings.ToGenerationOptions(new List<GraphRelationConstraint>(), GenerationMethod.PlanDrivenExecution);
                            options.Traversal.LevelsUp = up;
                            options.Traversal.LevelsDown = down;
                            options.Retrieval.RootSelectPolicy = TableSelectPolicy.AllColumns;
                            options.Retrieval.JoinSelectPolicy = TableSelectPolicy.AllColumns;
                            options.Traversal.PreventRootTypeRecursion = true;
                            pctCompleted = (int)(((double)(up * down) / (double)(upLimit * downLimit)) * 100);
                            W.Observation.Traffic.PercentCompleted = pctCompleted + "%";
                            await InvokeAsync(StateHasChanged);

                            System.Threading.Tasks.Parallel.ForEach(tbl.Indexes, new ParallelOptions() { MaxDegreeOfParallelism = 2 }, (index) =>
                            {
                                string script = $"ALTER INDEX {index.Name} ON {tbl.SchemaName}.{tbl.Name} REBUILD WITH (ONLINE = ON);";
                                W.Context.Provider.ExecuteNonQuery(script);
                            });

                            var gen = new PlanDrivenQueryGenerator();
                            var result = gen.Generate(tbl, options);
                            var dt = await ConnService.Execute(result.GeneratedQuery);
                            if (dt == null)
                            {
                                await Task.Delay(1250);
                            }
                        }
                    }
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
        #endregion

        #region Selection Row Changed
        private async Task SelectedQueryChanged(ITopExpensiveQueryRow row)
        {
            if (_isMonacoEditorReady == false || _editorTopExpensiveQueries == null) { return; }
            await _editorTopExpensiveQueries.UpdateEditorQuery(row?.QueryText ?? string.Empty);

            await SelectedQueryPlanChanged(row);
        }
        private async Task SelectedActiveRequestsChanged(IActiveRequestRow row)
        {
            if (_isMonacoEditorReady == false || _editorActiveRequests == null) { return; }
            await _editorActiveRequests.UpdateEditorQuery(row?.StatementText ?? string.Empty);
        }
        private async Task SelectedBlockingSessionChanged(IBlockingRow row)
        {
            if (_isMonacoEditorReady == false || _editorBlocking == null) { return; }

            await _editorBlocking.UpdateEditorQuery(row?.QueryText ?? string.Empty);

            ExecutionPlanRow? plan = null;
            if (row != null && row.PlanHandle != null && row.StatementStartOffset != null && row.StatementEndOffset != null)
                plan = await GetPlan(row.PlanHandle, row.SqlHandle, row.StatementStartOffset, row.StatementEndOffset);

            SetExecutionPlanXml(plan?.FullBatchPlanXml);
        }
        private async Task SelectedDeadlockEventChanged(IDeadlockEvent item)
        {
            _deadlockXml = item?.RawXml;
        }
        #endregion

        #region Selection Plan Changed
        private async Task SelectedQueryPlanChanged(ITopExpensiveQueryRow row)
        {
            if (_isMonacoEditorReady == false || _editorTopExpensiveQueries == null) { return; }

            ExecutionPlanRow? plan = null;
            if (row != null && row.PlanHandleHex != null && row.StatementStartOffset != null && row.StatementEndOffset != null)
                plan = await GetPlan(row.PlanHandleHex, row.SqlHandleHex, row.StatementStartOffset, row.StatementEndOffset);

            SetExecutionPlanXml(plan?.FullBatchPlanXml);
        }
        private async Task<ExecutionPlanRow?> GetPlan(string handle, string sqlHandle, int? start, int? end)
        {
            try
            {
                var x = await W.Context.Provider.GetInstances<ExecutionPlanRow>($@"SELECT
    qp.query_plan AS FullBatchPlanXml,
    TRY_CAST(tp.query_plan AS XML) AS SpecificStatementPlanXml,
    SUBSTRING(
        st.text,
        (b.StatementStartOffset / 2) + 1,
        (
            (CASE WHEN b.StatementEndOffset = -1
                  THEN DATALENGTH(st.text)
                  ELSE b.StatementEndOffset
             END - b.StatementStartOffset) / 2
        ) +1
    ) AS FullStatementText
FROM(
    SELECT
        CONVERT(VARBINARY(64), '{handle}', 1) AS PlanHandle,
        CONVERT(VARBINARY(64), '{sqlHandle}', 1) AS SqlHandle,
        CAST({ start}
                AS INT) AS StatementStartOffset,
        CAST({ end}
                AS INT) AS StatementEndOffset
) b
OUTER APPLY sys.dm_exec_query_plan(b.PlanHandle) qp
OUTER APPLY sys.dm_exec_text_query_plan(b.PlanHandle, b.StatementStartOffset, b.StatementEndOffset) tp
OUTER APPLY sys.dm_exec_sql_text(b.SqlHandle) st;");

                //var x = await W.Context.Provider.GetInstances<ExecutionPlanRow>($@"
                //	SELECT 
                //		qp.query_plan AS FullBatchPlanXml,
                //		TRY_CAST(tp.query_plan AS XML) AS SpecificStatementPlanXml
                //	FROM (
                //		SELECT
                //			CONVERT(VARBINARY(64), '{handle}', 1) AS PlanHandle, 
                //			CAST({start} AS INT) AS StatementStartOffset,
                //			CAST({end} AS INT) AS StatementEndOffset
                //	) b
                //	CROSS APPLY sys.dm_exec_query_plan(b.PlanHandle) qp
                //	CROSS APPLY sys.dm_exec_text_query_plan(b.PlanHandle, b.StatementStartOffset, b.StatementEndOffset) tp;
                //");

                return x?.FirstOrDefault();
            }
            catch (Exception ex)
            {
                await ExceptionUtility.LogExceptionAsync(ex);
                return null;
            }
        }
        private void SetExecutionPlanXml(string? planXml)
        {
            _selectedPlanXml = planXml;

            if (string.IsNullOrWhiteSpace(_selectedPlanXml))
            {
                _executionPlanCollapsed = true;
            }
            else if (_executionPlanCollapsed)
            {
                _executionPlanPaneSize = _executionPlanPaneDefaultSize;
                _executionPlanCollapsed = false;
            }

            try 
            { 
                _plan = PlanParser.Parse(_selectedPlanXml);
                _planTracker = _plan.Convert(W.Context.Tables);
            }
            catch (Exception ex) { }

            _ = InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Expand / Collapse
        private void OnTopExpensiveQueryRowExpand(ITopExpensiveQueryRow row)
        {
            _expandedSqlHandleHexs.Add(row.SqlHandleHex);
        }
        private void OnTopExpensiveQueryRowCollapse(ITopExpensiveQueryRow row)
        {
            _expandedSqlHandleHexs.Remove(row.SqlHandleHex);
        }

        #endregion

        #region Splitters
        // PaneIndex 1 is the Execution Plan pane. Radzen has no CollapsedChanged, so keep our flag in sync here.
        private void OnSplitterExpand(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 1) { _executionPlanCollapsed = false; }
        }
        private void OnSplitterCollapse(RadzenSplitterEventArgs args)
        {
            if (args.PaneIndex == 1) { _executionPlanCollapsed = true; }
        }
        private void OnSplitterResize(RadzenSplitterResizeEventArgs args)
        {
            // A click on the bar without dragging reports the main pane's untouched 100% (and "200px" as 200%), so ignore it.
            if (args.PaneIndex == 0 && args.NewSize >= 100) { args.Cancel = true; return; }

            // Remember the dragged size, otherwise the next render puts the pane back to its old Size.
            if (args.PaneIndex == 1) { _executionPlanPaneSize = args.NewSize.ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
        }
        #endregion

        #region Toggle Fullscreen
        private enum SectionType
        {
            // Sql Server
            Overview,
            TopExpensiveQueries,
            ActiveRequest,
            Blocking,
            Deadlocks,
            WaitMetrics,
            Databases,
            // System
            SystemOverview,
            Processes,
            ExecutionPlan
        }

        // Sql Server
        private async Task FullScreenToggledOverview(bool isFullScreen) => FullScreenToggled(SectionType.Overview, isFullScreen);
        private async Task FullScreenToggledTopExpensiveQueries(bool isFullScreen) => FullScreenToggled(SectionType.TopExpensiveQueries, isFullScreen);
        private async Task FullScreenToggledActiveRequest(bool isFullScreen) => FullScreenToggled(SectionType.ActiveRequest, isFullScreen);
        private async Task FullScreenToggledBlocking(bool isFullScreen) => FullScreenToggled(SectionType.Blocking, isFullScreen);
        private async Task FullScreenToggledDeadlocks(bool isFullScreen) => FullScreenToggled(SectionType.Deadlocks, isFullScreen);
        private async Task FullScreenToggledWaitMetrics(bool isFullScreen) => FullScreenToggled(SectionType.WaitMetrics, isFullScreen);
        private async Task FullScreenToggledDatabases(bool isFullScreen) => FullScreenToggled(SectionType.Databases, isFullScreen);
        private async Task FullScreenToggledExecutionPlan(bool isFullScreen) => FullScreenToggled(SectionType.ExecutionPlan, isFullScreen);

        // System
        private async Task FullScreenToggledSystemOverview(bool isFullScreen) => FullScreenToggled(SectionType.SystemOverview, isFullScreen);
        private async Task FullScreenToggledProcesses(bool isFullScreen) => FullScreenToggled(SectionType.Processes, isFullScreen);
        private async Task FullScreenToggled(SectionType type, bool isFullScreen)
        {
            switch (type)
            {
                case SectionType.Overview:
                    _overviewFullScreen = isFullScreen;
                    break;
                case SectionType.TopExpensiveQueries:
                    _topExpensiveQueriesFullScreen = isFullScreen;
                    break;
                case SectionType.ActiveRequest:
                    _activeRequestsFullScreen = isFullScreen;
                    break;
                case SectionType.Blocking:
                    _blockingFullScreen = isFullScreen;
                    break;
                case SectionType.Deadlocks:
                    _deadlocksFullScreen = isFullScreen;
                    break;
                case SectionType.WaitMetrics:
                    _waitMetricsFullScreen = isFullScreen;
                    break;
                case SectionType.SystemOverview:
                    _systemOverviewFullScreen = isFullScreen;
                    break;
                case SectionType.Databases:
                    _databasesFullScreen = isFullScreen;
                    break;
                case SectionType.Processes:
                    _processesFullScreen = isFullScreen;
                    break;
                case SectionType.ExecutionPlan:
                    _executionPlanFullScreen = isFullScreen;
                    break;
            }
            //_normalModeClassName = isFullScreen ? "monitor-normal-mode" : string.Empty;
            //_overviewChartHeight = W.UI.Appearance.IsPaneFullScreenResults ? "330px" : "535px";
            //StateHasChanged();
        }
        #endregion
    }
}
