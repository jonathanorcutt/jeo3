using JEO3.Core;
using PanoramicData.ECharts;

namespace JEO3.Charts.Monitoring
{
    public class ChartOptionsLibrary
    {
        #region Properties
        private const string MarklineLabelSqlServerCritical = "SQL Server Critical";
        private const int MarklineValueSqlServerCritical = 300000;
        private static readonly StringOrFunction XAxisTimeFormatter = new JavascriptFunction(@"
            function (value) {
                return new Date(value).toLocaleTimeString('en-US', {
                    hour: '2-digit',
                    minute: '2-digit',
                    second: '2-digit',
                    hour12: true
                });
            }
        ");
        #endregion

        #region WaitRateChart (Priority #1 Top Telemetry Graph)
        public static ChartOptions BuildWaitRateChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                //AnimationDurationUpdate = new NumberOrFunction(500),
                // Toolbox = new Toolbox() { Right = new NumberOrString(30), Orient = Orient.Vertical, Show = true, Top = new NumberOrString(0), Height = new NumberOrString("100%"), Width = new NumberOrString(30) },
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    AxisPointer = new AxisPointer { Type = AxisPointerType.Cross },
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    BorderWidth = 1,
                    TextStyle = new TextStyle
                    {
                        Color = new Color("#ffffff"),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.AxisFontSize
                    }
                },
                Grid = new Grid
                {
                    Left = "0%",
                    Right = 50,
                    Top = 25, //"8%",
                    Bottom = 50,
                    ContainLabel = false,
                },
                Legend = new Legend
                {
                    Data = new List<string> { "I/O Load", "Memory (MB)", "CPU %", "Wait (ms/sec)", "Deadlocks" },
                    Orient = Orient.Horizontal,
                    Top = new NumberOrString("0%"),
                    ItemGap = 15,
                    TextStyle = new TextStyle
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.LegendFontSize,
                        FontWeight = FontWeight.Bold
                    }
                },

