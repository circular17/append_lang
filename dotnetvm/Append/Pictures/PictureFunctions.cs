using Append.AST;
using Append.Types;

namespace Append.Pictures
{
    /// <summary>
    /// Functions of the language on pictures
    /// </summary>
    internal static class PictureFunctions
    {
        /// <summary>
        /// The types of these functions are only created when one of them is used
        /// </summary>
        public static readonly HashSet<string> Names = ["circle", "rectangle", "line", "text", "color", "move", "show", "svg", Animate];

        public const string Animate = "animate";

        public const string ColorTypeName = "pictureColor";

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

        public static ASTTypeDef ColorDefinition 
            => new(ColorTypeName, [.. _colors.Keys.Select(c => "#" + c), $"#{MadeColor} (int, int, int)"]);

        private static readonly Point _defaultSize = new(800, 600);

        /// <summary>
        /// Opens a window of the given size, telling whether what it shows changes with time
        /// </summary>
        internal static Func<Point, bool, IPictureWindow> Open { get; set; } = (size, isAnimated) => new PictureWindow(size, isAnimated);

        /// <param name="pairs">Types of two numbers: an int and a float can be mixed</param>
        public static IEnumerable<BinaryIntrinsic> MakeBinary(TypeId list, TypeId color, TypeId[] pairs)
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
                yield return Make("text", TypeId.String, (p, text) => new TextPicture(p, StringTypeDef.GetValue(text)));

                foreach (var transformed in ForAll("move", pair, (p, distance) => p.Move(ToPoint(distance))))
                    yield return transformed;

                BinaryIntrinsic Make(string name, TypeId type, Func<Point, Value, Picture> make)
                    => new(name, pair, type, (p, v) => ToValue(make(ToPoint(p), v)), TypeId.Picture);
            }
            foreach (var colored in ForAll("color", color, (p, c) => p with { Color = ToColor(c) }))
                yield return colored;

            var size = pairs[0]; // integers
            yield return new("show", TypeId.Picture, size, (p, s) => ShowAll([Of(p)], ToPoint(s)), TypeId.Void);
            yield return new("show", list, size, (l, s) => ShowAll(All(l), ToPoint(s)), TypeId.Void);
            yield return new("svg", TypeId.Picture, size, (p, s) => ToSvg([Of(p)], ToPoint(s)), TypeId.String);
            yield return new("svg", list, size, (l, s) => ToSvg(All(l), ToPoint(s)), TypeId.String);

            // the same function applies to a picture and to a list of them
            IEnumerable<BinaryIntrinsic> ForAll(string name, TypeId type, Func<Picture, Value, Picture> change)
                => [new(name, TypeId.Picture, type, (p, v) => ToValue(change(Of(p), v)), TypeId.Picture),
                    new(name, list, type, (l, v) => Value.FromObject(new ListValue([.. All(l).Select(p => ToValue(change(p, v)))]), list), list)];
        }

        public static UnaryIntrinsic[] MakeUnary(TypeId list)
            => [new("show", TypeId.Picture, p => ShowAll([Of(p)], _defaultSize), TypeId.Void),
                new("show", list, l => ShowAll(All(l), _defaultSize), TypeId.Void),
                new("svg", TypeId.Picture, p => ToSvg([Of(p)], _defaultSize), TypeId.String),
                new("svg", list, l => ToSvg(All(l), _defaultSize), TypeId.String)];

        private static Picture Of(Value value) => (Picture)value.Object!;
        private static Picture[] All(Value list) => [.. ListValue.Of(list).Items.Select(Of)];
        private static Value ToValue(Picture picture) => Value.FromObject(picture, TypeId.Picture);

        private static Point ToPoint(Value pair)
        {
            var items = ((TupleValue)pair.Object!).Items;
            return new(ToDouble(items[0]), ToDouble(items[1]));
        }

        private static double ToDouble(Value value)
        {
            var number = value.TypeId == TypeId.Int ? Number.ToFloat(value.Data.Int) : value.Data.Float;
            return double.IsFinite(number) ? number : throw new RunException($"A picture cannot be drawn with {value}.");
        }

        private static PictureColor ToColor(Value value)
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

        private static Value ShowAll(Picture[] pictures, Point size)
        {
            CheckSize(size);
            using var window = Open(size, false);
            while (!window.IsClosed)
                window.Draw(pictures);
            return Value.Void;
        }

        internal static IPictureWindow OpenWindow(Value size, bool isAnimated)
        {
            var point = ToPoint(size);
            CheckSize(point);
            return Open(point, isAnimated);
        }

        /// <param name="value">A picture or a list of them</param>
        internal static Picture[] ToPictures(Value value) => value.Object is Picture picture ? [picture] : All(value);

        private static Value ToSvg(Picture[] pictures, Point size)
        {
            CheckSize(size);
            return Value.FromString(SvgFormat.Write(pictures, size));
        }

        private static void CheckSize(Point size)
        {
            if (size.X is < 1 or > 10000 || size.Y is < 1 or > 10000)
                throw new RunException($"The width and the height go from 1 to 10000, but the size is {size}.");
        }
    }
}
