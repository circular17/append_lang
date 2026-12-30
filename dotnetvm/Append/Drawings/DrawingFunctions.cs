using Append.AST;
using Append.Types;

namespace Append.Drawings
{
    /// <summary>
    /// Functions of the language on drawings
    /// </summary>
    internal static class DrawingFunctions
    {
        public const string Animate = "animate";

        private const string MadeColor = "rgb";

        private static readonly Dictionary<string, (byte Red, byte Green, byte Blue)> _colors = new()
        {
            ["black"] = (0, 0, 0),
            ["white"] = (255, 255, 255),
            ["gray"] = (128, 128, 128),
            ["red"] = (220, 40, 40),
            ["orange"] = (255, 150, 30),
            ["yellow"] = (250, 215, 40),
            ["green"] = (50, 160, 70),
            ["blue"] = (40, 110, 220),
            ["purple"] = (140, 70, 190),
            ["pink"] = (245, 130, 175),
            ["brown"] = (135, 85, 50)
        };

        /// <summary>
        /// Opens a window
        /// </summary>
        internal static Func<WindowOptions, IDrawingWindow> Open { get; set; } = options => new DrawingWindow(options);

        /// <summary>
        /// Finds the implementation of a function with two parameters that gives a drawing, or null if there is none
        /// </summary>
        internal static Func<Value, Value, Value>? Find(string name, TypeId first, TypeId second, TypeManager types)
        {
            return (name, first, second) switch
            {
                ("circle", _, TypeId.Float) when IsPair(first) => (center, radius) => ToValue(new Circle(ToPoint(center), ToDouble(radius))),
                ("rectangle", _, _) when IsPair(first) && IsPair(second) => (corner, size) => ToValue(new Rectangle(ToPoint(corner), ToPoint(size))),
                ("line", _, _) when IsPair(first) && IsPair(second) => (start, end) => ToValue(new Line(ToPoint(start), ToPoint(end))),
                ("text", _, TypeId.String) when IsPair(first) => (corner, text) => ToValue(new TextDrawing(ToPoint(corner), StringTypeDef.GetValue(text))),
                ("move", TypeId.Drawing, _) when IsPair(second) => (drawing, distance) => ToValue(Of(drawing).Move(ToPoint(distance))),
                ("color", TypeId.Drawing, _) when types.GetTypeDef(second).Name == "drawingColor" 
                    => (drawing, color) => ToValue(Of(drawing) with { Color = ToColor(color) }),
                _ => null
            };

            bool IsPair(TypeId type) => types.GetTypeDef(type) is TupleTypeDef { ElementTypes: [TypeId.Float, TypeId.Float] };
        }

        private static Drawing Of(Value value) => (Drawing)value.Object!;
        private static Drawing[] All(Value list) => [.. ListValue.Of(list).Items.Select(Of)];
        private static Value ToValue(Drawing drawing) => Value.FromObject(drawing, TypeId.Drawing);

        private static Point ToPoint(Value pair)
        {
            var items = ((TupleValue)pair.Object!).Items;
            return new(ToDouble(items[0]), ToDouble(items[1]));
        }

        private static double ToDouble(Value value)
        {
            // the size of a window is made of integers
            var number = value.TypeId == TypeId.Int ? Number.ToFloat(value.Data.Int) : value.Data.Float;
            return double.IsFinite(number) ? number : throw new RunException($"A drawing cannot be drawn with {value}.");
        }

        private static DrawingColor ToColor(Value value)
        {
            var tag = (TagValue)value.Object!;
            if (tag.Tag.Name != MadeColor)
            {
                var (red, green, blue) = _colors[tag.Tag.Name];
                return new(red, green, blue, value.ToString());
            }
            var parts = ((TupleValue)tag.Content.Object!).Items.Select(i => i.Data.Int is >= 0 and <= 255 ? (byte)i.Data.Int
                : throw new RunException($"The parts of a color go from 0 to 255, but there is {i}.")).ToArray();
            return new(parts[0], parts[1], parts[2], value.ToString());
        }

        /// <summary>
        /// Shows a list of drawings until the window is closed
        /// </summary>
        /// <param name="options">Value of type "windowOptions"</param>
        internal static Value Show(Value list, Value options)
        {
            var drawings = All(list);
            using var window = Open(GameFunctions.ReadOptions(options, isAnimated: false));
            while (!window.IsClosed)
                window.Draw(drawings);
            return Value.Void;
        }

        internal static FitCanvas FitTo(Value size) => new(ToSize(size));

        internal static Point ToSize(Value size)
        {
            var point = ToPoint(size);
            CheckSize(point);
            return point;
        }

        /// <param name="value">A drawing or a list of them</param>
        internal static Drawing[] ToDrawings(Value value) => value.Object is Drawing drawing ? [drawing] : All(value);

        internal static Value ToSvg(Value list, Value size) => Value.FromString(SvgFormat.Write(All(list), ToSize(size)));

        private static void CheckSize(Point size)
        {
            if (size.X is < 1 or > 10000 || size.Y is < 1 or > 10000)
                throw new RunException($"The width and the height go from 1 to 10000, but the size is {size}.");
        }
    }
}
