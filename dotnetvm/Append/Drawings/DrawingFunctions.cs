using Append.AST;
using Append.Types;

namespace Append.Drawings
{
    /// <summary>
    /// Functions of the language on drawings
    /// </summary>
    internal static class DrawingFunctions
    {
        /// <summary>
        /// The types of these functions are only created when one of them is used
        /// </summary>
        public static readonly HashSet<string> Names = ["circle", "rectangle", "line", "text", "color", "move", "show", "svg", Animate];

        public const string Animate = "animate";

        public const string ColorTypeName = "drawingColor";
        public const string OptionsTypeName = "windowOptions";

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

        private static readonly Point _defaultSize = new(800, 600);

        /// <summary>
        /// Opens a window
        /// </summary>
        internal static Func<WindowOptions, IDrawingWindow> Open { get; set; } = options => new DrawingWindow(options);

        /// <param name="pairs">Types of two numbers: an int and a float can be mixed</param>
        /// <param name="options">Type of the options of a window</param>
        /// <param name="title">Title of the windows</param>
        public static IEnumerable<BinaryIntrinsic> MakeBinary(TypeId list, TypeId color, TypeId[] pairs, TypeId options, string title)
        {
            foreach (var pair in pairs)
            {
                foreach (var number in new[] { TypeId.Int, TypeId.Float })
                    yield return Make("circle", number, (p, radius) => new Circle(p, ToDouble(radius)));
                foreach (var other in pairs)
                {
                    yield return Make("rectangle", other, (p, size) => new Rectangle(p, ToPoint(size)));
                    yield return Make("line", other, (p, end) => new Line(p, ToPoint(end)));
                }
                yield return Make("text", TypeId.String, (p, text) => new TextDrawing(p, StringTypeDef.GetValue(text)));

                foreach (var transformed in ForAll("move", pair, (p, distance) => p.Move(ToPoint(distance))))
                    yield return transformed;

                BinaryIntrinsic Make(string name, TypeId type, Func<Point, Value, Drawing> make)
                    => new(name, pair, type, (p, v) => ToValue(make(ToPoint(p), v)), TypeId.Drawing);
            }
            foreach (var colored in ForAll("color", color, (p, c) => p with { Color = ToColor(c) }))
                yield return colored;

            var size = pairs[0]; // integers
            yield return new("show", TypeId.Drawing, size, (p, s) => ShowAll([Of(p)], ToPoint(s), title), TypeId.Void);
            yield return new("show", list, size, (l, s) => ShowAll(All(l), ToPoint(s), title), TypeId.Void);
            yield return new("show", TypeId.Drawing, options, (p, o) => ShowAll([Of(p)], GameFunctions.ReadOptions(o, isAnimated: false)), TypeId.Void);
            yield return new("show", list, options, (l, o) => ShowAll(All(l), GameFunctions.ReadOptions(o, isAnimated: false)), TypeId.Void);
            yield return new("svg", TypeId.Drawing, size, (p, s) => ToSvg([Of(p)], ToPoint(s)), TypeId.String);
            yield return new("svg", list, size, (l, s) => ToSvg(All(l), ToPoint(s)), TypeId.String);

            // the same function applies to a drawing and to a list of them
            IEnumerable<BinaryIntrinsic> ForAll(string name, TypeId type, Func<Drawing, Value, Drawing> change)
                => [new(name, TypeId.Drawing, type, (p, v) => ToValue(change(Of(p), v)), TypeId.Drawing),
                    new(name, list, type, (l, v) => Value.FromObject(new ListValue([.. All(l).Select(p => ToValue(change(p, v)))]), list), list)];
        }

        public static UnaryIntrinsic[] MakeUnary(TypeId list, string title)
            => [new("show", TypeId.Drawing, p => ShowAll([Of(p)], _defaultSize, title), TypeId.Void),
                new("show", list, l => ShowAll(All(l), _defaultSize, title), TypeId.Void),
                new("svg", TypeId.Drawing, p => ToSvg([Of(p)], _defaultSize), TypeId.String),
                new("svg", list, l => ToSvg(All(l), _defaultSize), TypeId.String)];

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

        private static Value ShowAll(Drawing[] drawings, Point size, string title)
        {
            CheckSize(size);
            return ShowAll(drawings, new(title, new FitCanvas(size), IsAnimated: false));
        }

        private static Value ShowAll(Drawing[] drawings, WindowOptions options)
        {
            using var window = Open(options);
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

        private static Value ToSvg(Drawing[] drawings, Point size)
        {
            CheckSize(size);
            return Value.FromString(SvgFormat.Write(drawings, size));
        }

        private static void CheckSize(Point size)
        {
            if (size.X is < 1 or > 10000 || size.Y is < 1 or > 10000)
                throw new RunException($"The width and the height go from 1 to 10000, but the size is {size}.");
        }
    }
}
