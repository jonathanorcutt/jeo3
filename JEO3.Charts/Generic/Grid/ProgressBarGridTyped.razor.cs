using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Charts
{
    public partial class ProgressBarGridTyped<TItem>
    {
        protected sealed class ColumnMeta
        {
            public required string Name { get; init; }
            public required Type PropertyType { get; init; }
            public required Type RadzenSortType { get; init; }
            public required Func<TItem, object?> Getter { get; init; }
        }

        #region Data & Identification Parameters
        [Parameter] public IEnumerable<TItem>? Data { get; set; }
        [Parameter] public string? PrimaryKeyColumn { get; set; }
        [Parameter] public string? DisplayNameColumn { get; set; } = "Name";
        [Parameter] public int DisplayNameColumnWidth { get; set; } = 220;
        [Parameter] public EventCallback<(object? Id, string? Name)> OnRowClick { get; set; }
        [Parameter] public bool AllowRowSelect { get; set; } = true;
        [Parameter] public EventCallback<TItem> OnRowSelect { get; set; }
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
        private RadzenDataGrid<TItem>? _grid;
        private IReadOnlyList<TItem>? _allItems;
        #endregion

        #region State
        protected IReadOnlyList<ColumnMeta> _columns = Array.Empty<ColumnMeta>();
        private IReadOnlyList<TItem>? _materializedData;
        private readonly Dictionary<string, (double Min, double Max)> _columnMinMaxCache = new(StringComparer.OrdinalIgnoreCase);
        private IEnumerable<TItem>? _lastData;
        private TItem? _selectedRow;
        #endregion

        #region Initialization
        protected override void OnInitialized()
        {
            _columns = BuildColumnMetadata();
        }
        protected override void OnParametersSet()
        {
            if (ReferenceEquals(Data, _lastData)) return;
            _lastData = Data;
            _selectedRow = default;

            if (_columns.Count == 0)
            {
                _columns = BuildColumnMetadata();
            }

            if (Data != null)
            {
                _allItems = Data as IReadOnlyList<TItem> ?? Data.ToList();
                ApplySearchFilter();
                BuildColumnMinMaxCache();
            }
            else
            {
                _allItems = null;
                _materializedData = null;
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
            if (_allItems == null)
            {
                _materializedData = null;
                return;
            }

            var targetCol = GetSearchColumn();

            if (string.IsNullOrWhiteSpace(searchText) || targetCol == null)
            {
                _materializedData = _allItems;
                return;
            }

            _materializedData = _allItems.Where(item =>
            {
                var val = targetCol.Getter(item);
                return val != null && val.ToString()!.Contains(searchText, StringComparison.OrdinalIgnoreCase);
            }).ToList();
        }
        private ColumnMeta? GetSearchColumn()
        {
            if (_columns.Count == 0) return null;

            // 1. Prefer DisplayNameColumn if it exists
            if (!string.IsNullOrEmpty(DisplayNameColumn))
            {
                var displayCol = _columns.FirstOrDefault(c =>
                    c.Name.Equals(DisplayNameColumn, StringComparison.OrdinalIgnoreCase));
                if (displayCol != null) return displayCol;
            }

            // 2. Fallback to the first visible column (respects PrimaryKeyColumn & HiddenColumns)
            return _columns.FirstOrDefault(c => IsColumnVisible(c.Name));
        }
        #endregion

        #region Functions
        private static IReadOnlyList<ColumnMeta> BuildColumnMetadata()
        {
            var itemType = typeof(TItem);
            var props = itemType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

            var list = new List<ColumnMeta>();
            var param = Expression.Parameter(itemType, "x");

            foreach (var prop in props)
            {
                var propAccess = Expression.Property(param, prop);
                var boxExpr = Expression.Convert(propAccess, typeof(object));
                var getter = Expression.Lambda<Func<TItem, object?>>(boxExpr, param).Compile();

                var sortType = prop.PropertyType.IsValueType && Nullable.GetUnderlyingType(prop.PropertyType) == null
                    ? typeof(Nullable<>).MakeGenericType(prop.PropertyType)
                    : prop.PropertyType;

                list.Add(new ColumnMeta
                {
                    Name = prop.Name,
                    PropertyType = prop.PropertyType,
                    RadzenSortType = sortType,
                    Getter = getter
                });
            }

            return list;
        }
        private void BuildColumnMinMaxCache()
        {
            _columnMinMaxCache.Clear();
            if (_materializedData == null || _materializedData.Count == 0) return;

            foreach (var col in _columns)
            {
                double min = double.MaxValue;
                double max = double.MinValue;
                bool found = false;

                foreach (var item in _allItems!)
                {
                    if (TryGetDouble(col.Getter(item), out double val))
                    {
                        if (val < min) min = val;
                        if (val > max) max = val;
                        found = true;
                    }
                }

                _columnMinMaxCache[col.Name] = found ? (min, max) : (0, 100);
            }
        }
        protected async Task HandleRowClick(DataGridRowMouseEventArgs<TItem> args)
        {
            if (!AllowRowSelect || args.Data == null) return;

            _selectedRow = args.Data;

            if (OnRowSelect.HasDelegate)
            {
                await OnRowSelect.InvokeAsync(args.Data);
            }

            if (OnRowClick.HasDelegate)
            {
                object? id = null;
                string? name = null;

                foreach (var col in _columns)
                {
                    if (!string.IsNullOrEmpty(PrimaryKeyColumn) && col.Name.Equals(PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase))
                    {
                        id = col.Getter(args.Data);
                    }
                    else if (!string.IsNullOrEmpty(DisplayNameColumn) && col.Name.Equals(DisplayNameColumn, StringComparison.OrdinalIgnoreCase))
                    {
                        name = col.Getter(args.Data)?.ToString();
                    }
                }

                await OnRowClick.InvokeAsync((id, name));
            }
        }
        protected void HandleRowRender(RowRenderEventArgs<TItem> args)
        {
            if (_selectedRow != null && EqualityComparer<TItem>.Default.Equals(args.Data, _selectedRow))
            {
                args.Attributes["class"] = args.Attributes.TryGetValue("class", out var existing)
                    ? $"{existing} selected"
                    : "selected";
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
                : (_columnMinMaxCache.TryGetValue(colName, out var cached) ? cached : (0, 100));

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
        protected static bool TryGetDouble(object? value, out double result)
        {
            result = 0;
            if (value == null || value == DBNull.Value) return false;
            if (value is double d) { result = d; return true; }
            if (value is int i) { result = i; return true; }
            if (value is long l) { result = l; return true; }
            if (value is float f) { result = f; return true; }
            if (value is decimal dec) { result = (double)dec; return true; }
            if (value is short s) { result = s; return true; }
            if (value is uint ui) { result = ui; return true; }
            if (value is ulong ul) { result = ul; return true; }
            return double.TryParse(value.ToString(), out result);
        }
        #endregion
    }
}