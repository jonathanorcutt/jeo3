namespace JEO3.Charts
{
    public enum ChartIntervalType
    {
        Raw,
        Minute,
        Minute5,
        Minute10,
        Minute15,
        Minute30
    }

    public enum ChartAggregationType
    {
        Average,
        Median
    }
    public enum ChartThemeType
    {
        Default,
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
    }

    public enum ProgressBarGridValuePosition
    {
        Right,
        Left,
        Below,
        Middle
    }

    public enum DrillDownSearchTarget
    {
        Both,
        ParentOnly,
        ChildOnly
    }
}
