using System.Data;
using Microsoft.AspNetCore.Components;
using PanoramicData.ECharts;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Charts
{
    public partial class ProgressBarGrid : IDisposable
    {
        #region Properties
        [Parameter] public DataTable? DataTable { get; set; }
        [Parameter] public string? PrimaryKeyColumn { get; set; } // e.g., "object_id" or "Id"
        [Parameter] public string? DisplayNameColumn { get; set; } = "Name";
        [Parameter] public int DisplayNameColumnWidth { get; set; } = 220;
        [Parameter] public EventCallback<(object? Id, string? Name)> OnRowClick { get; set; }

        //[Parameter] public EventCallback<DataGridRowMouseEventArgs<IDictionary<string, object>>> OnGridRowClick { get; set; }
        [Parameter] public bool AllowVirtualization { get; set; } = false;
        [Parameter] public bool AllowSorting { get; set; } = true;
        [Parameter] public bool AllowFiltering { get; set; } = false;
        [Parameter] public bool AllowColumnResize { get; set; } = true;
        [Parameter] public bool AllowColumnPicking { get; set; } = true;
        [Parameter] public bool AllowColumnReorder { get; set; } = false;
        [Parameter] public bool AllowAlternatingRows { get; set; } = true;
        [Parameter] public bool AllowPaging { get; set; } = false;
        [Parameter] public bool ShowProgressBarShadow { get; set; } = true;
        [Parameter] public int PageSize { get; set; } = 15;
        [Parameter] public string Style { get; set; } = string.Empty;
        [Parameter] public float FontSize { get; set; } = 10;
        [Parameter] public ProgressBarGridValuePosition ValuePosition { get; set; } = ProgressBarGridValuePosition.Right;
        [Parameter] public List<string> ColumnsToForcePlainText { get; set; } = new List<string>();
        [Parameter] public bool FormatValueString { get; set; } = true;

        private IEnumerable<IDictionary<string, object>>? _gridData;
        private Dictionary<string, (double Min, double Max)> _columnMinMaxCache = new();
        private DataTable? _lastDataTable;
        private IDictionary<string, object>? _selectedRow;
        private bool _isDisposed;

        //private IEnumerable<Order> filteredItems = new List<Order>();
        private string searchText = "";
        private RadzenDataGrid<IDictionary<string, object>>? _grid;
        private List<IDictionary<string, object>>? _allGridData;

        #endregion

        #region Initialization
        protected override void OnParametersSet()
        {
            if (ReferenceEquals(DataTable, _lastDataTable)) return;
            _lastDataTable = DataTable;

            if (DataTable != null)
            {
                var list = new List<IDictionary<string, object>>();
                foreach (DataRow dr in DataTable.Rows)
                {
                    var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    foreach (DataColumn col in DataTable.Columns)
                    {
                        dict[col.ColumnName] = dr[col] == DBNull.Value ? null! : dr[col];
                    }
                    list.Add(dict);
                }
                _allGridData = list;
                ApplySearchFilter();

                BuildColumnMinMaxCache();
            }
            else
            {
                _allGridData = null;
                _gridData = null;
                _columnMinMaxCache.Clear();
            }
        }
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
        }
        #endregion

        #region Search
        private async Task OnSearch(ChangeEventArgs args)
        {
            searchText = args.Value?.ToString() ?? string.Empty;
            ApplySearchFilter();

            if (_grid != null && AllowPaging)
            {
                await _grid.FirstPage();
            }
        }
        private void ApplySearchFilter()
        {
            if (_allGridData == null)
            {
                _gridData = null;
                return;
            }

            var targetCol = GetSearchColumnName();

            if (string.IsNullOrWhiteSpace(searchText) || string.IsNullOrEmpty(targetCol))
            {
                _gridData = _allGridData;
                return;
            }

            _gridData = _allGridData.Where(row =>
                row.TryGetValue(targetCol, out var val) &&
                val != null &&
                val.ToString()!.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }
        private string? GetSearchColumnName()
        {
            if (DataTable == null || DataTable.Columns.Count == 0) return null;

            // 1. Prefer DisplayNameColumn if it exists in the DataTable
            if (!string.IsNullOrEmpty(DisplayNameColumn) && DataTable.Columns.Contains(DisplayNameColumn))
            {
                return DisplayNameColumn;
            }

            // 2. Fallback to the first visible (non-PrimaryKey) column
            foreach (DataColumn col in DataTable.Columns)
            {
                bool isPrimaryKey = !string.IsNullOrEmpty(PrimaryKeyColumn) &&
                                    col.ColumnName.Equals(PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase);
                if (!isPrimaryKey)
                {
                    return col.ColumnName;
                }
            }

            return null;
        }
        #endregion

        #region Events
        private async Task OnRowSelect(IDictionary<string, object> row)
        {
            _selectedRow = row;

            var id = !string.IsNullOrEmpty(PrimaryKeyColumn) &&
                     row.TryGetValue(PrimaryKeyColumn, out var value)
                ? value?.ToString() ?? string.Empty
                : string.Empty;

            var name = !string.IsNullOrEmpty(DisplayNameColumn) &&
                       row.TryGetValue(DisplayNameColumn, out var displayValue)
                ? displayValue?.ToString() ?? string.Empty
                : string.Empty;

            if (OnRowClick.HasDelegate)
            {
                await OnRowClick.InvokeAsync((id, name));
            }
        }

        private void OnRowRender(RowRenderEventArgs<IDictionary<string, object>> args)
        {
            if (_selectedRow != null &&
                !string.IsNullOrEmpty(PrimaryKeyColumn) &&
                args.Data.TryGetValue(PrimaryKeyColumn, out var selectedId) &&
                _selectedRow.TryGetValue(PrimaryKeyColumn, out var currentId) &&
                Equals(selectedId, currentId))
            {
                args.Attributes["class"] = "jeo-grid-row-selected";
            }
        }
        #endregion

        #region Functions
        private void BuildColumnMinMaxCache()
        {
            _columnMinMaxCache.Clear();
            if (DataTable == null) return;

            foreach (DataColumn col in DataTable.Columns)
            {
                _columnMinMaxCache[col.ColumnName] = GetColumnMinMax(DataTable, col.ColumnName);
            }
        }
        private async Task RowDisplayNameClick(object? id, string? name)
        {
            if (OnRowClick.HasDelegate)
            {
                await OnRowClick.InvokeAsync((id, name));
            }
        }
        private string GetDynamicRainbowColor(int index, int totalColumns)
        {
            if (totalColumns <= 1) return "hsl(0, 75%, 50%)";
            double hue = (index * (360.0 / totalColumns)) % 360;
            return $"hsl({hue:F1}, 75%, 50%)";
        }
        private bool TryGetDouble(object? value, out double result)
        {
            result = 0;
            if (value == null || value == DBNull.Value) return false;

            return double.TryParse(value.ToString(), out result);
        }
        private (double Min, double Max) GetColumnMinMax(DataTable? table, string colName)
        {
            if (table == null || !table.Columns.Contains(colName)) return (0, 100);

            var values = new List<double>();
            foreach (DataRow r in table.Rows)
            {
                if (TryGetDouble(r[colName], out double val))
                {
                    values.Add(val);
                }
            }

            if (!values.Any()) return (0, 100);
            return (values.Min(), values.Max());
        }
        private (double Min, double Max) GetCachedColumnMinMax(string colName)
        {
            return _columnMinMaxCache.TryGetValue(colName, out var cached) ? cached : (0, 100);
        }
        #endregion
    }
}
