using JEO3.Diagrams;

namespace JEO3.Site.Dashboard
{
    public sealed class WSDiagramState
    {
        public DiagramType DiagramType { get; set; } = DiagramType.Node;
        public double DiagramZoom { get; set; } = 0.2;
        public GraphLayoutShape LayoutShape
        {
            get;
            set
            {
                if (field != value)
                {
                    field = value;
                    // Auto switch property buckets on runtime allocation change
                    ActiveParameters = (DiagramType == DiagramType.Node || DiagramType == DiagramType.Clr)
                        ? LayoutPresets.GetPreset(field, LayoutPresetType.JEO) : ERLayoutPresets.GetPreset(field, LayoutPresetType.JEO);
                }
            }
        } = GraphLayoutShape.KamadaKawai;
        private BaseLayoutParameters _activeParameters;
        public BaseLayoutParameters ActiveParameters
        {
            get
            {
                if (_activeParameters == null)
                {
                    _activeParameters = new KkParameters() { DiagramType = DiagramType };
                }
                return _activeParameters;
            }
            set
            {
                _activeParameters = value;
            }
        }
        public void ApplyPreset(LayoutPresetType presetType)
        {
            switch (DiagramType)
            {
                case DiagramType.Node:
                    ActiveParameters = LayoutPresets.GetPreset(LayoutShape, presetType);
                    break;
                case DiagramType.Clr:
                    ActiveParameters = LayoutPresets.GetPreset(LayoutShape, presetType);
                    break;
                case DiagramType.Er:
                    ActiveParameters = ERLayoutPresets.GetPreset(LayoutShape, presetType);
                    break;
            }
        }
    }
}