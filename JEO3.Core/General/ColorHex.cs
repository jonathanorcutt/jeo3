using System.Globalization;

namespace JEO3.Core
{
    public static class ColorHex
    {
        // General
        public static readonly string DarkRed = "#e00012";
        public static readonly string WarmPinky = "#ff004c";
        public static readonly string Lime = "#00ff00";
        public static readonly string Pink = "#E8006C";
        public static readonly string Blue = "#0048FF";
        public static readonly string Yellow = "#FFF800";
        public static readonly string Purple = "#E600FF";
        public static readonly string Red = "#FF0000";
        public static readonly string Orange = "#FE8100";
        public static readonly string White = "#FFFFFF";
        public static readonly string Black = "#000000";
        public static readonly string Transparent = "transparent";

        // Personal Favorites
        public static readonly string MatrixGreen = "#00FF41";
        public static readonly string MatrixDark = "#003B12";
        public static readonly string MatrixDim = "#006B24";
        public static readonly string MatrixGlow = "#00FF41";

        // VIVID LIME GREENS (15)
        public static readonly string VividLime = "#00FF00";
        public static readonly string BrightLime = "#32CD32";
        public static readonly string ElectricLime = "#CCFF00";
        public static readonly string NeonLime = "#56FF03";
        public static readonly string AcidLime = "#BFFF00";
        public static readonly string RadioactiveLime = "#97FF00";
        public static readonly string ToxicGreen = "#66FF00";
        public static readonly string KeyLime = "#A4F419";
        public static readonly string CitrusLime = "#7FFF00";
        public static readonly string LaserLime = "#A8FF14";
        public static readonly string CyberLime = "#D1FF00";
        public static readonly string AlienLime = "#4DEEEA";
        public static readonly string BitterLime = "#A1E524";
        public static readonly string SlimeGreen = "#2FFF00";
        public static readonly string IntenseLime = "#1BFF3A";
        public static readonly string EmeraldGreen = "#50C878";
        public static readonly string JadeGreen = "#00A86B";
        public static readonly string MintGreen = "#98FF98";
        public static readonly string SpringGreen = "#00FF7F";
        public static readonly string ForestGreen = "#228B22";
        public static readonly string SeafoamGreen = "#2E8B57";

        // WARM PINKS (15)
        public static readonly string WarmPink = "#FF69B4";
        public static readonly string DeepWarmPink = "#FF1493";
        public static readonly string HotCoralPink = "#FF5E7E";
        public static readonly string SalmonPink = "#FF91A4";
        public static readonly string WatermelonPink = "#FC6C85";
        public static readonly string FlamingoPink = "#FC8EAC";
        public static readonly string BubblegumPink = "#FF6B8B";
        public static readonly string TaffyPink = "#F470A7";
        public static readonly string RoseWarmth = "#E05A87";
        public static readonly string PunchPink = "#F23D77";
        public static readonly string CoralRose = "#FF7272";
        public static readonly string SunsetPink = "#FD5E53";
        public static readonly string CreamsiclePink = "#FF7F7F";
        public static readonly string SoftFuchsia = "#E11584";
        public static readonly string FiestaPink = "#E84393";

        // CORNFLOWER & DODGER BLUES (15)
        public static readonly string CornflowerBlue = "#6495ED";
        public static readonly string LightCornflower = "#93B7FF";
        public static readonly string SoftCornflower = "#81A4E3";
        public static readonly string DeepCornflower = "#4D7AD2";
        public static readonly string DodgerBlue = "#1E90FF";
        public static readonly string LightDodgerBlue = "#5CAFFF";
        public static readonly string ElectricDodger = "#0084FF";
        public static readonly string DeepDodgerBlue = "#0070E0";
        public static readonly string SkyDodger = "#3399FF";
        public static readonly string AeroBlue = "#4FA4F3";
        public static readonly string NeonBlue = "#00A3FF";
        public static readonly string SonicBlue = "#0066FF";
        public static readonly string LaserBlue = "#007FFF";
        public static readonly string ClassicBlue = "#3A7AF2";
        public static readonly string CobaltDodger = "#2563EB";
        public static readonly string ElectricCyan = "#00FFFF";
        public static readonly string TronCyan = "#00E5FF";
        public static readonly string DeepTeal = "#008080";
        public static readonly string CyberTeal = "#00BFA5";
        public static readonly string Turquoise = "#40E0D0";
        public static readonly string Aquamarine = "#7FFFD4";
        public static readonly string IceCyan = "#B2EBF2";
        public static readonly string BabyBlue = "#89CFF0";

        // PURPLE, BLURPLE, & VIOLET (15)
        public static readonly string DeepPurple = "#800080";
        public static readonly string BrightPurple = "#9B5DE5";
        public static readonly string ElectricPurple = "#A020F0";
        public static readonly string NeonPurple = "#B5179E";
        public static readonly string CyberPurple = "#7209B7";
        public static readonly string Blurple = "#5865F2";
        public static readonly string DeepBlurple = "#404EED";
        public static readonly string IntenseBlurple = "#4361EE";
        public static readonly string LightBlurple = "#7983F5";
        public static readonly string RoyalBlurple = "#3F37C9";
        public static readonly string TrueViolet = "#8A2BE2";
        public static readonly string ElectricViolet = "#8F00FF";
        public static readonly string DarkViolet = "#9400D3";
        public static readonly string VividViolet = "#9F11FF";
        public static readonly string AmethystViolet = "#9966CC";

