namespace JEO3.Site.Dashboard
{
    public enum SqlEditorTheme
    {
        AS400,
        Light
    }

    public enum NavType
    {
        // Overview
        Overview,
        Cube3D,
        Monitoring,
        Diagrams,
        GenerateCode,
        DashboardBuilder,
        EntityGrids,
        Charts,
        Maps,
        About
    }

    public enum NavViewType
    {
        // Heo
        Landing,
        Documentation,
        // Cube Graph 3D
        CubeDatabase3D,
        CubeTables3D,
        // Monitor
        SqlMonitor,             // No Submenu
        // Diagrams
        EntityRelationDiagram,  // No Submenu
        NodeDiagram,            // No Submenu
        ClrDiagram,             // No Submenu
        // Code
        GenerateCSharpCode,
        GenerateSqlCode,
        DashboardBuilder,       // No Submenu
        Globe3D,                // No Submenu
        EntityGrids,            // No Submenu
        // Charts
        SchemaInternetGraph,
        TableInternetGraph,
        BarChart3D,
        Countour,
        HierarchyTree,
        FlowSankey,
        SchemaDepth,
        SimplexNoise,
        Panoramic2D,
        LesMiserables,
        Buildings3D,
        RadzenCharts,
        // WMI - DEAD FOR NOW
        WMI,
        // Maps
        Heatmap,
        Treemaps,
        // About
        AboutSite,
        JEO3Voxelized,
        Pacman,
        BobAnimationTest,

        // Extras - Not Really Nav Items - For Reference Only
        // Object Explorer
        ObjectExplorer,
        // Query Generation
        QueryGeneration
    }
}
