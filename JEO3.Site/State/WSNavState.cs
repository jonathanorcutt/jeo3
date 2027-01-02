using JEO3.Site.Dashboard;

namespace JEO3.Site.Pages.Dashboard.Models
{
    public sealed class WSNavState
    {
        public bool ShowObjectExplorerPane { get; set; } = false;
        public NavType SelectedCategory { get; internal set; } = NavType.Overview;
        public NavViewType SelectedView { get; internal set; } = NavViewType.Landing;
        public static bool ShouldShowObjectExplorer(NavViewType view) => view switch
        {
            // YES
            NavViewType.EntityRelationDiagram or
            NavViewType.NodeDiagram or
            NavViewType.ClrDiagram or
            NavViewType.GenerateCSharpCode or
            NavViewType.GenerateSqlCode or
            NavViewType.HierarchyTree or
            NavViewType.FlowSankey or
            NavViewType.SchemaDepth or
            NavViewType.SimplexNoise or
            NavViewType.LesMiserables or
            NavViewType.TableInternetGraph or
            NavViewType.CubeDatabase3D or
            NavViewType.CubeTables3D or
            NavViewType.RadzenCharts => true,

            // NO (SqlMonitor, ClrDiagram, DashboardBuilder, Globe3D, EntityGrids, BarChart3D, Countour, Panoramic2D, Heatmap, Treemaps, AboutSite, JEO3Voxelized)
            _ => false
        };
    }
}
