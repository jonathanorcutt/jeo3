using JEO3.Core;

namespace JEO3.Charts.Monitoring
{
    internal static class ChartThemePresets
    {
        #region Presets
        public static ChartTheme HighContrastDark => new()
        {
            Name = "High Contrast",
            BackgroundColor = ColorHex.PureBlack,
            TextColor = ColorHex.PureWhite,
            AxisLineColor = "rgb(79, 209, 197)",
            GridLineColor = "rgba(255, 255, 255, 0.18)",
            TooltipBorder = ColorHex.PureWhite,
            SeriesPrimary = ColorHex.VividLime,
            SeriesSecondary = ColorHex.ElectricCyan,
            SeriesTertiary = ColorHex.HotCoralPink,
            SeriesQuaternary = ColorHex.PureGold
        };

        public static ChartTheme Green => new()
        {
            Name = "Matrix Green",
            BackgroundColor = "#070c09",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.MatrixGreen,
            GridLineColor = "rgba(0, 255, 65, 0.14)",
            TooltipBorder = ColorHex.MatrixGreen,
            SeriesPrimary = ColorHex.MatrixGreen,
            SeriesSecondary = ColorHex.TronCyan,
            SeriesTertiary = ColorHex.HyperPurple,
            SeriesQuaternary = ColorHex.AmberOrange
        };

        public static ChartTheme Cyan => new()
        {
            Name = "Tron Cyan",
            BackgroundColor = "#060d10",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.TronCyan,
            GridLineColor = "rgba(0, 229, 255, 0.15)",
            TooltipBorder = ColorHex.ElectricCyan,
            SeriesPrimary = ColorHex.TronCyan,
            SeriesSecondary = ColorHex.NeonOrange,
            SeriesTertiary = ColorHex.NeonLavender,
            SeriesQuaternary = ColorHex.ElectricLime
        };

        public static ChartTheme Blue => new()
        {
            Name = "Cyber Blue",
            BackgroundColor = "#070b14",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.ElectricDodger,
            GridLineColor = "rgba(0, 132, 255, 0.15)",
            TooltipBorder = ColorHex.NeonBlue,
            SeriesPrimary = ColorHex.ElectricDodger,
            SeriesSecondary = ColorHex.NeonLime,
            SeriesTertiary = ColorHex.DeepWarmPink,
            SeriesQuaternary = ColorHex.PureGold
        };

        public static ChartTheme Ultraviolet => new()
        {
            Name = "Ultraviolet",
            BackgroundColor = "#0b0714",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.UltravioletGlow,
            GridLineColor = "rgba(98, 0, 234, 0.18)",
            TooltipBorder = ColorHex.NeonLavender,
            SeriesPrimary = ColorHex.UltravioletGlow,
            SeriesSecondary = ColorHex.Aquamarine,
            SeriesTertiary = ColorHex.NeonLavender,
            SeriesQuaternary = ColorHex.CanaryYellow
        };

        public static ChartTheme Purple => new()
        {
            Name = "Plasma Purple",
            BackgroundColor = "#0f0714",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.PlasmaPurple,
            GridLineColor = "rgba(170, 0, 255, 0.15)",
            TooltipBorder = ColorHex.ElectricOrchid,
            SeriesPrimary = ColorHex.HyperPurple,
            SeriesSecondary = ColorHex.AcidLime,
            SeriesTertiary = ColorHex.TronCyan,
            SeriesQuaternary = ColorHex.AmberOrange
        };

        public static ChartTheme Pink => new()
        {
            Name = "Vaporwave Pink",
            BackgroundColor = "#120711",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.WarmPink,
            GridLineColor = "rgba(255, 105, 180, 0.15)",
            TooltipBorder = ColorHex.DeepWarmPink,
            SeriesPrimary = ColorHex.DeepWarmPink,
            SeriesSecondary = ColorHex.ElectricCyan,
            SeriesTertiary = ColorHex.SynthwavePurple,
            SeriesQuaternary = ColorHex.LemonYellow
        };

        public static ChartTheme Red => new()
        {
            Name = "Crimson Pulse",
            BackgroundColor = "#120709",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.ElectricRed,
            GridLineColor = "rgba(255, 0, 63, 0.15)",
            TooltipBorder = ColorHex.CrimsonRed,
            SeriesPrimary = ColorHex.ElectricRed,
            SeriesSecondary = ColorHex.TronCyan,
            SeriesTertiary = ColorHex.PureGold,
            SeriesQuaternary = ColorHex.NeonLavender
        };

