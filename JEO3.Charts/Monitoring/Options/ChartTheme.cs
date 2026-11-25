using JEO3.Core;

namespace JEO3.Charts.Monitoring
{
    public sealed class ChartTheme
    {
        public string Name { get; set; } = "Matrix Green";
        public string BackgroundColor { get; set; } = "#0a0c10";
        public string TextColor { get; set; } = ColorHex.White;
        public string TextDimColor { get; set; } = "#a0a0a0";
        public string AxisLineColor { get; set; } = "#00ff41";
        public string GridLineColor { get; set; } = "rgba(0, 255, 65, 0.12)";
        public string TooltipBg { get; set; } = "rgba(10, 12, 16, 0.92)";
        public string TooltipBorder { get; set; } = "#00ff41";

        public string FontFamily { get; set; } = "Consolas, 'Courier New', ui-monospace, monospace";
        public int AxisFontSize { get; set; } = 12;
        public int LegendFontSize { get; set; } = 11;

        // Series Color Palette
        public string SeriesPrimary { get; set; } = ColorHex.ToxicGreen;
        public string SeriesSecondary { get; set; } = ColorHex.NeonBlue;
        public string SeriesTertiary { get; set; } = ColorHex.Purple;
        public string SeriesQuaternary { get; set; } = ColorHex.Orange;
        public string CriticalRed { get; set; } = ColorHex.DarkRed;
    }
}