                XAxis = new XAxis
                {
                    Type = AxisType.Time,
                    Interval = 5,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.AxisFontSize,
                        HideOverlap = true,
                        Formatter = XAxisTimeFormatter
                    },
                    SplitLine = new SplitLine { Show = false },
                },

                YAxisList = new List<YAxis>
                    {
                        new YAxis { Type = AxisType.Value, Min = 0, Max = 35000, Show = false},     // I/O Load
                        new YAxis { Type = AxisType.Value, Min = 0, Max = 64000, Show = false },    // Memory (MB)
                        new YAxis { Type = AxisType.Value, Min = 0, Max = 50, Show = false },       // CPU %
                        new YAxis
                        {
                            Type = AxisType.Value,
                            Scale = true,
                            Min = 0,
                            Max = 310000,

                            AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) }  },
                            AxisLabel = new AxisLabel
                            {
                                Color = new Color(theme.TextColor),
                                FontFamily = theme.FontFamily,
                                FontSize = theme.AxisFontSize,
                                Show = true,
                                Margin = 4
                            },
                            SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                        },
                        new YAxis
                        {
                            Type = AxisType.Value,
                            Min = 0,
                            Max = 50,
                            Show = false
                        }
                    },

                DataZoom = new List<IDataZoom>
                        {
                            new InsideDataZoom(),
                            new SliderDataZoom
                            {
                                Height = 16,
                                Bottom = 10,
                                TextStyle = new TextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = 10 }
                            }
                        },

                Series = new List<ISeries>
                    {
                        new LineSeries
                        {
                            Name = "I/O Load", YAxisIndex = 0, ShowSymbol = false, Smooth = true,
                            AreaStyle = new AreaStyle { Opacity = 0.15 },
                            ItemStyle = new ItemStyle { Color = new Color(theme.SeriesTertiary) },
                        },
                        new LineSeries
                        {
                            Name = "Memory (MB)", YAxisIndex = 1, ShowSymbol = false, Smooth = true,
                            AreaStyle = new AreaStyle { Opacity = 0.15 },
                            ItemStyle = new ItemStyle { Color = new Color(theme.SeriesSecondary) },
                        },
                        new LineSeries
                        {
                            Name = "CPU %", YAxisIndex = 2, ShowSymbol = false, Smooth = true,
                            AreaStyle = new AreaStyle { Opacity = 0.15 },
                            ItemStyle = new ItemStyle { Color = new Color(theme.SeriesQuaternary) },
                        },
                        new LineSeries
                        {
                            Name = "Wait (ms/sec)", YAxisIndex = 3, ShowSymbol = true, Smooth = true,
                            AreaStyle = new AreaStyle { Opacity = 0.15 },
                            ItemStyle = new ItemStyle { Color = new Color(theme.SeriesPrimary) },
                            LineStyle = new LineStyle(){ Width = 1.65 },
                            SymbolSize = new NumberArrayOrFunction(1.85),
                            MarkLine = new MarkLine
                            {
                                Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                                LineStyle = new LineStyle { Color = new Color(ColorHex.CherryRed), Width = 2, Type = new LineType(LineTypeStyle.Dashed) },
                                Label = new Label { Show = true, Color = ColorHex.PureWhite, Offset = [-15, 15], FontFamily = theme.FontFamily, FontSize = 10, Formatter = "{b}", Align = HorizontalAlign.Right }
                            }
                        },
                    new ScatterSeries
                    {
                        Name = "Deadlocks",
                        YAxisIndex = 4,
                        Z = 10,
                        SymbolSize = new NumberArrayOrFunction(
                            new JavascriptFunction(@"function (value, params) {
                                var v = Array.isArray(value) ? value : (params && Array.isArray(params.value) ? params.value : []);
                                var count = v.length > 2 ? v[2] : (v.length > 1 ? v[1] : 0);
                                if (!count || count <= 0) return 0;
                                return Math.max(18, Math.min(90, 20 + Math.sqrt(count) * 8));
                            }")
                        ),                        
                        Label = new Label
                        {
                            Show = true,
                            Color = ColorHex.PureWhite,
                            FontSize = 12,
                            FontWeight = FontWeight.Bold,
                            Formatter = new JavascriptFunction("function (params) { return params.value[2]; }")
                        },
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(ColorHex.BurntOrange),
                            Opacity = 0.7,
                            BorderColor0 = new Color(ColorHex.NeonOrange),
                        }
                    }
                }
            };
        }
        #endregion

        #region WaitCandleChart - Candle
        public static ChartOptions BuildWaitCandleChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    AxisPointer = new AxisPointer { Type = AxisPointerType.Cross },
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid
                {
                    Left = "0%",
                    Right = 50,
                    Top = 25, //"8%",
                    Bottom = 50,
                    ContainLabel = false,
                },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    //BoundaryGap = true,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { HideOverlap = true, Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { Show = false },
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    Position = LeftOrRight.Right,
                    Min = 0,
                    Max = 350000,
                    Scale = true,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Legend = new Legend
                {
                    Data = new List<string> { "WAIT (ms)", "Avg L5", "Avg L10", "Avg L20", "Avg L30" },
                    Orient = Orient.Horizontal,
                    Top = new NumberOrString("0%"),
                    ItemGap = 15,
                    TextStyle = new TextStyle
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.LegendFontSize,
                        FontWeight = FontWeight.Bold
                    }
                },

                DataZoom = new List<IDataZoom>
                        {
                            new InsideDataZoom(),
                            new SliderDataZoom
                            {
                                Height = 16,
                                Bottom = 10,
                                TextStyle = new TextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = 10 }
                            }
                        },

                Series = new List<ISeries>
                {
                    new CandlestickSeries
                    {
                        Name = "WAIT (ms)",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = theme.SeriesPrimary,
                            Color0 = theme.CriticalRed,
                            BorderColor = theme.SeriesSecondary,
                            BorderColor0 = theme.SeriesTertiary
                        },
                        MarkPoint = new MarkPoint
                        {
                            ItemStyle = new ItemStyle
                            {
                                Color = ColorHex.DarkRed,
                                Color0 = theme.CriticalRed,
                                BorderColor = ColorHex.CrimsonRed, //theme.SeriesSecondary,
                                BorderColor0 = ColorHex.CrimsonRed,
                                TextStyle = new TextStyle(){ Color = ColorHex.White }
                            },
                            Data = new List<MarkPointData>()
                            {
                                new MarkPointData()
                                {
                                    Name = "Highest", Type = MarkPointType.Max, ValueDim = "highest",

                                    ItemStyle = new ItemStyle
                                    {
                                        Color = ColorHex.DarkRed,
                                        Color0 = theme.CriticalRed,
                                        BorderColor = ColorHex.CrimsonRed, //theme.SeriesSecondary,
                                        BorderColor0 = ColorHex.CrimsonRed,
                                        TextStyle = new TextStyle(){ Color = ColorHex.White }
                                    },
                                },
                                new MarkPointData()
                                {
                                    Name = "Lowest", Type = MarkPointType.Min, ValueDim = "lowest",
                                    ItemStyle = new ItemStyle
                                    {
                                        Color = ColorHex.DarkRed,
                                        Color0 = theme.CriticalRed,
                                        BorderColor = ColorHex.CrimsonRed, //theme.SeriesSecondary,
                                        BorderColor0 = ColorHex.CrimsonRed,
                                        TextStyle = new TextStyle(){ Color = ColorHex.White }
                                    },
                                }
                            }
                        }
                        //MarkLine = new MarkLine()
                        //{
                        //     Symbol = new Icon(IconType.None),
                        //     Data = new List<object>() 
                        //     {
                        //         new object[]
                        //         {
                        //             new
                        //             {
                        //                 name = "Lowest To Highest",
                        //                 type = "min",
                        //                 valueDim = "lowest",
                        //                 symbol = "circle",
                        //                 symbolSize = 10,
                        //                 label = new { show = false },
                        //                 emphasis = new { label = new { show = false } }
                        //             },
                        //             new
                        //             {
                        //                 type = "max",
                        //                 valueDim = "highest",
                        //                 symbol = "circle",
                        //                 symbolSize = 10,
                        //                 label = new { show = false },
                        //                 emphasis = new { label = new { show = false } }
                        //             }
                        //         },
                        //         new
                        //         {
                        //             name = "min line on close",
                        //             type = "min",
                        //             valueDim = "close"
                        //         },
                        //         new
                        //         {
                        //             name = "max line on close",
                        //             type = "max",
                        //             valueDim = "close"
                        //         }
                        //     }
                        //}
                    },
                    new LineSeries()
                    {
                        Name = "Avg L5",
                        Smooth = true,
                        LineStyle = new LineStyle(){ Opacity = 0.5 }
                    },
                    new LineSeries()
                    {
                        Name = "Avg L10",
                        Smooth = true,
                        LineStyle = new LineStyle(){ Opacity = 0.5 }
                    },
                    new LineSeries()
                    {
                        Name = "Avg L20",
                        Smooth = true,
                        LineStyle = new LineStyle(){ Opacity = 0.5 }
                    },
                    new LineSeries()
                    {
                        Name = "Avg L30",
                        Smooth = true,
                        LineStyle = new LineStyle(){ Opacity = 0.5 }
                    }
                }
            };
        }
        #endregion

        #region TopExpensiveQueriesChart - Bar
        public static ChartOptions BuildTopExpensiveQueriesChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    BorderWidth = 1,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    Data = new List<object>(),
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "elapsed (s)",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(theme.SeriesPrimary),
                            BorderColor = new Color(theme.SeriesSecondary),
                            BorderWidth = 2
                        },
                        MarkLine = new MarkLine
                        {
                            Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                            LineStyle = new LineStyle { Color = new Color(theme.CriticalRed), Width = 2, Type = new LineType(LineTypeStyle.Dashed) },
                            Label = new Label { Show = true, Color = new Color(theme.CriticalRed), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize, Position = LabelPosition.Outside }
                        }
                    }
                }
            };
        }
        #endregion

        #region ActiveRequestsChart - Bar
        public static ChartOptions BuildActiveRequestsChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    BorderWidth = 1,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    Data = new List<object>(),
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "wait (s)",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(theme.SeriesPrimary),
                            BorderColor = new Color(theme.SeriesSecondary),
                            BorderWidth = 2
                        },
                        MarkLine = new MarkLine
                        {
                            Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                            LineStyle = new LineStyle { Color = new Color(theme.CriticalRed), Width = 2, Type = new LineType(LineTypeStyle.Dashed) },
                            Label = new Label { Show = true, Color = new Color(theme.CriticalRed), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize, Position = LabelPosition.Outside }
                        }
                    }
                }
            };
        }
        #endregion

        #region EGauge
        public static ChartOptions BuildEGaugeOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = new Color(ColorHex.Transparent),
                Series = new List<ISeries>
                {
                    new GaugeSeries
                    {
                        Name = "Total Wait Pressure",
                        Pointer = new Pointer
                        {
                            Length = "100%",
                            ShowAbove = true,
                            OffsetCenter = new double[]{ 0, 10 },
                            Width = 6,
                            Show = true,
                            ItemStyle = new ItemStyle
                            {
                                Color = new Color(new LinearGradient(0, 0, 1, 0)
                                {
                                    Global = false,
                                    ColorStops = new[]
                                    {
                                        new GradientColorStop(0, theme.SeriesPrimary), // top/left edge
                                        new GradientColorStop(0.5, "#C0C0C0"),         // center ridge
                                        new GradientColorStop(1, "#2B2B2B")            // bottom/right shadow edge
                                    }
                                }),
                                BorderColor = new Color("#000000"), //"#003300", 
                                BorderWidth = 1.8,
                                BorderJoin = LineJoin.Round,
                                BorderRadius = 15,
                                BorderCap = LineCap.Round
                            }
                        },
                        Min = 0,
                        Max = MarklineValueSqlServerCritical,
                        ColorBy = ColorBy.Series,
                        AnimationEasing = AnimationEasing.Linear,
                        Animation = true,
                        Tooltip = new Tooltip
                        {
                            ValueFormatter = new StringOrFunction("function (value) { return (value / 1000) + 'sec/sec'; } "),
                            Trigger = TooltipTrigger.Axis
                        },
                        StartAngle = 225,
                        EndAngle = -45,
                        AxisLabel = new()
                        {
                            Color = new Color(ColorHex.White),
                            FontFamily = "Consolas", //NaziTypewriterRegular
                            FontSize = 11.5,
                            FontWeight = FontWeight.Normal,
                            TextBorderColor = new Color(ColorHex.MatrixGlow),
                            TextBorderWidth = .3,
                            TextBorderType = new LineType(LineTypeStyle.Solid),
                            ShadowColor = new Color(ColorHex.MatrixGlow),
                            ShadowBlur = 1,
                            ShadowOffsetX = 1,
                            ShadowOffsetY = 1,
                            TextShadowColor = new Color(ColorHex.MatrixGlow),
                            TextShadowOffsetX = 1,
                            TextShadowOffsetY = 1,
                            Distance = -0.8,
                            Formatter = new StringOrFunction(new JavascriptFunction(@"function (value) { return (value / 1000) + ''; } ")),
                        },
                        SplitLine = new SplitLine
                        {
                            Interval = new NumberOrFunction(50000),
                            Length = 15,
                            LineStyle = new LineStyle { Type = new LineType(LineTypeStyle.Dashed), Color = new Color("#FFFFFF") }
                        },
                        Title = new Title
                        {
                            Text = "{value}",
                            Color = new Color(theme.SeriesPrimary),
                            FontFamily = theme.FontFamily,
                            FontSize = theme.LegendFontSize + 1,
                            FontWeight = FontWeight.Bold,
                            OffsetCenter = new double[] { 0, 20 },
                            BackgroundColor = new Color(ColorHex.Transparent),
                            BorderColor = new Color(ColorHex.Transparent),
                            ShadowColor = new Color(theme.SeriesPrimary),
                            ValueAnimation = true,
                            ShadowBlur = 12,
                        },
                        AxisTick = new AxisTick
                        {
                            Show = true,
                            Inside = false,
                            LineStyle = new LineStyle { Color = new Color(theme.SeriesPrimary), Width = 2 },
                            Interval = new NumberOrFunction(50000)
                        },
                        AxisLine = new AxisLine
                        {
                            LineStyle = new LineStyle { Width = 2, Color = new Color(theme.SeriesPrimary) }
                        },
                        Detail = new Detail
                        {
                            ValueAnimation = true,
                            FontFamily = theme.FontFamily,
                            FontSize = 20,
                            FontStyle = FontStyle.Normal,
                            FontWeight = FontWeight.Bold,
                            Formatter = new StringOrFunction(new JavascriptFunction(@"function (value) { return (value / 1000).toFixed(2) + 's/s'; } ")),
                            Color = new Color(theme.SeriesPrimary),
                            TextBorderColor = new Color(ColorHex.Black),
                            TextBorderWidth = 1,
                            TextShadowColor = new Color(theme.SeriesPrimary),
                            TextShadowBlur = 12,
                            ShadowColor = theme.SeriesPrimary,
                            ShadowBlur = 12,
                            BorderRadius = 0
                        },
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(theme.SeriesPrimary),
                            AreaColor = new Color(theme.SeriesPrimary),
                            BorderColor = new Color(ColorHex.Black),
                            BorderWidth = 1.75,
                            Opacity = 1,
                            ShadowColor = new Color(theme.SeriesPrimary),
                            ShadowBlur = 10
                        },
                        Progress = new Progress
                        {
                            Show = true,
                            Width = 10,
                            ItemStyle = new ItemStyle
                            {
                                Color = new Color(theme.SeriesPrimary),
                                Color0 = new Color(theme.SeriesPrimary),
                                AreaColor = new Color(theme.SeriesPrimary),
                                Opacity = 1,
                                BorderColor = new Color(theme.SeriesPrimary),
                                BorderColor0 = new Color(theme.SeriesPrimary),
                                BorderWidth = 1.75,
                                ShadowColor = new Color(theme.SeriesPrimary),
                                ShadowBlur = 12,
                                BorderCap = LineCap.Round,
                                BorderRadius = new BorderRadius(2)
                            }
                        },
                        AnimationDuration = new NumberOrFunction(1000)
                    }
                }
            };
        }
        #endregion

        #region TaskRateChart - Line
        public static ChartOptions BuildTaskRateChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Time,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { HideOverlap = true, Formatter = XAxisTimeFormatter, Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new LineSeries
                    {
                        Name = "tasks/sec",
                        ShowSymbol = false,
                        Data = new List<object>(),
                        AreaStyle = new AreaStyle { Opacity = 0.35 },
                        ItemStyle = new ItemStyle
                        {
                            Color = theme.SeriesPrimary,
                            BorderColor = theme.SeriesSecondary
                        },
                        Animation = true
                    }
                }
            };
        }
        #endregion

        #region TopWaitsChart - Bar
        public static ChartOptions BuildTopWaitsChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    Data = new List<object>(),
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "ms/sec",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = theme.SeriesPrimary,
                            BorderColor = theme.SeriesSecondary
                        },
                        MarkLine = new MarkLine
                        {
                            Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                            LineStyle = new LineStyle { Color = theme.SeriesQuaternary, Type = new LineType(LineTypeStyle.Dashed) },
                            Label = new Label { Show = true, Color = new Color(theme.SeriesQuaternary), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                        }
                    }
                }
            };
        }
        #endregion

        #region WaitDistributionChart - Pie
        public static ChartOptions BuildWaitDistributionChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Item,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Legend = new Legend
                {
                    Orient = Orient.Vertical,
                    Top = "5%",
                    Left = new NumberOrString("left"),
                    TextStyle = new TextStyle
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.LegendFontSize,
                        Align = HorizontalAlign.Left
                    }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                Series = new List<ISeries>
                {
                    new PieSeries
                    {
                        Name = "Wait Types",
                        Center = new CircleCenter("80%", "50%"),
                        Radius = new CircleRadius(new NumberOrString("40%"), new NumberOrString("70%")),
                        AvoidLabelOverlap = true,
                        ItemStyle = new ItemStyle
                        {
                            BorderRadius = 10,
                            BorderColor = theme.BackgroundColor,
                            BorderWidth = 2
                        },
                        Data = new List<object>()
                    }
                }
            };
        }
        #endregion

        #region CorrelationChart - Scatter
        public static ChartOptions BuildCorrelationChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Item,
                    Formatter = "{c}",
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Top = "10%", Left = "3%", Right = "3%", Bottom = 3, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Value,
                    Name = "Tasks/sec",
                    NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { Show = false }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    Name = "Wait (ms/sec)",
                    NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new ScatterSeries
                    {
                        Name = "Contention Profile",
                        SymbolSize = 8,
                        ItemStyle = new ItemStyle { Color = theme.SeriesPrimary },
                        Data = new List<object>()
                    }
                }
            };
        }
        #endregion

        #region BlockingChart - Bar
        public static ChartOptions BuildBlockingChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    Data = new List<object>(),
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "wait (s)",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(theme.SeriesPrimary),
                            BorderColor = new Color(theme.SeriesSecondary),
                            BorderWidth = 2
                        },
                        MarkLine = new MarkLine
                        {
                            Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                            LineStyle = new LineStyle { Color = theme.SeriesQuaternary, Type = new LineType(LineTypeStyle.Dashed) },
                            Label = new Label { Show = true, Color = new Color(theme.SeriesQuaternary), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                        }
                    }
                }
            };
        }
        #endregion

        #region DeadlockChart - Bar
        public static ChartOptions BuildDeadlockChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Axis,
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.TooltipBorder,
                    BorderWidth = 1,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Grid = new Grid { Left = "1%", Right = "1%", Bottom = 3, Top = 7, ContainLabel = true },
                XAxis = new XAxis
                {
                    Type = AxisType.Category,
                    Data = new List<object>(),
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                YAxis = new YAxis
                {
                    Type = AxisType.Value,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize },
                    SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "deadlocks",
                        Data = new List<object>(),
                        ItemStyle = new ItemStyle
                        {
                            Color = new Color(theme.SeriesPrimary),
                            BorderColor = new Color(theme.SeriesSecondary),
                            BorderWidth = 2
                        },
                    }
                }
            };
        }
        #endregion

        #region DeadlockGraphChart - Detail
        public static ChartOptions BuildDeadlockDetailChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Tooltip = new Tooltip
                {
                    Trigger = TooltipTrigger.Item,
                    Formatter = new StringOrFunction(new JavascriptFunction(@"function (p) { return p.data.tip || ''; }")),
                    BackgroundColor = theme.TooltipBg,
                    BorderColor = theme.CriticalRed,
                    TextStyle = new TextStyle { Color = new Color("#ffffff"), FontFamily = theme.FontFamily, FontSize = theme.AxisFontSize }
                },
                Legend = new Legend
                {
                    Orient = Orient.Horizontal,
                    Bottom = "0%",
                    TextStyle = new TextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = theme.LegendFontSize, FontWeight = FontWeight.Bold }
                },
                Series = new List<ISeries>
                {
                    new GraphSeries
                    {
                        Layout = GraphLayout.None,
                        Roam = Roam.True,
                        Draggable = true,
                        Categories = new List<object>
                        {
                            new { name = "Process", itemStyle = new { color = DeadlockGraphBuilder.Hex(ColorHex.Blue) } },
                            new { name = "Victim", itemStyle = new { color = DeadlockGraphBuilder.Hex(ColorHex.CrimsonRed) } },
                            new { name = "Resource", itemStyle = new { color =  DeadlockGraphBuilder.Hex(ColorHex.ForestGreen),  borderColor =DeadlockGraphBuilder.Hex(theme.SeriesQuaternary), borderWidth = 1.5 } }
                        },
                        Data = new List<object>(),
                        Links = new List<object>(),
                        EdgeSymbol = new Icon[] { new Icon(IconType.None), new Icon(IconType.Arrow) },
                        EdgeSymbolSize = new NumberArray(new double[] { 0, 16 }),
                        LineStyle = new LineStyle { Width = 3, Curveness = 0.2 },
                        Label = new Label { Show = true, Position = LabelPosition.Inside, Color = ColorHex.PureWhite, FontFamily = theme.FontFamily, FontSize = 11, FontWeight = FontWeight.Bold },
                        EdgeLabel = new EdgeLabel { Show = true, Color = ColorHex.PureWhite, FontFamily = theme.FontFamily, FontSize = 12, Formatter = new StringOrFunction(new JavascriptFunction(@"function (p) { return p.data.label || ''; }")) }
                    }
                }
            };
        }
        #endregion

        #region Parallel
        public static ChartOptions BuildWaitRateParallelChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                ParallelAxis = new List<ParallelAxis>
        {
            new ParallelAxis
            {
                Dim = 0,
                Name = "I/O Load",
                Min = 0,
                Max = 25000,
                NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily }
            },
            new ParallelAxis
            {
                Dim = 1,
                Name = "Memory (MB)",
                Min = 0,
                Max = 4000,
                NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily }
            },
            new ParallelAxis
            {
                Dim = 2,
                Name = "CPU %",
                Min = 0,
                Max = 100,
                NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily }
            },
            new ParallelAxis
            {
                Dim = 3,
                Name = "Wait (ms/sec)",
                Min = 0,
                Max = 350000,
                NameTextStyle = new NameTextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily }
            }
        },

                Parallel = new PanoramicData.ECharts.Parallel
                {
                    Left = "5%",
                    Right = "15%",
                    Top = "15%",
                    Bottom = "10%",
                    // Dark/light theme parameters
                    ParallelAxisDefault = new ParallelAxisDefault
                    {
                        Type = "value",
                        AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                        AxisLabel = new AxisLabel { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily }
                    }
                },
                Series = new List<ISeries>
        {
            new ParallelSeries
            {
                LineStyle = new LineStyle
                {
                    Width = 2,
                    Opacity = 0.4,
                    Color = new Color(theme.SeriesPrimary)
                },
                Smooth = true,
                
                // [ [IO_1, Mem_1, CPU_1, Wait_1], [IO_2, Mem_2, CPU_2, Wait_2] ]
                Data = new List<object>
                {
                    new List<double> { 12000, 2100, 45, 120000 },
                    new List<double> { 22000, 3800, 95, 310000 }, // High outlier path
                    new List<double> { 5000, 1800, 20, 15000 }
                }
            }
        }
            };
        }
        #endregion

        #region StackedArea
        public static ChartOptions BuildWaitRateStackedAreaChartOptions(ChartTheme theme)
        {
            return new ChartOptions
            {
                BackgroundColor = theme.BackgroundColor,
                Grid = new Grid
                {
                    Left = "0%",
                    Right = 50,
                    Top = 20,
                    Bottom = 50,
                    ContainLabel = false,
                },
                Legend = new Legend
                {
                    Data = new List<string> { "I/O Load", "Memory (MB)", "CPU %", "Wait (ms/sec)" },
                    Orient = Orient.Horizontal,
                    Top = new NumberOrString("0%"),
                    ItemGap = 15,
                    TextStyle = new TextStyle
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.LegendFontSize,
                        FontWeight = FontWeight.Bold
                    }
                },

                XAxis = new XAxis
                {
                    Type = AxisType.Time,
                    Interval = 5,
                    AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) } },
                    AxisLabel = new AxisLabel
                    {
                        Color = new Color(theme.TextColor),
                        FontFamily = theme.FontFamily,
                        FontSize = theme.AxisFontSize,
                        HideOverlap = true,
                        Formatter = XAxisTimeFormatter
                    },
                    SplitLine = new SplitLine { Show = false },
                },
                YAxisList = new List<YAxis>
                {
                    new YAxis { Type = AxisType.Value, Min = 0, Max = 25000, Show = false},     // I/O Load
                    new YAxis { Type = AxisType.Value, Min = 0, Max = 4000, Show = false },     // Memory (MB)
                    new YAxis { Type = AxisType.Value, Min = 0, Max = 100, Show = false },      // CPU %
                    new YAxis
                    {
                        Type = AxisType.Value,
                        Scale = true,
                        Min = 0,
                        Max = 350000,
                        AxisLine = new AxisLine { LineStyle = new LineStyle { Color = new Color(theme.AxisLineColor) }  },
                        AxisLabel = new AxisLabel
                        {
                            Color = new Color(theme.TextColor),
                            FontFamily = theme.FontFamily,
                            FontSize = theme.AxisFontSize,
                            Show = true
                        },
                        SplitLine = new SplitLine { LineStyle = new LineStyle { Color = new Color(theme.GridLineColor) } }
                    }
                },
                DataZoom = new List<IDataZoom>
                {
                    new InsideDataZoom(),
                    new SliderDataZoom
                    {
                        Height = 16,
                        Bottom = 10,
                        TextStyle = new TextStyle { Color = new Color(theme.TextColor), FontFamily = theme.FontFamily, FontSize = 10 }
                    }
                },
                Series = new List<ISeries>
                {
                    new BarSeries
                    {
                        Name = "I/O Load", YAxisIndex = 0,
                        ItemStyle = new ItemStyle { Color = new Color(theme.SeriesTertiary) }
                    },
                    new BarSeries
                    {
                        Name = "Memory (MB)", YAxisIndex = 1,
                        ItemStyle = new ItemStyle { Color = new Color(theme.SeriesSecondary) }
                    },
                    new BarSeries
                    {
                        Name = "CPU %", YAxisIndex = 2,
                        ItemStyle = new ItemStyle { Color = new Color(theme.SeriesQuaternary) }
                    },
                    new LineSeries
                    {
                        Name = "Wait (ms/sec)", YAxisIndex = 3, ShowSymbol = true, Smooth = true,
                        AreaStyle = new AreaStyle { Opacity = 0.3 },
                        ItemStyle = new ItemStyle { Color = new Color(theme.SeriesPrimary) },
                        SymbolSize = new NumberArrayOrFunction(2.7),
                        MarkLine = new MarkLine
                        {
                            Data = new List<object> { new { yAxis = MarklineValueSqlServerCritical, name = MarklineLabelSqlServerCritical } },
                            LineStyle = new LineStyle { Color = new Color(ColorHex.CherryRed), Width = 2, Type = new LineType(LineTypeStyle.Dashed) },
                            Label = new Label { Show = true, Color = ColorHex.PureWhite, Offset = [0, 10], FontFamily = theme.FontFamily, FontSize = 10, Formatter = "{b}", Align = HorizontalAlign.Right }
                        }
                    }
                }
            };
        }
        #endregion

        #region WaitRateChartSparkline
        public static ChartOptions BuildWaitRateSparklineChartOptions(ChartTheme theme)
        {
            return new ChartOptions()
            {
                XAxis = new() { Show = false },
                YAxis = new() { Show = false },
                Grid = new()
                {
                    Left = "0",
                    Right = "0",
                    Top = "0",
                    Bottom = "0"
                },
                Series = new()
                {
                    new LineSeries()
                    {
                        Data = new List<object> { 10, 15, 8, 22, 18, 25 },
                        Symbol = "none",
                        Smooth = true,
                        LineStyle = new()
                        {
                            Width = 2,
                            Color = "#007acc"
                        }
                    }
                }
            };
        }
        #endregion




        #region Backward Compatibility Static Instances
        public static ChartOptions WaitRateChart_Options => BuildWaitRateChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions ActiveRequestsChart_Options => BuildActiveRequestsChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions BlockingChart_Options => BuildBlockingChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions CorrelationChart_Options => BuildCorrelationChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions DeadlockChart_Options => BuildDeadlockChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions DeadlockDetailChart_Options => BuildDeadlockDetailChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions EGauge_Options => BuildEGaugeOptions(ChartThemePresets.Green);
        public static ChartOptions TaskRateChart_Options => BuildTaskRateChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions TopExpensiveQueriesChart_Options => BuildTopExpensiveQueriesChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions TopWaitsChart_Options => BuildTopWaitsChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions WaitCandleChart_Options => BuildWaitCandleChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions WaitDistributionChart_Options => BuildWaitDistributionChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions WaitRateChartSparkline_Options => BuildWaitRateSparklineChartOptions(ChartThemePresets.HighContrastDark);
        public static ChartOptions WaitRateChartStackedAreaChart_Options => BuildWaitRateStackedAreaChartOptions(ChartThemePresets.HighContrastDark);
        #endregion
    }
}