        public static ChartTheme Orange => new()
        {
            Name = "Solar Flare",
            BackgroundColor = "#120b06",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.NeonOrange,
            GridLineColor = "rgba(255, 103, 0, 0.15)",
            TooltipBorder = ColorHex.VividOrange,
            SeriesPrimary = ColorHex.NeonOrange,
            SeriesSecondary = ColorHex.IntenseBlurple,
            SeriesTertiary = ColorHex.SpringGreen,
            SeriesQuaternary = ColorHex.Turquoise
        };

        public static ChartTheme Yellow => new()
        {
            Name = "Volt Yellow",
            BackgroundColor = "#100f06",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.CanaryYellow,
            GridLineColor = "rgba(255, 239, 0, 0.14)",
            TooltipBorder = ColorHex.ElectricMustard,
            SeriesPrimary = ColorHex.CanaryYellow,
            SeriesSecondary = ColorHex.HyperPurple,
            SeriesTertiary = ColorHex.ElectricDodger,
            SeriesQuaternary = ColorHex.HotCoralPink
        };

        public static ChartTheme Emerald => new()
        {
            Name = "Emerald Jade",
            BackgroundColor = "#060f0c",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.EmeraldGreen,
            GridLineColor = "rgba(80, 200, 120, 0.15)",
            TooltipBorder = ColorHex.SpringGreen,
            SeriesPrimary = ColorHex.EmeraldGreen,
            SeriesSecondary = ColorHex.PureGold,
            SeriesTertiary = ColorHex.OrchidPurple,
            SeriesQuaternary = ColorHex.BabyBlue
        };

        public static ChartTheme Gold => new()
        {
            Name = "Royal Gold",
            BackgroundColor = "#0f0c06",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.PureGold,
            GridLineColor = "rgba(255, 215, 0, 0.14)",
            TooltipBorder = ColorHex.MetallicGold,
            SeriesPrimary = ColorHex.PureGold,
            SeriesSecondary = ColorHex.RoyalBlurple,
            SeriesTertiary = ColorHex.Turquoise,
            SeriesQuaternary = ColorHex.RoseGold
        };

        public static ChartTheme Copper => new()
        {
            Name = "Steampunk Copper",
            BackgroundColor = "#100a07",
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.Copper,
            GridLineColor = "rgba(184, 115, 51, 0.16)",
            TooltipBorder = ColorHex.Bronze,
            SeriesPrimary = ColorHex.Copper,
            SeriesSecondary = ColorHex.CyberTeal,
            SeriesTertiary = ColorHex.Champagne,
            SeriesQuaternary = ColorHex.SoftCornflower
        };

        public static ChartTheme ObsidianSilver => new()
        {
            Name = "Obsidian Silver",
            BackgroundColor = ColorHex.Obsidian,
            TextColor = ColorHex.PureWhite,
            AxisLineColor = ColorHex.MetallicSilver,
            GridLineColor = "rgba(176, 196, 222, 0.15)",
            TooltipBorder = ColorHex.PlatinumSilver,
            SeriesPrimary = ColorHex.PlatinumSilver,
            SeriesSecondary = ColorHex.SkyDodger,
            SeriesTertiary = ColorHex.MintGreen,
            SeriesQuaternary = ColorHex.PeachCream
        };

