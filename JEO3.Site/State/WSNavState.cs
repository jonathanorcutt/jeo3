using JEO3.Site.Dashboard;

namespace JEO3.Site.Pages.Dashboard.Models
{
    public sealed class WSNavState
    {
        public bool ShowObjectExplorerPane { get; set; } = false;
        public NavType SelectedCategory { get; internal set; } = NavType.Overview;
        public NavViewType SelectedView { get; internal set; } = NavViewType.Landing;
        public IDictionary<NavViewType, bool> ViewInitializedStates { get; } =
            Enum.GetValues<NavViewType>().ToDictionary(view => view, _ => false);

        public static bool ShouldShowObjectExplorer(NavViewType view) => view switch
        {
            // YES
            NavViewType.EntityRelationDiagram or
            NavViewType.NodeDiagram or
            NavViewType.ClrDiagram or
            NavViewType.GenerateCode or
            NavViewType.HierarchyTree or
            NavViewType.FlowSankey or
            NavViewType.SchemaDepth or
            NavViewType.SimplexNoise or
            NavViewType.LesMiserables or
            NavViewType.TableInternetGraph or
            NavViewType.Cube3DTables or
            NavViewType.RadzenCharts => true,

            // NO (SqlMonitor, ClrDiagram, DashboardBuilder, Globe3D, EntityGrids, BarChart3D, Countour, Panoramic2D, Heatmap, Treemaps, AboutSite, JEO3Voxelized)
            _ => false
        };
    }
}
