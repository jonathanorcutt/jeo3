using System.Data;
using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Charts
{
    public partial class ProgressBarGridTable
    {
        #region Data & Identification Parameters
        [Parameter] public DataTable? DataTable { get; set; }
        [Parameter] public string? PrimaryKeyColumn { get; set; }
        [Parameter] public string? DisplayNameColumn { get; set; } = "Name";
        [Parameter] public int DisplayNameColumnWidth { get; set; } = 220;
        [Parameter] public EventCallback<(object? Id, string? Name)> OnRowClick { get; set; }
        [Parameter] public HashSet<string> HiddenColumns { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [Parameter] public Dictionary<string, string> ColumnHeaderAliases { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [Parameter] public List<string> ColumnsToForcePlainText { get; set; } = new();
        #endregion

        #region Grid Behavior Parameters
        [Parameter] public bool AllowVirtualization { get; set; } = false;
        [Parameter] public bool AllowSorting { get; set; } = true;
        [Parameter] public bool AllowFiltering { get; set; } = false;
        [Parameter] public bool AllowColumnResize { get; set; } = true;
        [Parameter] public bool AllowColumnPicking { get; set; } = true;
        [Parameter] public bool AllowColumnReorder { get; set; } = true;
        [Parameter] public bool AllowAlternatingRows { get; set; } = true;
        [Parameter] public bool AllowPaging { get; set; } = false;
        [Parameter] public int PageSize { get; set; } = 15;
        #endregion

        #region Formatting & Scale Parameters
        [Parameter] public bool FormatValueString { get; set; } = true;
        [Parameter] public string NumberFormat { get; set; } = "#,##0.##";
        [Parameter] public Dictionary<string, string> ColumnNumberFormats { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [Parameter] public bool UseZeroBaseline { get; set; } = false;
        [Parameter] public Dictionary<string, (double Min, double Max)> ColumnMinMaxOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        #endregion

        #region Visual & Styling Parameters
        [Parameter] public string Style { get; set; } = string.Empty;
        [Parameter] public float FontSize { get; set; } = 10;
        [Parameter] public string FontSizeUnit { get; set; } = "pt";
        [Parameter] public ProgressBarGridValuePosition ValuePosition { get; set; } = ProgressBarGridValuePosition.Right;
        [Parameter] public bool ShowProgressBarShadow { get; set; } = true;
        [Parameter] public int BarHeight { get; set; } = 12;
        [Parameter] public int BarBorderRadius { get; set; } = 5;
        [Parameter] public string TrackBackgroundColor { get; set; } = "var(--rz-base-300)";
        [Parameter] public Func<string, int, int, string>? ColorSelector { get; set; }
        #endregion

        #region Search Parameters
        private string searchText = "";
        private RadzenDataGrid<IDictionary<string, object>>? _grid;
        private List<IDictionary<string, object>>? _allGridData;
        #endregion


        #region Properties
        private IEnumerable<IDictionary<string, object>>? _gridData;
        private readonly Dictionary<string, (double Min, double Max)> _columnMinMaxCache = new(StringComparer.OrdinalIgnoreCase);
        private DataTable? _lastDataTable;
        private IDictionary<string, object>? _selectedRow;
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
        protected string GetColumnTitle(string colName)
        {
            return ColumnHeaderAliases.TryGetValue(colName, out var alias) ? alias : colName;
        }
        protected bool IsColumnVisible(string colName)
        {
            bool isPrimaryKey = !string.IsNullOrEmpty(PrimaryKeyColumn) &&
                                colName.Equals(PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase);
            return !isPrimaryKey && !HiddenColumns.Contains(colName);
        }
        protected string FormatNumericValue(string colName, double value)
        {
            if (!FormatValueString) return value.ToString();
            var format = ColumnNumberFormats.TryGetValue(colName, out var customFormat) ? customFormat : NumberFormat;
            return value.ToString(format);
        }
        protected double CalculatePercentage(string colName, double value)
        {
            var (min, max) = ColumnMinMaxOverrides.TryGetValue(colName, out var customRange)
                ? customRange
                : GetCachedColumnMinMax(colName);

            double effectiveMin = UseZeroBaseline ? Math.Min(0, min) : min;
            if (max <= effectiveMin) return 0;

            double pct = ((value - effectiveMin) / (max - effectiveMin)) * 100.0;
            return Math.Clamp(pct, 0, 100);
        }
        protected string GetColumnColor(string colName, int index, int totalColumns)
        {
            if (ColorSelector != null) return ColorSelector(colName, index, totalColumns);
            return GetDynamicRainbowColor(index, totalColumns);
        }
        private static string GetDynamicRainbowColor(int index, int totalColumns)
        {
            if (totalColumns <= 1) return "hsl(0, 75%, 50%)";
            double hue = (index * (360.0 / totalColumns)) % 360;
            return $"hsl({hue:F1}, 75%, 50%)";
        }
        private static bool TryGetDouble(object? value, out double result)
        {
            result = 0;
            if (value == null || value == DBNull.Value) return false;
            if (value is double d) { result = d; return true; }
            if (value is int i) { result = i; return true; }
            if (value is long l) { result = l; return true; }
            if (value is decimal dec) { result = (double)dec; return true; }
            return double.TryParse(value.ToString(), out result);
        }
        private static (double Min, double Max) GetColumnMinMax(DataTable table, string colName)
        {
            if (!table.Columns.Contains(colName)) return (0, 100);

            double min = double.MaxValue;
            double max = double.MinValue;
            bool found = false;

            foreach (DataRow r in table.Rows)
            {
                if (TryGetDouble(r[colName], out double val))
                {
                    if (val < min) min = val;
                    if (val > max) max = val;
                    found = true;
                }
            }

            return found ? (min, max) : (0, 100);
        }
        private (double Min, double Max) GetCachedColumnMinMax(string colName)
        {
            return _columnMinMaxCache.TryGetValue(colName, out var cached) ? cached : (0, 100);
        }
        #endregion
    }
}