        // MUSTARD & ORANGE (15)
        public static readonly string ClassicMustard = "#E1AD01";
        public static readonly string SpicyMustard = "#D3A625";
        public static readonly string DarkMustard = "#A88604";
        public static readonly string HoneyMustard = "#E3B448";
        public static readonly string ElectricMustard = "#FFDB58";
        public static readonly string VividOrange = "#FFA500";
        public static readonly string OrangeRed = "#FF4500";
        public static readonly string NeonOrange = "#FF6700";
        public static readonly string SafetyOrange = "#FF5F1F";
        public static readonly string Tangerine = "#F28500";
        public static readonly string SunsetOrange = "#FD5E53";
        public static readonly string TigerOrange = "#E65C00";
        public static readonly string BurntOrange = "#CC5500";
        public static readonly string AmberOrange = "#FFBF00";
        public static readonly string CitrusOrange = "#FF7F00";

        // RED / BLUE BLENDS & DUOS (10)
        public static readonly string CrimsonRed = "#DC143C";
        public static readonly string ElectricRed = "#FF003F";
        public static readonly string PureBlue = "#0000FF";
        public static readonly string IntenseBlue = "#002FA7";
        public static readonly string RedBlueBlend = "#990099";
        public static readonly string MagentaRed = "#D10056";
        public static readonly string Ultramarine = "#120A8F";
        public static readonly string CherryRed = "#D2143A";
        public static readonly string RoyalBlue = "#4169E1";
        public static readonly string RubyRed = "#9B111E";
        // PURPLE
        public static readonly string ImperialPurple = "#66023C";
        public static readonly string RoyalPurple = "#7851A9";
        public static readonly string MajesticPurple = "#6A0DAD";
        public static readonly string VelvetPurple = "#4B0082";
        public static readonly string MidnightPurple = "#2E0854";
        public static readonly string DarkPlum = "#301934";
        public static readonly string HyperPurple = "#BC13FE";
        public static readonly string SynthwavePurple = "#D500F9";
        public static readonly string PlasmaPurple = "#AA00FF";
        public static readonly string UltravioletGlow = "#6200EA";
        public static readonly string OrchidPurple = "#DA70D6";
        public static readonly string ElectricOrchid = "#BF00FF";
        public static readonly string NeonLavender = "#E040FB";
        public static readonly string GrapePurple = "#6F2DA8";
        public static readonly string ByzantinePurple = "#702963";

        // SILVER (5)
        public static readonly string BrightSilver = "#E0E0E0";
        public static readonly string ClassicSilver = "#C0C0C0";
        public static readonly string MetallicSilver = "#B0C4DE";
        public static readonly string DarkSilver = "#A9A9A9";
        public static readonly string PlatinumSilver = "#E5E4E2";

        // BLACK, WHITE, & GRAY (10)
        public static readonly string PureWhite = "#FFFFFF";
        public static readonly string OffWhite = "#F8F9FA";
        public static readonly string LightGray = "#D3D3D3";
        public static readonly string MediumGray = "#808080";
        public static readonly string DarkGray = "#404040";
        public static readonly string CharcoalGray = "#2F4F4F";
        public static readonly string JetBlack = "#0A0A0A";
        public static readonly string PureBlack = "#000000";
        public static readonly string SlateGray = "#708090";
        public static readonly string DimGray = "#696969";
        // YELLOW
        public static readonly string PureGold = "#FFD700";
        public static readonly string MetallicGold = "#D4AF37";
        public static readonly string LemonYellow = "#FFF44F";
        public static readonly string CanaryYellow = "#FFEF00";
        // RANDOMS & SPECTRUM FILLERS (30)
        public static readonly string Champagne = "#F7E7CE";
        public static readonly string PeachCream = "#FFDAB9";
        public static readonly string SoftLavender = "#E6E6FA";
        public static readonly string PastelLilac = "#C8A2C8";
        public static readonly string BlushPink = "#FFB6C1";
        public static readonly string Copper = "#B87333";
        public static readonly string Bronze = "#CD7F32";
        public static readonly string RoseGold = "#B76E79";
        public static readonly string Terracotta = "#E2725B";
        public static readonly string WarmSand = "#C2B280";
        public static readonly string EspressoBrown = "#3B2F2F";
        public static readonly string Obsidian = "#121212";

        public static string HexToRgba(string hex, double? overrideAlpha = null)
        {
            if (string.IsNullOrWhiteSpace(hex))
                throw new ArgumentException("Hex color cannot be null or empty.", nameof(hex));

            ReadOnlySpan<char> span = hex.AsSpan().Trim();
            if (span.StartsWith("#"))
                span = span[1..];

            byte r, g, b, a = 255;

            switch (span.Length)
            {
                case 3: // #RGB
                case 4: // #RGBA
                    r = ParseHexNibble(span[0]);
                    g = ParseHexNibble(span[1]);
                    b = ParseHexNibble(span[2]);
                    if (span.Length == 4)
                        a = ParseHexNibble(span[3]);
                    break;

                case 6: // #RRGGBB
                case 8: // #RRGGBBAA
                    r = byte.Parse(span[0..2], NumberStyles.HexNumber);
                    g = byte.Parse(span[2..4], NumberStyles.HexNumber);
                    b = byte.Parse(span[4..6], NumberStyles.HexNumber);
                    if (span.Length == 8)
                        a = byte.Parse(span[6..8], NumberStyles.HexNumber);
                    break;

                default:
                    throw new FormatException($"Invalid hex color format: '{hex}'.");
            }

            double alpha = overrideAlpha ?? Math.Round(a / 255.0, 3);
            return string.Create(CultureInfo.InvariantCulture, $"rgba({r}, {g}, {b}, {alpha})");
        }
        private static byte ParseHexNibble(char c)
        {
            byte val = byte.Parse(new ReadOnlySpan<char>(ref c), NumberStyles.HexNumber);
            return (byte)((val << 4) | val); // Expands 'F' (0x0F) to 'FF' (0xFF)
        }
    }
}
