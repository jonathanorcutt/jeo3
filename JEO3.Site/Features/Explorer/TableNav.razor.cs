using JEO3.Generation;
using JEO3.Generation.DDL;
using JEO3.Schema;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Site.Dashboard
{
    public partial class TableNav : IDisposable
    {
        #region Properties
        [Inject] private WSWorkspace W { get; set; }
        [Inject] public DialogService DialogService { get; set; }
        [Inject] private IJSRuntime JS { get; set; }
        [Inject] private ContextMenuService ContextMenuService { get; set; } = default!;
        [Parameter] public EventCallback<GenerationMethod> OnArchiveGeneratorSelected { get; set; }
        [Parameter] public EventCallback<(JEO3.Schema.DatabaseObjectType, string)> OnTreeObjectSelectedToEditor { get; set; }
        [Parameter] public string Style { get; set; }

        // Elements
        public RadzenDataGrid<ITable> gridTables = new();
        public RadzenDataGrid<IColumn> gridColumns = new();
        public RadzenDataGrid<IColumn> gridAllObjects = new();
        private ElementReference tablesTreePaneDiv;
        private ElementReference tablesPaneDiv;
        private ElementReference columnsPaneDiv;
        private ElementReference allColumnsPaneDiv;

        // Other
        private FilterCaseSensitivity FilterCaseSensitivity { get; set; } = FilterCaseSensitivity.CaseInsensitive;
        private CancellationTokenSource? _filterCts;
        private int selectedTableTabIndex;
        private bool _isDisposed;

        // Freeze Flags
        bool frozen = true;
        bool frozen2 = true;
        bool frozen3 = true;
        bool frozen4 = true;

        #endregion

        #region Initialization
        protected override void OnInitialized()
        {
            // Subscribe to workspace events
            W.OnDashboardStateChanged += HandleWorkspaceUpdated;
            W.OnTableChanged += HandleTableChanged;
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                if (W.SelectedTable != null)
                {
                    var table = W.SelectedTable;
                    if (table != null && table.Columns.Any())
                    {
                        W.UI.Grids.Selected.Tables = [table];
                        W.UI.Grids.Core.Columns = table.Columns;

                        var firstColumn = table.Columns.First();
                        W.UI.Grids.Selected.Columns = [firstColumn];

                        // do the state work directly instead of calling OnColumnSelected,
                        // which triggers its own StateHasChanged
                        if (W.UI.Grids.AutoFilterRelations)
                        {
                            W.UI.Grids.SearchColumnName = firstColumn.Name;

                            if (gridAllObjects != null)
                            {
                                await gridAllObjects.Reload();
                            }
                        }
                    }
                }
                StateHasChanged();
            }
        }
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _filterCts?.Cancel();
            _filterCts?.Dispose();

            W.OnDashboardStateChanged -= HandleWorkspaceUpdated;
            W.OnTableChanged -= HandleTableChanged;
        }
        #endregion

        #region Global Events
        private async void HandleWorkspaceUpdated()
        {
            if (_isDisposed) return;
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Selected Table Changed
        private async void HandleTableChanged()
        {
            if (_isDisposed) return;
            // Optionally trigger grid reloads here if they don't auto-bind
            // gridTables?.Reload();
            await InvokeAsync(StateHasChanged);
        }
        #endregion

        #region Context Menu
        private async Task OnTableContextMenu(DataGridCellMouseEventArgs<ITable> args)
        {
            // args.Data gives you the exact table model for the row right-clicked
            ITable clickedTable = args.Data;
            await OpenTableContextMenu(args);
        }
        private async Task GenerateAllDatabaseIndexes(MenuItemEventArgs args, ITable table, bool missingOnly)
        {
            await GenerateDatabaseIndexesToEditor(false);
        }
        private async Task GenerateMissingDatabaseIndexes(MenuItemEventArgs args, ITable table, bool missingOnly)
        {
            await GenerateDatabaseIndexesToEditor(true);
        }
        private async Task GenerateSQLProcedures(MenuItemEventArgs args, ITable table)
        {
            var sql = ProcedureCodeGenerator.GenerateProcedures(W.SelectedTable) + Environment.NewLine;
            var idxGen = IndexCodeStringGenerator.GetDatabaseMissingIndexesSql(W.Context, W.Result.QueryEditorResult);
            string content = "-- Generated Procedures:" + Environment.NewLine + sql + Environment.NewLine +
                "-- Generated Query:" + Environment.NewLine + W.Result.QueryEditorResult.GeneratedQuery + Environment.NewLine +
                "-- " + Environment.NewLine + idxGen + Environment.NewLine;
            await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, content));
        }
        private async Task GenerateDatabaseIndexesToEditor(bool missingOnly)
        {
            var content = IndexCodeStringGenerator.GetDatabaseMissingIndexesSql(W.Context, W.Result.QueryEditorResult, missingOnly);
            await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, content));
        }
        private Task GenerateSelectTop1000(MenuItemEventArgs? args, ITable table) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, SqlDdlGenerator.ScriptSelectTop1000(table)));
        private Task GenerateCreateTableScript(MenuItemEventArgs? args, ITable table) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, SqlDdlGenerator.ScriptCreateTable(table)));
        private Task GenerateDropRecreateTableScript(MenuItemEventArgs? args, ITable table) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, SqlDdlGenerator.ScriptDropAndCreateTable(table)));
        private Task GenerateCreateSchemaTablesScript(MenuItemEventArgs? args, ISchema schema) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Schema, SqlDdlGenerator.ScriptCreateSchema(schema)));
        private Task GenerateDropRecreateSchemaTablesScript(MenuItemEventArgs? args, ISchema schema) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Table, SqlDdlGenerator.ScriptDropAndCreateSchema(schema)));
        private Task GenerateCreateDatabaseTablesScript(MenuItemEventArgs? args, IDatabase database) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Database, SqlDdlGenerator.ScriptCreateDatabase(database)));
        private Task GenerateDropRecreateDatabaseTablesScript(MenuItemEventArgs? args, IDatabase database) =>
            OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Database, SqlDdlGenerator.ScriptDropAndCreateDatabase(database)));
        #endregion

        #region Selection
        private async Task OnTableRowSelected(ITable table)
        {
            W.SelectTable(table);

            if (table != null && table.Columns.Any())
            {
                W.UI.Grids.Selected.Tables = [table];
                W.UI.Grids.Core.Columns = table.Columns;

                var firstColumn = table.Columns.First();
                W.UI.Grids.Selected.Columns = [firstColumn];

                // do the state work directly instead of calling OnColumnSelected,
                // which triggers its own StateHasChanged
                if (W.UI.Grids.AutoFilterRelations)
                {
                    W.UI.Grids.SearchColumnName = firstColumn.Name;

                    if (gridAllObjects != null)
                    {
                        await gridAllObjects.Reload();
                        try { await JS.InvokeVoidAsync("triggerFlash", allColumnsPaneDiv); } catch (Exception ex) { }
                    }
                }
            }

            W.NotifyMainLayoutStateChanged();
        }
        private async Task OnColumnSelected(IColumn column)
        {
            W.UI.Grids.Selected.Columns = [column];

            if (W.UI.Grids.AutoFilterRelations)
            {
                W.UI.Grids.SearchColumnName = column.Name;

                if (gridAllObjects != null)
                {
                    await gridAllObjects.Reload();
                    try { await JS.InvokeVoidAsync("triggerFlash", allColumnsPaneDiv); } catch (Exception ex) { }
                }
            }
        }
        private async Task OnColumnSearchFilterChange(object value)
        {
            _filterCts?.Cancel();
            _filterCts = new CancellationTokenSource();
            var token = _filterCts.Token;

            try
            {
                await Task.Delay(200, token);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            if (token.IsCancellationRequested) return;
            W.UI.Grids.SearchColumnName = value?.ToString();
            await InvokeAsync(StateHasChanged);
        }
        private async Task AutoFilterAllObjectsChanged(bool value)
        {
            if (W.UI.Grids.AutoFilterAllObjects == false)
            {
                W.UI.Grids.SearchColumnName = string.Empty;
                W.UI.Grids.Core.AllObjects = W.Context.Columns.ToList();
                await gridAllObjects?.Reload();
            }
            else if (W.UI.Grids.Selected.Columns.Any())
            {
                W.UI.Grids.SearchColumnName = W.UI.Grids.Selected.Columns.FirstOrDefault()?.Name;
            }
        }
        #endregion

        #region Tree
        private async Task OnTreeNodeClick(IObject? obj)
        {
            if (obj is ITable)
            {
                var tbl = (ITable)obj;
                await OnTableRowSelected(tbl);
            }
            else if (obj is IColumn)
            {
                await OnColumnSelected((IColumn)obj);
            }
            else if (obj is IIndex)
            {
                var script = SqlDdlGenerator.ScriptCreateIndex((IIndex)obj);
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Index, script));
            }
            else if (obj is IView)
            {
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.View, ((IView)obj).Definition));
            }
            else if (obj is IForeignKey)
            {
                var script = SqlDdlGenerator.ScriptCreateForeignKey((IForeignKey)obj);
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.ForeignKey, script));
            }
            else if (obj is IProcedure)
            {
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Procedure, ((IProcedure)obj).Definition));
            }
            else if (obj is IFunction)
            {
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Function, ((IFunction)obj).Definition));
            }
            else if (obj is ITrigger)
            {
                await OnTreeObjectSelectedToEditor.InvokeAsync((DatabaseObjectType.Trigger, ((ITrigger)obj).Definition));
            }
        }
        private void OnTablesTabIndexChanged()
        {
            //
            bool stop = true;
        }
        #endregion

        #region Toggle Fullscreen
        private async Task TogglePaneExpansionFullScreen(ElementReference element)
        {
            W.UI.Appearance.IsPaneFullScreenResults = !W.UI.Appearance.IsPaneFullScreenResults;
            var isFullscreen = await JS.InvokeAsync<bool>("eval", "document.fullscreenElement != null");

            if (isFullscreen)
            {
                await JS.InvokeVoidAsync("toggleElementFullscreen", element, false);
            }
            else
            {
                await JS.InvokeVoidAsync("toggleElementFullscreen", element, true);
            }

            await InvokeAsync(StateHasChanged);
        }
        #endregion
    }
}
