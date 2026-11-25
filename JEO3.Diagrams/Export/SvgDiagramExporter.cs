using System.Globalization;
using System.Security;
using System.Text;
using Blazor.Diagrams;

namespace JEO3.Diagrams.Export
{
    public static class SvgDiagramExporter
    {
        private const double SpreadFactor = 1.6;
        private const double HeaderHeight = 32.0;
        private const double RowHeight = 20.0;
        private const double CardPaddingX = 14.0;
        private const double CardPaddingBottom = 10.0;
        private const double CanvasPadding = 60.0;
        private const string SvgNamespace = "http://www.w3.org" + "/2000/svg";

        public static byte[] Export(BlazorDiagram diagram)
        {
            ArgumentNullException.ThrowIfNull(diagram);

            var nodes = diagram.Nodes.OfType<TableNodeModel>().ToList();
            if (nodes.Count == 0)
            {
                return Encoding.UTF8.GetBytes($"<?xml version=\"1.0\" encoding=\"utf-8\"?><svg xmlns=\"{SvgNamespace}\" width=\"400\" height=\"200\"></svg>");
            }

            var minX = nodes.Min(n => n.Position.X);
            var minY = nodes.Min(n => n.Position.Y);

            var cards = new Dictionary<TableNodeModel, CardRect>();
            foreach (var node in nodes)
            {
                cards[node] = BuildCardRect(node, minX, minY);
            }

            var totalWidth = Math.Ceiling(cards.Values.Max(c => c.Right) + CanvasPadding);
            var totalHeight = Math.Ceiling(cards.Values.Max(c => c.Bottom) + CanvasPadding);

            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine($"<svg xmlns=\"{SvgNamespace}\" width=\"{Fmt(totalWidth)}\" height=\"{Fmt(totalHeight)}\" viewBox=\"0 0 {Fmt(totalWidth)} {Fmt(totalHeight)}\">");
            // Styles & Arrowhead Marker
            sb.AppendLine("  <defs>");
            sb.AppendLine("    <pattern id=\"jeo-grid\" width=\"32\" height=\"32\" patternUnits=\"userSpaceOnUse\">");
            sb.AppendLine("      <path d=\"M 32 0 L 0 0 0 32\" fill=\"none\" stroke=\"#1a2332\" stroke-width=\"1\"/>");
            sb.AppendLine("    </pattern>");
            sb.AppendLine("    <marker id=\"jeo-arrow\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"7\" markerHeight=\"7\" orient=\"auto-start-reverse\">");
            sb.AppendLine("      <path d=\"M 0 1.5 L 10 5 L 0 8.5 z\" fill=\"#4CC9A0\"/>");
            sb.AppendLine("    </marker>");
            sb.AppendLine("    <style>");
            sb.AppendLine("      .card-bg { fill: #141923; stroke: #2c3a4f; stroke-width: 1.5; }");
            sb.AppendLine("      .card-header { fill: #1b2434; }");
            sb.AppendLine("      .card-title { fill: #4CC9A0; font-family: 'Segoe UI', Consolas, sans-serif; font-size: 13px; font-weight: 700; }");
            sb.AppendLine("      .col-name { fill: #e2e8f0; font-family: Consolas, 'Courier New', monospace; font-size: 11.5px; }");
            sb.AppendLine("      .col-type { fill: #64748b; font-family: Consolas, 'Courier New', monospace; font-size: 11px; }");
            sb.AppendLine("      .badge-pk { fill: #fbbf24; font-family: Consolas, monospace; font-size: 10px; font-weight: 700; }");
            sb.AppendLine("      .badge-fk { fill: #38bdf8; font-family: Consolas, monospace; font-size: 10px; font-weight: 700; }");
            sb.AppendLine("      .fk-line { stroke: #4CC9A0; stroke-width: 1.5; stroke-opacity: 0.75; fill: none; }");
            sb.AppendLine("    </style>");
            sb.AppendLine("  </defs>");

            // Dark Canvas Background + Subtle Grid
            sb.AppendLine($"  <rect width=\"100%\" height=\"100%\" fill=\"#0d1219\"/>");
            sb.AppendLine($"  <rect width=\"100%\" height=\"100%\" fill=\"url(#jeo-grid)\"/>");

            // 1. Render Connectors FIRST (always behind table cards)
            sb.AppendLine("  <g id=\"connectors\">");
            foreach (var link in diagram.Links)
            {
                if (link.Source?.Model is not TableNodeModel source) continue;
                if (link.Target?.Model is not TableNodeModel target) continue;
                if (!cards.TryGetValue(source, out var srcRect)) continue;
                if (!cards.TryGetValue(target, out var tgtRect)) continue;

                if (ReferenceEquals(source, target))
                {
                    // Self-referencing loop on top-right corner of card
                    var lx = srcRect.Right;
                    var ly = srcRect.Y + 14;
                    sb.AppendLine($"    <path class=\"fk-line\" d=\"M {Fmt(lx)} {Fmt(ly)} C {Fmt(lx + 42)} {Fmt(ly - 28)}, {Fmt(lx + 42)} {Fmt(ly + 36)}, {Fmt(lx)} {Fmt(ly + 16)}\" marker-end=\"url(#jeo-arrow)\"/>");
                    continue;
                }

                var p1 = GetBorderIntersection(srcRect, tgtRect.Center);
                var p2 = GetBorderIntersection(tgtRect, srcRect.Center);

                sb.AppendLine($"    <line class=\"fk-line\" x1=\"{Fmt(p1.X)}\" y1=\"{Fmt(p1.Y)}\" x2=\"{Fmt(p2.X)}\" y2=\"{Fmt(p2.Y)}\" marker-end=\"url(#jeo-arrow)\"/>");
            }
            sb.AppendLine("  </g>");

            // 2. Render Table Cards SECOND (crisp on top of all lines)
            sb.AppendLine("  <g id=\"tables\">");
            foreach (var node in nodes)
            {
                var rect = cards[node];
                var title = EscapeXml(string.IsNullOrWhiteSpace(node.Title) ? "Table" : node.Title);
                var columns = node.OrderedColumns ?? [];

                sb.AppendLine($"    <g transform=\"translate({Fmt(rect.X)}, {Fmt(rect.Y)})\">");
                sb.AppendLine($"      <rect class=\"card-bg\" width=\"{Fmt(rect.Width)}\" height=\"{Fmt(rect.Height)}\" rx=\"6\" ry=\"6\"/>");
                sb.AppendLine($"      <rect class=\"card-header\" x=\"1\" y=\"1\" width=\"{Fmt(rect.Width - 2)}\" height=\"{Fmt(HeaderHeight - 2)}\" rx=\"5\" ry=\"5\"/>");
                sb.AppendLine($"      <line x1=\"0\" y1=\"{Fmt(HeaderHeight)}\" x2=\"{Fmt(rect.Width)}\" y2=\"{Fmt(HeaderHeight)}\" stroke=\"#243042\" stroke-width=\"1\"/>");
                sb.AppendLine($"      <text class=\"card-title\" x=\"{Fmt(CardPaddingX)}\" y=\"21\">{title}</text>");

                for (int i = 0; i < columns.Count; i++)
                {
                    var col = columns[i];
                    var rowY = HeaderHeight + (i * RowHeight) + 15;
                    var colName = EscapeXml(col.Name ?? "");
                    var colType = EscapeXml(col.DataType ?? "");

                    if (col.IsPrimaryKey)
                    {
                        sb.AppendLine($"      <text class=\"badge-pk\" x=\"{Fmt(CardPaddingX)}\" y=\"{Fmt(rowY)}\">PK</text>");
                    }
                    else if (col.IsForeignKey)
                    {
                        sb.AppendLine($"      <text class=\"badge-fk\" x=\"{Fmt(CardPaddingX)}\" y=\"{Fmt(rowY)}\">FK</text>");
                    }

                    sb.AppendLine($"      <text class=\"col-name\" x=\"{Fmt(CardPaddingX + 24)}\" y=\"{Fmt(rowY)}\">{colName}</text>");
                    sb.AppendLine($"      <text class=\"col-type\" x=\"{Fmt(rect.Width - CardPaddingX)}\" y=\"{Fmt(rowY)}\" text-anchor=\"end\">{colType}</text>");
                }

                sb.AppendLine("    </g>");
            }
            sb.AppendLine("  </g>");
            sb.AppendLine("</svg>");

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static CardRect BuildCardRect(TableNodeModel node, double minX, double minY)
        {
            var title = string.IsNullOrWhiteSpace(node.Title) ? "Table" : node.Title;
            var columns = node.OrderedColumns ?? [];

            int maxChars = title.Length + 4;
            foreach (var col in columns)
            {
                var len = (col.Name?.Length ?? 0) + (col.DataType?.Length ?? 0) + 7;
                if (len > maxChars) maxChars = len;
            }

            var width = Math.Max(maxChars * 7.4 + (CardPaddingX * 2) + 28, 230.0);
            var height = HeaderHeight + (columns.Count * RowHeight) + CardPaddingBottom;

            var x = ((node.Position.X - minX) * SpreadFactor) + CanvasPadding;
            var y = ((node.Position.Y - minY) * SpreadFactor) + CanvasPadding;

            return new CardRect(x, y, width, height);
        }

        private static Point2D GetBorderIntersection(CardRect box, Point2D toward)
        {
            var dx = toward.X - box.Center.X;
            var dy = toward.Y - box.Center.Y;

            if (Math.Abs(dx) < 1e-6 && Math.Abs(dy) < 1e-6)
                return box.Center;

            var halfW = box.Width / 2.0;
            var halfH = box.Height / 2.0;

            var tx = Math.Abs(dx) > 1e-6 ? halfW / Math.Abs(dx) : double.PositiveInfinity;
            var ty = Math.Abs(dy) > 1e-6 ? halfH / Math.Abs(dy) : double.PositiveInfinity;
            var t = Math.Min(tx, ty);

            return new Point2D(box.Center.X + dx * t, box.Center.Y + dy * t);
        }

        private static string EscapeXml(string value) => SecurityElement.Escape(value) ?? string.Empty;

        private static string Fmt(double value) =>
            double.IsFinite(value) ? value.ToString("0.##", CultureInfo.InvariantCulture) : "0";

        private readonly record struct CardRect(double X, double Y, double Width, double Height)
        {
            public double Right => X + Width;
            public double Bottom => Y + Height;
            public Point2D Center => new(X + Width / 2.0, Y + Height / 2.0);
        }

        private readonly record struct Point2D(double X, double Y);
    }
}