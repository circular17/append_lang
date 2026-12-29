using System.Globalization;
using Append.Types;

namespace Append.Drawings
{
    public readonly record struct Point(double X, double Y)
    {
        public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);

        public override string ToString() => $"({Drawing.Format(X)}, {Drawing.Format(Y)})";
    }

    /// <param name="Name">Way to write it in a program</param>
    public readonly record struct DrawingColor(byte Red, byte Green, byte Blue, string Name)
    {
        public static readonly DrawingColor Black = new(0, 0, 0, "#black");
    }

    /// <summary>
    /// Something to draw, whatever is used to show it. The positions are in pixels from the top left corner.
    /// </summary>
    public abstract record Drawing(Point Position)
    {
        public DrawingColor Color { get; init; } = DrawingColor.Black;

        public virtual Drawing Move(Point distance) => this with { Position = Position + distance };

        /// <summary>
        /// Name of the function that makes it, with what is after it
        /// </summary>
        protected abstract string Description { get; }

        internal static string Format(double number) => number.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Text as in the source code
        /// </summary>
        public sealed override string ToString()
            => $"{Position} {Description}" + (Color == DrawingColor.Black ? "" : $" \\ color {Color.Name}");
    }

    public record Circle(Point Position, double Radius) : Drawing(Position)
    {
        protected override string Description => $"circle {Format(Radius)}";
    }

    public record Rectangle(Point Position, Point Size) : Drawing(Position)
    {
        protected override string Description => $"rectangle {Size}";
    }

    public record Line(Point Position, Point End) : Drawing(Position)
    {
        public const double Thickness = 2;

        public override Drawing Move(Point distance) => this with { Position = Position + distance, End = End + distance };

        protected override string Description => $"line {End}";
    }

    public record TextDrawing(Point Position, string Text) : Drawing(Position)
    {
        public const double Size = 20;

        protected override string Description => $"text {StringTypeDef.Escape(Text)}";
    }

    public class DrawingTypeDef() : TypeDef("drawing", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}
