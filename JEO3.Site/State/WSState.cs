using JEO3.Site.Pages.Dashboard.Models;

namespace JEO3.Site.Dashboard
{
    /// <summary>
    /// Holds UI presentation state values to separate layout overhead from metadata engines.
    /// </summary>
    public sealed class WSUiState
    {      
        public WSDiagramSettingsState Settings { get; set; } = new();

        // ER
        public WSDiagramState ERDiagram { get; set; } = new() { DiagramType = Diagrams.DiagramType.Er, DiagramZoom = .05, LayoutShape = Diagrams.GraphLayoutShape.KamadaKawai };
        // Node
        public WSDiagramState Diagram { get; set; } = new() { DiagramType = Diagrams.DiagramType.Node, DiagramZoom = 1.05, LayoutShape = Diagrams.GraphLayoutShape.FruchtermanReingold };
        // Clr
        public WSDiagramState ClrDiagram { get; set; } = new() { DiagramType = Diagrams.DiagramType.Clr, DiagramZoom = .92, LayoutShape = Diagrams.GraphLayoutShape.KamadaKawai };

        public WSNavState Nav { get; set; } = new();
        public WSAppearanceState Appearance { get; set; } = new();
        public WSGridState Grids { get; set; } = new();
    }
}
