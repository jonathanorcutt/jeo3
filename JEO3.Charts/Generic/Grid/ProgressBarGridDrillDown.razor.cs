// JEOGridDrillDown.razor.cs
using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace JEO3.Charts
{
    public partial class ProgressBarGridDrillDown : IDisposable
    {
        #region Properties
        [Parameter] public DataTable? DataTable { get; set; }        // Tables
        [Parameter] public DataTable? ChildDataTable { get; set; }   // Columns
        [Parameter] public int PrimaryColumnWidth { get; set; } = 260;
        [Parameter] public bool AllowVirtualization { get; set; }
        [Parameter] public EventCallback<(object? Id, string? Name)> OnRowClick { get; set; }
        [Parameter] public EventCallback<object?> OnTableSelectionChanged { get; set; }
        [Parameter] public float FontSize { get; set; } = 10;

        private const string KeyCol = "PrimaryKeyColumn";
        [Parameter] public string? DisplayNameColumn { get; set; } = "Name";
        private Dictionary<string, Dictionary<string, (double min, double max)>> _childColumnMinMaxCache = new(StringComparer.OrdinalIgnoreCase);
        private ILookup<string, DataRow> _childByKey = Enumerable.Empty<DataRow>().ToLookup(r => "");
        private IEnumerable<IDictionary<string, object>>? _gridData;
        private Dictionary<string, (double min, double max)> _columnMinMaxCache = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, IEnumerable<IDictionary<string, object>>> _mappedChildDataCache = new();
        private IDictionary<string, object>? _selectedRow;
        private DataTable? _lastDataTable;

        private RadzenDataGrid<IDictionary<string, object>>? _grid;
        private List<IDictionary<string, object>>? _allGridData;
        private string _searchText = string.Empty;
        private DrillDownSearchTarget _searchTarget = DrillDownSearchTarget.Both;
        private sealed record SearchTargetOption(string Label, DrillDownSearchTarget Value);
        private readonly List<SearchTargetOption> _searchTargets = new()
        {
            new("All", DrillDownSearchTarget.Both),
            new("Parent", DrillDownSearchTarget.ParentOnly),
            new("Child", DrillDownSearchTarget.ChildOnly)
        };
        #endregion

        #region Initialization
        protected override void OnParametersSet()
        {
            bool dataChanged = false;

            if (!ReferenceEquals(_lastDataTable, DataTable))
            {
                _lastDataTable = DataTable;
                _allGridData = MapDataTable(DataTable).ToList();
                BuildColumnMinMaxCache();
                _mappedChildDataCache.Clear();
                dataChanged = true;
            }

            _childByKey = ChildDataTable != null && ChildDataTable.Columns.Contains(KeyCol)
                ? ChildDataTable.AsEnumerable().ToLookup(r => Key(r[KeyCol]), StringComparer.OrdinalIgnoreCase)
                : Enumerable.Empty<DataRow>().ToLookup(r => string.Empty, StringComparer.OrdinalIgnoreCase);

            if (dataChanged)
            {
                ApplySearchFilter();
            }
        }
        public void Dispose() { }
        #endregion

        #region Search
        private async Task OnSearch(ChangeEventArgs args)
        {
            _searchText = args.Value?.ToString() ?? string.Empty;
            await RefreshSearchAsync();
        }
        private async Task OnSearchTargetChanged(object? value)
        {
            await RefreshSearchAsync();
        }
        private async Task RefreshSearchAsync()
        {
            // Clear cached child slices so they re-filter against the new search term
            _mappedChildDataCache.Clear();
            ApplySearchFilter();

            // Auto-expand parents when searching children so matches are immediately visible
            if (_grid != null && !string.IsNullOrWhiteSpace(_searchText) && _searchTarget != DrillDownSearchTarget.ParentOnly)
            {
                var childCol = GetSearchColumnName(ChildDataTable);
                if (!string.IsNullOrEmpty(childCol) && _gridData != null)
                {
                    foreach (var parentRow in _gridData)
                    {
                        if (ParentHasMatchingChild(parentRow, childCol))
                        {
                            await _grid.ExpandRow(parentRow);
                        }
                    }
                }
            }
            else if (string.IsNullOrWhiteSpace(_searchText))
            {
                // Collapse All If Search Text Cleared
                await CollapseAllRows();
            }
        }
        private void ApplySearchFilter()
        {
            if (_allGridData == null)
            {
                _gridData = null;
                return;
            }

            var parentCol = GetSearchColumnName(DataTable);
            var childCol = GetSearchColumnName(ChildDataTable);

            if (string.IsNullOrWhiteSpace(_searchText))
            {
                _gridData = _allGridData;
                return;
            }

            _gridData = _allGridData.Where(parentRow =>
            {
                bool parentMatch = _searchTarget != DrillDownSearchTarget.ChildOnly &&
                                   !string.IsNullOrEmpty(parentCol) &&
                                   parentRow.TryGetValue(parentCol, out var pVal) &&
                                   pVal != null &&
                                   pVal.ToString()!.Contains(_searchText, StringComparison.OrdinalIgnoreCase);

                if (parentMatch) return true;

                bool childMatch = _searchTarget != DrillDownSearchTarget.ParentOnly &&
                                  !string.IsNullOrEmpty(childCol) &&
                                  ParentHasMatchingChild(parentRow, childCol);

                return childMatch;
            }).ToList();
        }
        private bool ParentHasMatchingChild(IDictionary<string, object> parentRow, string childCol)
        {
            if (!parentRow.TryGetValue(KeyCol, out var keyVal)) return false;

            foreach (var childRow in _childByKey[Key(keyVal)])
            {
                var cVal = childRow[childCol];
                if (cVal != null && cVal != DBNull.Value &&
                    cVal.ToString()!.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
        private string? GetSearchColumnName(DataTable? table)
        {
            if (table == null || table.Columns.Count == 0) return null;

            if (!string.IsNullOrEmpty(DisplayNameColumn) && table.Columns.Contains(DisplayNameColumn))
            {
                return DisplayNameColumn;
            }

            foreach (DataColumn col in table.Columns)
            {
                if (!col.ColumnName.Equals(KeyCol, StringComparison.OrdinalIgnoreCase))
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

            var id = !string.IsNullOrEmpty(KeyCol) &&
                     row.TryGetValue(KeyCol, out var value)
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
        private void RenderParentRow(RowRenderEventArgs<IDictionary<string, object>> args)
        {
            args.Expandable = HasChildRows(args.Data);
            if (_selectedRow != null &&
                !string.IsNullOrEmpty(KeyCol) &&
                args.Data.TryGetValue(KeyCol, out var selectedId) &&
                _selectedRow.TryGetValue(KeyCol, out var currentId) &&
                Equals(selectedId, currentId))
            {
                args.Attributes["class"] = "jeo-grid-row-selected";
            }
        }
        private void OnChildSort(DataGridColumnSortEventArgs<IDictionary<string, object>> args, IDictionary<string, object> parentRow)
        {
            var keyStr = Key(GetParentKeyValue(parentRow));
            if (!_mappedChildDataCache.TryGetValue(keyStr, out var currentData)) return;

            if (args.SortOrder == null) return;

            // Use the actual property name without the "it[]" wrapper for own C# dictionary sorting
            var propertyName = args.Column.Property.Replace("it[\"", "").Replace("\"]", "");

            object GetValue(IDictionary<string, object> row) => row.TryGetValue(propertyName, out var val) ? val : null;

            int CompareSafe(object x, object y)
            {
                if (x == null && y == null) return 0;
                if (x == null) return -1;
                if (y == null) return 1;
                return Comparer<object>.Create(CompareValues).Compare(x, y);
            }

            var sortedData = args.SortOrder == SortOrder.Ascending
                ? currentData.OrderBy(row => GetValue(row), Comparer<object>.Create(CompareSafe))
                : currentData.OrderByDescending(row => GetValue(row), Comparer<object>.Create(CompareSafe));

            _mappedChildDataCache[keyStr] = sortedData.ToList();
        }
        private Task ParentRowExpanded(IDictionary<string, object> row)
        {
            if (row == null)
            {
                return Task.CompletedTask;
            }
            object? id = GetParentKeyValue(row);

            if (id != null && OnTableSelectionChanged.HasDelegate)
            {
                //return OnTableSelectionChanged.InvokeAsync(id);
            }

            return Task.CompletedTask;
        }
        private async Task OpenDrillDown(object? id, string? name)
        {
            if (OnRowClick.HasDelegate)
            {
                await OnRowClick.InvokeAsync((id, name));
            }

            if (id != null && OnTableSelectionChanged.HasDelegate)
            {
                await OnTableSelectionChanged.InvokeAsync(id);
            }
        }
        private async Task CollapseAllRows()
        {
            if (_grid == null || _gridData == null) return;

            await _grid.CollapseRows(_gridData);
        }
        #endregion

        #region Mapping
        public IEnumerable<IDictionary<string, object>> GetCachedMappedChildData(IDictionary<string, object> parentRow)
        {
            var keyStr = Key(GetParentKeyValue(parentRow));
            if (string.IsNullOrEmpty(keyStr))
            {
                return Enumerable.Empty<IDictionary<string, object>>();
            }

            if (!_mappedChildDataCache.TryGetValue(keyStr, out var cachedData))
            {
                var childTable = GetChildDataTable(parentRow);
                var mapped = MapDataTable(childTable).ToList();

                var childCol = GetSearchColumnName(ChildDataTable);
                if (!string.IsNullOrWhiteSpace(_searchText) &&
                    _searchTarget != DrillDownSearchTarget.ParentOnly &&
                    !string.IsNullOrEmpty(childCol))
                {
                    var filteredChildren = mapped.Where(c =>
                        c.TryGetValue(childCol, out var cVal) &&
                        cVal != null &&
                        cVal.ToString()!.Contains(_searchText, StringComparison.OrdinalIgnoreCase)
                    ).ToList();

                    // If children matched, show only matching children;
                    // if only the parent name matched in "All" mode, show all its children.
                    if (filteredChildren.Count > 0 || _searchTarget == DrillDownSearchTarget.ChildOnly)
                    {
                        mapped = filteredChildren;
                    }
                }

                cachedData = mapped;
                _mappedChildDataCache[keyStr] = cachedData;
            }

            return cachedData;
        }
        private IEnumerable<IDictionary<string, object>> MapDataTable(DataTable? dt)
        {
            var list = new List<IDictionary<string, object>>();
            if (dt == null) return list;

            foreach (DataRow row in dt.Rows)
            {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (DataColumn col in dt.Columns)
                {
                    dict[col.ColumnName] = row[col] == DBNull.Value ? null : row[col];
                }
                list.Add(dict);
            }
            return list;
        }
        private DataTable? GetChildDataTable(IDictionary<string, object> parentRow)
        {
            if (ChildDataTable == null || !parentRow.TryGetValue(KeyCol, out var v)) return null;

            var rows = _childByKey[Key(v)].ToList();
            if (rows.Count == 0) return null;

            var segment = ChildDataTable.Clone();
            foreach (var row in rows) segment.ImportRow(row);
            return segment;
        }
        #endregion

        #region Helpers
        private static string Key(object? v) => (v == null || v == DBNull.Value) ? string.Empty : v.ToString()!.Trim();
        private bool HasChildRows(IDictionary<string, object> parentRow) =>
            parentRow.TryGetValue(KeyCol, out var v) && _childByKey[Key(v)].Any();
        #endregion

        #region Functions
        private object? GetParentKeyValue(IDictionary<string, object> row)
        {
            if (row.ContainsKey(KeyCol))
            {
                return row[KeyCol];
            }
            return null;
        }
        private string GetKeyText(object val) { return val?.ToString()?.Trim() ?? ""; }
        private bool TryGetDouble(object value, out double val)
        {
            val = 0; if (value == null || value == DBNull.Value) return false;
            return double.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out val);
        }
        private string GetDynamicRainbowColor(int index, int total)
        {
            if (total <= 0) return "#0078d4";
            double hue = (double)index / total * 360;
            return $"hsl({hue}, 70%, 45%)";
        }
        private static string GetColumnPropertyExpression(string name, Type type)
        {
            var expression = $@"it[""{name}""].ToString()";

            if (type == typeof(int) ||
                type == typeof(long) ||
                type == typeof(short) ||
                type == typeof(byte))
            {
                return $"int.Parse({expression})";
            }

            if (type == typeof(decimal) ||
                type == typeof(double) ||
                type == typeof(float))
            {
                return $"double.Parse({expression})";
            }

            if (type == typeof(DateTime))
            {
                return $"DateTime.Parse({expression})";
            }

            return expression;
        }
        private int CompareValues(object? x, object? y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            if (x is IComparable cx && y is IComparable cy)
            {
                try { return cx.CompareTo(cy); } catch { }
            }
            return string.Compare(x.ToString(), y.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        #endregion

        #region Min/Max
        private void BuildColumnMinMaxCache()
        {
            _columnMinMaxCache.Clear();
            if (DataTable == null) return;

            foreach (DataColumn col in DataTable.Columns)
            {
                _columnMinMaxCache[col.ColumnName] = GetColumnMinMax(DataTable, col.ColumnName);
            }
        }
        private (double min, double max) GetColumnMinMax(DataTable? dt, string colName)
        {
            if (dt == null || dt.Rows.Count == 0 || !dt.Columns.Contains(colName))
            {
                return (0, 0);
            }
            double min = double.MaxValue;
            double max = double.MinValue;
            bool hasValues = false;
            foreach (DataRow row in dt.Rows)
            {
                var valObj = row[colName];
                if (TryGetDouble(valObj, out double val))
                {
                    if (val < min) min = val;
                    if (val > max) max = val;
                    hasValues = true;
                }
            }
            return hasValues ? (min, max) : (0, 0);
        }
        private (double min, double max) GetCachedColumnMinMax(string colName)
        {
            return _columnMinMaxCache.TryGetValue(colName, out var cached) ? cached : (0, 0);
        }
        private (double min, double max) GetChildColumnMinMax(DataTable? childTable, string colName)
        {
            try
            {
                if (childTable == null) return (0, 0);

                string cacheKey = $"{childTable.Rows.Count}_{colName}";

                if (!_childColumnMinMaxCache.ContainsKey(cacheKey))
                {
                    _childColumnMinMaxCache[cacheKey] = new Dictionary<string, (double, double)>();
                    foreach (DataColumn col in childTable.Columns)
                    {
                        _childColumnMinMaxCache[cacheKey][col.ColumnName] = GetColumnMinMax(childTable, col.ColumnName);
                    }
                }

                return _childColumnMinMaxCache[cacheKey].TryGetValue(colName, out var cached) ? cached : (0, 0);
            }
            catch (Exception ex)
            {
                var gptSucks = $"Error in GetChildColumnMinMax: {ex.Message}";
                return (0, 0);
            }
        }
        #endregion
    }
}