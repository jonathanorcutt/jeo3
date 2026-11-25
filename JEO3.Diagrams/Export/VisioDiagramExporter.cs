using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using Blazor.Diagrams;
using Blazor.Diagrams.Core.Models;

namespace JEO3.Diagrams.Export
{
    public static class VisioDiagramExporter
    {
        private const string ResourceName = "JEO3.Diagrams.Export.JEO3VisioTemplate.vsdx";
        private const double PixelsPerInch = 96.0;
        private const double SpreadFactor = 2.0;
        private const double LineHeightInches = 0.18;

        private const string VisioNs = "http://microsoft.com";
        private const string RelationshipNs = "http://openxmlformats.org";
        private static readonly XNamespace V = VisioNs;
        private static readonly XNamespace R = RelationshipNs;

        public static byte[] Export(BlazorDiagram diagram)
        {
            ArgumentNullException.ThrowIfNull(diagram);

            var assembly = typeof(VisioDiagramExporter).Assembly;
            using var resource = assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"Embedded Visio template '{ResourceName}' was not found.");

            using var output = new MemoryStream();

            using (var template = new ZipArchive(resource, ZipArchiveMode.Read, leaveOpen: true))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                CopyTemplate(template, archive, diagram);
            }

            return output.ToArray();
        }

        private static void CopyTemplate(ZipArchive template, ZipArchive output, BlazorDiagram diagram)
        {
            foreach (var entry in template.Entries)
            {
                if (entry.FullName.Equals("visio/pages/page1.xml", StringComparison.OrdinalIgnoreCase))
                {
                    WritePage(output, diagram);
                    continue;
                }

                if (entry.FullName.Equals("visio/pages/pages.xml", StringComparison.OrdinalIgnoreCase))
                {
                    WritePages(output, diagram);
                    continue;
                }

                // Copy [Content_Types].xml and all other template parts untouched
                CopyEntry(entry, output);
            }
        }

        private static void CopyEntry(ZipArchiveEntry source, ZipArchive destination)
        {
            var target = destination.CreateEntry(source.FullName, CompressionLevel.Optimal);
            using var sourceStream = source.Open();
            using var targetStream = target.Open();
            sourceStream.CopyTo(targetStream);
        }

        private static void WritePage(ZipArchive archive, BlazorDiagram diagram)
        {
            var entry = archive.CreateEntry("visio/pages/page1.xml", CompressionLevel.Optimal);
            using var stream = entry.Open();
            var document = CreatePageDocument(diagram);
            document.Save(stream);
        }

        private static void WritePages(ZipArchive archive, BlazorDiagram diagram)
        {
            var entry = archive.CreateEntry("visio/pages/pages.xml", CompressionLevel.Optimal);
            using var stream = entry.Open();

            var bounds = CalculateBounds(diagram);
            var width = Math.Max((bounds.Width * SpreadFactor) / PixelsPerInch + 4, 11.0);
            var height = Math.Max((bounds.Height * SpreadFactor) / PixelsPerInch + 4, 8.5);

            var pages = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement(V + "Pages",
                    new XAttribute(XNamespace.Xml + "space", "preserve"),
                    new XAttribute(XNamespace.Xmlns + "r", RelationshipNs),
                    new XElement(V + "Page",
                        new XAttribute("ID", "0"),
                        new XAttribute("NameU", "Page-1"),
                        new XAttribute("Name", "Page-1"),
                        new XAttribute("ViewScale", "1"),
                        new XAttribute("ViewCenterX", FormatDouble(width / 2)),
                        new XAttribute("ViewCenterY", FormatDouble(height / 2)),
                        new XElement(V + "PageSheet",
                            new XAttribute("LineStyle", "0"),
                            new XAttribute("FillStyle", "0"),
                            new XAttribute("TextStyle", "0"),
                            Cell("PageWidth", FormatDouble(width)),
                            Cell("PageHeight", FormatDouble(height)),
                            Cell("PageScale", "1"),
                            Cell("DrawingScale", "1")
                        ),
                        new XElement(V + "Rel", new XAttribute(R + "id", "rId1"))
                    )
                ));

            pages.Save(stream);
        }

        private static XDocument CreatePageDocument(BlazorDiagram diagram)
        {
            var nodes = diagram.Nodes.OfType<TableNodeModel>().ToList();
            var bounds = CalculateBounds(diagram);

            var shapes = new XElement(V + "Shapes");
            var connects = new XElement(V + "Connects");
            var shapeIds = new Dictionary<NodeModel, int>();
            var nextId = 1;

            // Assign IDs first
            foreach (var node in nodes)
            {
                shapeIds[node] = nextId++;
            }

            // 1. Add Connectors FIRST so they render behind the solid table cards
            foreach (var link in diagram.Links)
            {
                if (link.Source?.Model is not TableNodeModel source) continue;
                if (link.Target?.Model is not TableNodeModel target) continue;
                if (!shapeIds.TryGetValue(source, out var sourceId)) continue;
                if (!shapeIds.TryGetValue(target, out var targetId)) continue;

                var connectorId = nextId++;
                shapes.Add(CreateConnectorShape(connectorId, source, target, bounds));

                connects.Add(new XElement(V + "Connect",
                    new XAttribute("FromSheet", connectorId),
                    new XAttribute("FromCell", "BeginX"),
                    new XAttribute("FromPart", "9"),
                    new XAttribute("ToSheet", sourceId),
                    new XAttribute("ToCell", "PinX"),
                    new XAttribute("ToPart", "3")));

                connects.Add(new XElement(V + "Connect",
                    new XAttribute("FromSheet", connectorId),
                    new XAttribute("FromCell", "EndX"),
                    new XAttribute("FromPart", "12"),
                    new XAttribute("ToSheet", targetId),
                    new XAttribute("ToCell", "PinX"),
                    new XAttribute("ToPart", "3")));
            }

            // 2. Add Table Cards SECOND so their solid #141923 fill sits cleanly on top of connector endpoints
            foreach (var node in nodes)
            {
                shapes.Add(CreateTableShape(node, shapeIds[node], bounds));
            }

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement(V + "PageContents",
                    new XAttribute(XNamespace.Xml + "space", "preserve"),
                    shapes,
                    connects));
        }

        private static XElement CreateTableShape(TableNodeModel node, int id, DiagramBounds bounds)
        {
            var title = string.IsNullOrWhiteSpace(node.Title) ? $"Table_{id}" : node.Title;
            var columns = node.OrderedColumns ?? [];

            var lines = new List<string>();
            int maxLineChars = title.Length + 4;

            foreach (var col in columns)
            {
                var prefix = col.IsPrimaryKey ? "PK " : col.IsForeignKey ? "FK " : "   ";
                var line = $"{prefix}{col.Name} : {col.DataType}";
                lines.Add(line);
                if (line.Length > maxLineChars) maxLineChars = line.Length;
            }

            // Size the card to fit its longest column string and total row count cleanly
            const double lineHeight = 0.21;
            var width = Math.Max(maxLineChars * 0.082 + 0.35, 2.6);
            var height = Math.Max((lines.Count + 1) * lineHeight + 0.30, 0.75);

            var x = ((node.Position.X - bounds.MinX) * SpreadFactor) / PixelsPerInch + 1.5;
            var y = ((bounds.MaxY - node.Position.Y) * SpreadFactor) / PixelsPerInch + 1.5;

            var textElement = new XElement(V + "Text",
                new XElement(V + "cp", new XAttribute("IX", "0")),
                new XText(title + (lines.Count > 0 ? Environment.NewLine : "")),
                new XElement(V + "cp", new XAttribute("IX", "1")),
                new XText(string.Join(Environment.NewLine, lines))
            );

            return new XElement(V + "Shape",
                new XAttribute("ID", id),
                new XAttribute("NameU", $"Shape_{id}"),
                new XAttribute("Name", title),
                new XAttribute("Type", "Shape"),

                Cell("PinX", FormatDouble(x + width / 2)),
                Cell("PinY", FormatDouble(y + height / 2)),
                Cell("Width", FormatDouble(width)),
                Cell("Height", FormatDouble(height)),
                Cell("LocPinX", FormatDouble(width / 2)),
                Cell("LocPinY", FormatDouble(height / 2)),
                Cell("Angle", "0"),

                ColorCell("FillForegnd", "#141923", 20, 25, 35),
                ColorCell("FillBkgnd", "#141923", 20, 25, 35),
                Cell("FillPattern", "1"),
                ColorCell("LineColor", "#4CC9A0", 76, 201, 160),
                Cell("LinePattern", "1"),
                Cell("LineWeight", "0.02"),
                Cell("Rounding", "0.06"),
                Cell("TopMargin", "0.10"),
                Cell("BottomMargin", "0.10"),
                Cell("LeftMargin", "0.12"),
                Cell("RightMargin", "0.12"),
                Cell("VerticalAlign", "0"),

                new XElement(V + "Section",
                    new XAttribute("N", "Character"),
                    // IX=0: Bold Teal Header
                    new XElement(V + "Row",
                        new XAttribute("IX", "0"),
                        Cell("Font", "0"),
                        ColorCell("Color", "#4CC9A0", 76, 201, 160),
                        Cell("Style", "1"), // 1 = Bold
                        Cell("Size", "0.15")),
                    // IX=1: Crisp Light Column Text
                    new XElement(V + "Row",
                        new XAttribute("IX", "1"),
                        Cell("Font", "0"),
                        ColorCell("Color", "#E2E8F0", 226, 232, 240),
                        Cell("Style", "0"),
                        Cell("Size", "0.135"))
                ),

                new XElement(V + "Section",
                    new XAttribute("N", "Paragraph"),
                    new XElement(V + "Row",
                        new XAttribute("IX", "0"),
                        Cell("HorzAlign", "0"))
                ),

                new XElement(V + "Section",
                    new XAttribute("N", "Geometry"),
                    new XAttribute("IX", "0"),
                    Cell("NoFill", "0"),
                    Cell("NoLine", "0"),
                    new XElement(V + "Row", new XAttribute("T", "RelMoveTo"), new XAttribute("IX", "1"), Cell("X", "0"), Cell("Y", "0")),
                    new XElement(V + "Row", new XAttribute("T", "RelLineTo"), new XAttribute("IX", "2"), Cell("X", "1"), Cell("Y", "0")),
                    new XElement(V + "Row", new XAttribute("T", "RelLineTo"), new XAttribute("IX", "3"), Cell("X", "1"), Cell("Y", "1")),
                    new XElement(V + "Row", new XAttribute("T", "RelLineTo"), new XAttribute("IX", "4"), Cell("X", "0"), Cell("Y", "1")),
                    new XElement(V + "Row", new XAttribute("T", "RelLineTo"), new XAttribute("IX", "5"), Cell("X", "0"), Cell("Y", "0"))
                ),
                textElement
            );
        }

        private static XElement CreateConnectorShape(int id, TableNodeModel source, TableNodeModel target, DiagramBounds bounds)
        {
            var srcRect = GetCardRect(source, bounds);
            var tgtRect = GetCardRect(target, bounds);

            // Clip endpoints directly onto the outer edge of each card so arrows never overlap text
            var p1 = GetBorderIntersection(srcRect, tgtRect.Center);
            var p2 = GetBorderIntersection(tgtRect, srcRect.Center);

            var dx = p2.X - p1.X;
            var dy = p2.Y - p1.Y;
            var length = Math.Max(Math.Sqrt(dx * dx + dy * dy), 0.01);
            var angle = Math.Atan2(dy, dx);

            return new XElement(V + "Shape",
                new XAttribute("ID", id),
                new XAttribute("NameU", $"Connector_{id}"),
                new XAttribute("Type", "Shape"),

                Cell("ObjType", "2"),
                Cell("BeginX", FormatDouble(p1.X)),
                Cell("BeginY", FormatDouble(p1.Y)),
                Cell("EndX", FormatDouble(p2.X)),
                Cell("EndY", FormatDouble(p2.Y)),
                Cell("PinX", FormatDouble((p1.X + p2.X) / 2)),
                Cell("PinY", FormatDouble((p1.Y + p2.Y) / 2)),
                Cell("Width", FormatDouble(length)),
                Cell("Height", "0"),
                Cell("LocPinX", FormatDouble(length / 2)),
                Cell("LocPinY", "0"),
                Cell("Angle", FormatDouble(angle)),
                ColorCell("LineColor", "#4CC9A0", 76, 201, 160),
                Cell("LinePattern", "1"),
                Cell("LineWeight", "0.015"),
                Cell("EndArrow", "5"),

                new XElement(V + "Section",
                    new XAttribute("N", "Geometry"),
                    new XAttribute("IX", "0"),
                    Cell("NoFill", "1"),
                    Cell("NoLine", "0"),
                    new XElement(V + "Row", new XAttribute("T", "MoveTo"), new XAttribute("IX", "1"), Cell("X", "0"), Cell("Y", "0")),
                    new XElement(V + "Row", new XAttribute("T", "LineTo"), new XAttribute("IX", "2"), Cell("X", FormatDouble(length)), Cell("Y", "0"))
                )
            );
        }

        private static CardRect GetCardRect(TableNodeModel node, DiagramBounds bounds)
        {
            var title = string.IsNullOrWhiteSpace(node.Title) ? "Table" : node.Title;
            var columns = node.OrderedColumns ?? [];

            int maxLineChars = title.Length + 4;
            foreach (var col in columns)
            {
                var prefix = col.IsPrimaryKey ? "PK " : col.IsForeignKey ? "FK " : "   ";
                var len = prefix.Length + (col.Name?.Length ?? 0) + 3 + (col.DataType?.Length ?? 0);
                if (len > maxLineChars) maxLineChars = len;
            }

            const double lineHeight = 0.21;
            var width = Math.Max(maxLineChars * 0.082 + 0.35, 2.6);
            var height = Math.Max((columns.Count + 1) * lineHeight + 0.30, 0.75);

            var x = ((node.Position.X - bounds.MinX) * SpreadFactor) / PixelsPerInch + 1.5;
            var y = ((bounds.MaxY - node.Position.Y) * SpreadFactor) / PixelsPerInch + 1.5;

            return new CardRect(x + width / 2, y + height / 2, width, height);
        }

        private static DiagramPoint GetBorderIntersection(CardRect box, DiagramPoint toward)
        {
            var dx = toward.X - box.CenterX;
            var dy = toward.Y - box.CenterY;

            if (Math.Abs(dx) < 1e-6 && Math.Abs(dy) < 1e-6)
                return box.Center;

            var halfW = box.Width / 2.0;
            var halfH = box.Height / 2.0;

            var tx = Math.Abs(dx) > 1e-6 ? halfW / Math.Abs(dx) : double.PositiveInfinity;
            var ty = Math.Abs(dy) > 1e-6 ? halfH / Math.Abs(dy) : double.PositiveInfinity;
            var t = Math.Min(tx, ty);

            return new DiagramPoint(box.CenterX + dx * t, box.CenterY + dy * t);
        }

        private readonly record struct CardRect(double CenterX, double CenterY, double Width, double Height)
        {
            public DiagramPoint Center => new(CenterX, CenterY);
        }
        private static DiagramPoint GetCenter(TableNodeModel node, DiagramBounds bounds)
        {
            var columnCount = node.OrderedColumns?.Count ?? 0;
            var width = Math.Max((node.Size?.Width ?? 240) / PixelsPerInch, 2.5);
            var height = Math.Max((node.Size?.Height ?? 0) / PixelsPerInch, Math.Max((columnCount + 1) * LineHeightInches, 0.6));
            var x = ((node.Position.X - bounds.MinX) * SpreadFactor) / PixelsPerInch + 1.5;
            var y = ((bounds.MaxY - node.Position.Y) * SpreadFactor) / PixelsPerInch + 1.5;
            return new DiagramPoint(x + width / 2, y + height / 2);
        }
        private static string BuildTableText(TableNodeModel node)
        {
            var lines = new List<string> { node.Title ?? "Table" };
            if (node.OrderedColumns != null)
            {
                foreach (var column in node.OrderedColumns)
                {
                    var prefix = column.IsPrimaryKey ? "PK " : column.IsForeignKey ? "FK " : "";
                    lines.Add($"    {prefix}{column.Name} : {column.DataType}");
                }
            }
            return string.Join(Environment.NewLine, lines);
        }
        private static DiagramBounds CalculateBounds(BlazorDiagram diagram)
        {
            var nodes = diagram.Nodes.OfType<TableNodeModel>().ToList();
            if (nodes.Count == 0)
                return new DiagramBounds(0, 0, 1, 1);
            var minX = nodes.Min(x => x.Position.X);
            var minY = nodes.Min(x => x.Position.Y);
            var maxX = nodes.Max(x => x.Position.X + (x.Size?.Width ?? 240));
            var maxY = nodes.Max(x => x.Position.Y + (x.Size?.Height ?? 200));
            return new DiagramBounds(minX, minY, maxX, maxY);
        }
        private static XElement Cell(string name, string value) =>
        new XElement(V + "Cell", new XAttribute("N", name), new XAttribute("V", value));
        private static XElement ColorCell(string name, string hex, int r, int g, int b) =>
    new XElement(V + "Cell",
        new XAttribute("N", name),
        new XAttribute("V", hex),
        new XAttribute("F", $"RGB({r},{g},{b})"));
        private static string FormatDouble(double value) =>
        double.IsFinite(value) ? value.ToString("0.####", CultureInfo.InvariantCulture) : "0";
        private readonly record struct DiagramBounds(double MinX, double MinY, double MaxX, double MaxY)
        {
            public double Width => Math.Max(MaxX - MinX, 1);
            public double Height => Math.Max(MaxY - MinY, 1);
        }
        private readonly record struct DiagramPoint(double X, double Y);
    }
}