        public static List<ChartTheme> AllThemes => new()
        {
            HighContrastDark,
            Green,
            Cyan,
            Blue,
            Ultraviolet,
            Purple,
            Pink,
            Red,
            Orange,
            Yellow,
            Emerald,
            Gold,
            Copper,
            ObsidianSilver
        };
        #endregion
        //#region Presets
        //public static ChartTheme Green => new()
        //{
        //    Name = "Matrix Green",
        //    BackgroundColor = "#0a0c10",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#00ff41",
        //    GridLineColor = "rgba(0, 255, 65, 0.12)",
        //    TooltipBorder = "#00ff41",
        //    SeriesPrimary = ColorHex.MatrixGreen,
        //    SeriesSecondary = ColorHex.NeonBlue,
        //    SeriesTertiary = ColorHex.Purple,
        //    SeriesQuaternary = ColorHex.Orange
        //};
        //public static ChartTheme Blue => new()
        //{
        //    Name = "Cyber Blue",
        //    BackgroundColor = "#080e18",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#0084FF",
        //    GridLineColor = "rgba(0, 132, 255, 0.15)",
        //    TooltipBorder = "#0084FF",
        //    SeriesPrimary = ColorHex.ElectricDodger,
        //    SeriesSecondary = ColorHex.NeonLime,
        //    SeriesTertiary = ColorHex.BrightPurple,
        //    SeriesQuaternary = ColorHex.AmberOrange
        //};
        //public static ChartTheme Pink => new()
        //{
        //    Name = "Vaporwave Pink",
        //    BackgroundColor = "#120814",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#FF69B4",
        //    GridLineColor = "rgba(255, 105, 180, 0.15)",
        //    TooltipBorder = "#FF69B4",
        //    SeriesPrimary = ColorHex.WarmPink,
        //    SeriesSecondary = ColorHex.AlienLime,
        //    SeriesTertiary = ColorHex.ElectricPurple,
        //    SeriesQuaternary = ColorHex.Yellow
        //};
        //public static ChartTheme Orange => new()
        //{
        //    Name = "Orange",
        //    BackgroundColor = "#120814",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#ffaa00",
        //    GridLineColor = "rgba(255, 175, 0, 0.15)",
        //    TooltipBorder = "#ffaa00",
        //    SeriesPrimary = ColorHex.VividOrange,
        //    SeriesSecondary = ColorHex.IntenseBlurple,
        //    SeriesTertiary = ColorHex.Lime,
        //    SeriesQuaternary = ColorHex.White
        //}; 
        //public static ChartTheme Purple => new()
        //{
        //    Name = "Purple",
        //    BackgroundColor = "#120814",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = ColorHex.PlasmaPurple,
        //    GridLineColor = "rgba(170, 0, 255, 0.15)",
        //    TooltipBorder = ColorHex.ElectricOrchid,
        //    SeriesPrimary = ColorHex.HyperPurple,
        //    SeriesSecondary = ColorHex.AcidLime,
        //    SeriesTertiary = ColorHex.AmberOrange,
        //    SeriesQuaternary = ColorHex.OffWhite
        //};
        //public static ChartTheme Red => new()
        //{
        //    Name = "Red",
        //    BackgroundColor = "#120814",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#ff0019",
        //    GridLineColor = "rgba(255, 0, 0, 0.15)",
        //    TooltipBorder = "#ff0019",
        //    SeriesPrimary = ColorHex.CherryRed,
        //    SeriesSecondary = ColorHex.CyberPurple,
        //    SeriesTertiary = ColorHex.ClassicMustard,
        //    SeriesQuaternary = ColorHex.NeonLime
        //};
        //public static ChartTheme Yellow => new()
        //{
        //    Name = "Yellow",
        //    BackgroundColor = "#120814",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#f6ff00",
        //    GridLineColor = "rgba(255, 255, 0, 0.15)",
        //    TooltipBorder = "#f6ff00",
        //    SeriesPrimary = ColorHex.ElectricMustard,
        //    SeriesSecondary = ColorHex.SunsetPink,
        //    SeriesTertiary = ColorHex.Blue,
        //    SeriesQuaternary = ColorHex.VividOrange
        //};
        //public static ChartTheme HighContrastDark => new()
        //{
        //    Name = "High Contrast",
        //    BackgroundColor = "#000000",
        //    TextColor = ColorHex.PureWhite,
        //    AxisLineColor = "#FFFFFF",
        //    GridLineColor = "rgba(255, 255, 255, 0.2)",
        //    TooltipBorder = "#FFFFFF",
        //    SeriesPrimary = ColorHex.VividLime,
        //    SeriesSecondary = ColorHex.DodgerBlue,
        //    SeriesTertiary = ColorHex.WarmPinky,
        //    SeriesQuaternary = ColorHex.Yellow
        //};
        //public static List<ChartTheme> AllThemes => new()
        //{
        //    HighContrastDark, Green, Blue, Pink, Orange, Red, Purple, Yellow
        //};
        //#endregion


        #region Helpers
        public static ChartTheme FromEnum(ChartThemeType themeType) => themeType switch
        {
            ChartThemeType.Default => HighContrastDark,
            ChartThemeType.Blue => Blue,
            ChartThemeType.Copper => Copper,
            ChartThemeType.Cyan => Cyan,
            ChartThemeType.Emerald => Emerald,
            ChartThemeType.Gold => Gold,
            ChartThemeType.Green => Green,
            ChartThemeType.ObsidianSilver => ObsidianSilver,
            ChartThemeType.Orange => Orange,
            ChartThemeType.Pink => Pink,
            ChartThemeType.Purple => Purple,
            ChartThemeType.Red => Red,
            ChartThemeType.Ultraviolet => Ultraviolet,
            ChartThemeType.Yellow => Yellow,
            _ => HighContrastDark
        };
        #endregion
    }
}
