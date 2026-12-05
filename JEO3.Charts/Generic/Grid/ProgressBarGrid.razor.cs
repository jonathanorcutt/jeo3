using System.Data;
using Microsoft.AspNetCore.Components;
using Radzen;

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

        #endregion

        #region Initialization
        protected override void OnParametersSet()
        {
            // Skip the O(rows × cols) rebuild if the DataTable reference hasn't changed.
            // Blazor calls OnParametersSet on every parent re-render regardless of whether
            // parameters actually differ -- this guard prevents wasted allocations.
            if (ReferenceEquals(DataTable, _lastDataTable)) return;
            _lastDataTable = DataTable;

            // Rebuild the dictionary list anytime the DataTable parameter changes
            if (DataTable != null)
            {
                var list = new List<IDictionary<string, object>>();
                foreach (DataRow dr in DataTable.Rows)
                {
                    var dict = new Dictionary<string, object>();
                    foreach (DataColumn col in DataTable.Columns)
                    {
                        // DBNull check ensures Radzen sorting doesn't trip on DBNull.Value vs null
                        dict[col.ColumnName] = dr[col] == DBNull.Value ? null! : dr[col];
                    }
                    list.Add(dict);
                }
                _gridData = list;

                // Pre-compute and cache column min/max values
                BuildColumnMinMaxCache();
            }
            else
            {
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
