using System.Text;

namespace Append.Drawings
{
    /// <summary>
    /// Vector image that can be opened with a browser
    /// </summary>
    internal static class SvgFormat
    {
        // the position is the top of the text, whereas SVG uses the line on which the letters are
        private const double BaseLine = 0.8;

        public static string Write(IEnumerable<Drawing> drawings, Point size)
        {
            var result = new StringBuilder();
            result.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(size.X)}\" height=\"{F(size.Y)}\">\n");
            result.Append("  <rect width=\"100%\" height=\"100%\" fill=\"white\"/>\n");
            foreach (var drawing in drawings)
                result.Append("  ").Append(Write(drawing)).Append('\n');
            return result.Append("</svg>\n").ToString();
        }

        private static string Write(Drawing drawing)
        {
            var (x, y) = drawing.Position;
            var color = $"#{drawing.Color.Red:x2}{drawing.Color.Green:x2}{drawing.Color.Blue:x2}";
            switch (drawing)
            {
                case Circle circle:
                    return $"<circle cx=\"{F(x)}\" cy=\"{F(y)}\" r=\"{F(Math.Abs(circle.Radius))}\" fill=\"{color}\"/>";
                case Rectangle { Size: var size }:
                    return $"<rect x=\"{F(Math.Min(x, x + size.X))}\" y=\"{F(Math.Min(y, y + size.Y))}\" "
                        + $"width=\"{F(Math.Abs(size.X))}\" height=\"{F(Math.Abs(size.Y))}\" fill=\"{color}\"/>";
                case Line { End: var end }:
                    return $"<line x1=\"{F(x)}\" y1=\"{F(y)}\" x2=\"{F(end.X)}\" y2=\"{F(end.Y)}\" "
                        + $"stroke=\"{color}\" stroke-width=\"{F(Line.Thickness)}\"/>";
                case TextDrawing text:
                    return $"<text x=\"{F(x)}\" y=\"{F(y + TextDrawing.Size * BaseLine)}\" font-family=\"sans-serif\" "
                        + $"font-size=\"{F(TextDrawing.Size)}\" fill=\"{color}\" xml:space=\"preserve\">{Escape(text.Text)}</text>";
                default:
                    throw new NotSupportedException(drawing.GetType().Name);
            }
        }

        private static string F(double number) => Drawing.Format(number);

        /// <summary>
        /// Text without anything that could be read as XML. The characters that XML does not accept are replaced.
        /// </summary>
        private static string Escape(string text)
        {
            var result = new StringBuilder();
            foreach (var rune in text.EnumerateRunes())
                result.Append(rune.Value switch
                {
                    '&' => "&amp;",
                    '<' => "&lt;",
                    '>' => "&gt;",
                    < ' ' and not ('\t' or '\n' or '\r') or 0xFFFE or 0xFFFF => "\uFFFD",
                    _ => rune.ToString()
                });
            return result.ToString();
        }
    }
}
