using JEO3.Core;

namespace JEO3.Charts.Monitoring
{
    internal static class ChartThemePresets
    {
        #region Presets
        public static ChartTheme Green => new()
        {
            Name = "Matrix Green",
            BackgroundColor = "#0a0c10",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#00ff41",
            GridLineColor = "rgba(0, 255, 65, 0.12)",
            TooltipBorder = "#00ff41",
            SeriesPrimary = ColorHex.MatrixGreen,
            SeriesSecondary = ColorHex.NeonBlue,
            SeriesTertiary = ColorHex.Purple,
            SeriesQuaternary = ColorHex.Orange
        };
        public static ChartTheme Blue => new()
        {
            Name = "Cyber Blue",
            BackgroundColor = "#080e18",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#0084FF",
            GridLineColor = "rgba(0, 132, 255, 0.15)",
            TooltipBorder = "#0084FF",
            SeriesPrimary = ColorHex.ElectricDodger,
            SeriesSecondary = ColorHex.NeonLime,
            SeriesTertiary = ColorHex.BrightPurple,
            SeriesQuaternary = ColorHex.AmberOrange
        };
        public static ChartTheme Pink => new()
        {
            Name = "Vaporwave Pink",
            BackgroundColor = "#120814",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#FF69B4",
            GridLineColor = "rgba(255, 105, 180, 0.15)",
            TooltipBorder = "#FF69B4",
            SeriesPrimary = ColorHex.WarmPink,
            SeriesSecondary = ColorHex.AlienLime,
            SeriesTertiary = ColorHex.ElectricPurple,
            SeriesQuaternary = ColorHex.Yellow
        };
        public static ChartTheme Orange => new()
        {
            Name = "Orange",
            BackgroundColor = "#120814",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#ffaa00",
            GridLineColor = "rgba(255, 175, 0, 0.15)",
            TooltipBorder = "#ffaa00",
            SeriesPrimary = ColorHex.VividOrange,
            SeriesSecondary = ColorHex.IntenseBlurple,
            SeriesTertiary = ColorHex.Lime,
            SeriesQuaternary = ColorHex.White
        };
        public static ChartTheme Purple => new()
        {
            Name = "Red",
            BackgroundColor = "#120814",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#9900ff",
            GridLineColor = "rgba(153, 0, 255, 0.15)",
            TooltipBorder = "#9900ff",
            SeriesPrimary = ColorHex.CyberPurple,
            SeriesSecondary = ColorHex.AcidLime,
            SeriesTertiary = ColorHex.AmberOrange,
            SeriesQuaternary = ColorHex.OffWhite
        };
        public static ChartTheme Red => new()
        {
            Name = "Red",
            BackgroundColor = "#120814",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#ff0019",
            GridLineColor = "rgba(255, 0, 0, 0.15)",
            TooltipBorder = "#ff0019",
            SeriesPrimary = ColorHex.CherryRed,
            SeriesSecondary = ColorHex.CyberPurple,
            SeriesTertiary = ColorHex.ClassicMustard,
            SeriesQuaternary = ColorHex.NeonLime
        };
        public static ChartTheme Yellow => new()
        {
            Name = "Yellow",
            BackgroundColor = "#120814",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#f6ff00",
            GridLineColor = "rgba(255, 255, 0, 0.15)",
            TooltipBorder = "#f6ff00",
            SeriesPrimary = ColorHex.ElectricMustard,
            SeriesSecondary = ColorHex.SunsetPink,
            SeriesTertiary = ColorHex.Blue,
            SeriesQuaternary = ColorHex.VividOrange
        };
        public static ChartTheme HighContrastDark => new()
        {
            Name = "High Contrast",
            BackgroundColor = "#000000",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "#FFFFFF",
            GridLineColor = "rgba(255, 255, 255, 0.2)",
            TooltipBorder = "#FFFFFF",
            SeriesPrimary = ColorHex.VividLime,
            SeriesSecondary = ColorHex.DodgerBlue,
            SeriesTertiary = ColorHex.WarmPinky,
            SeriesQuaternary = ColorHex.Yellow
        };
        public static List<ChartTheme> AllThemes => new()
        {
            HighContrastDark, Green, Blue, Pink, Orange, Red, Purple, Yellow
        };
        #endregion


        #region Helpers
        public static ChartTheme FromEnum(ChartThemeType themeType) => themeType switch
        {
            ChartThemeType.Default => HighContrastDark,
            ChartThemeType.Green => Green,
            ChartThemeType.Blue => Blue,
            ChartThemeType.Orange => Orange,
            ChartThemeType.Pink => Pink,
            ChartThemeType.Red => Red,
            ChartThemeType.Yellow => Yellow,
            _ => HighContrastDark
        };
        #endregion
    }
}
