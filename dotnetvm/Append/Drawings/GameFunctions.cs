using Append.AST;
using Append.Types;

namespace Append.Drawings
{
    /// <summary>
    /// Function "play" of the language. It is declared in stdlib/game.ap, with its types.
    /// </summary>
    internal static class GameFunctions
    {
        public const string Play = "play";

        public const string Title = "title";
        public const string Canvas = "canvas";
        public const string WindowSize = "windowSize";
        public const string FullScreen = "fullscreen";
        public const string Fit = "fit";
        public const string Draw = "draw";
        public const string Step = "step";

        public const string Letter = "letter";
        public const string Digit = "digit";

        /// <summary>
        /// Implementation of the native function
        /// </summary>
        /// <param name="functions">Type of the record with the functions "draw" and "step"</param>
        public static Func<ASTNode[], ASTNode> Bind(TypeManager types, RecordTypeDef functions)
        {
            var step = (FunctionTypeDef)types.GetTypeDef(functions.FieldTypes[Array.IndexOf(functions.FieldNames, Step)]);
            var makeInput = MakeConverter(types, step.Parameters[1]);
            return parameters => new ASTPlay(parameters, makeInput);
        }

        /// <param name="options">Value of type "windowOptions"</param>
        public static WindowOptions ReadOptions(Value options, bool isAnimated)
        {
            var record = RecordValue.Of(options);
            var canvas = (TagValue)Find(Canvas).Object!;
            var size = Find(WindowSize);
            var part = size.TypeId == TypeId.Percent ? PercentNumber.ToFloat(size) : (double?)null;
            if (part != null && part is not (>= 0.01 and <= 1))
                throw new RunException($"The size of a window goes from 1% to 100% of the screen, but it is {size}.");
            return new(StringTypeDef.GetValue(Find(Title)), 
                canvas.Tag.Name == Fit ? DrawingFunctions.FitTo(canvas.Content) : new DpiCanvas(ToDpi(canvas.Content.Data.Float)), isAnimated)
            {
                WorkspacePart = part ?? 1,
                WindowSize = part == null ? DrawingFunctions.ToSize(size) : null,
                IsFullScreen = Find(FullScreen).Data.Bool
            };

            Value Find(string name) => record.Items[Array.IndexOf(record.FieldNames, name)];
        }

        private static double ToDpi(double value)
            => value is >= 1 and <= 10000 ? value 
                : throw new RunException($"The number of units per inch goes from 1 to 10000, but it is {Value.FromFloat(value)}.");

        /// <summary>
        /// Function that makes the value given to the program
        /// </summary>
        private static Func<double, WindowInput, Value> MakeConverter(TypeManager types, TypeId inputType)
        {
            var record = (RecordTypeDef)types.GetTypeDef(inputType);
            var keyList = TypeOf("held");
            var key = ((ListTypeDef)types.GetTypeDef(keyList)).ElementType;
            var tags = (TagTypeDef)types.GetTypeDef(key);

            return (seconds, input) => Value.FromObject(new RecordValue(record.FieldNames, [.. record.FieldNames.Select(name => name switch
            {
                "seconds" => Value.FromFloat(seconds),
                "held" => ToList(input.Held),
                "pressed" => ToList(input.Pressed),
                "mouse" => ToPair(input.Mouse, TypeOf(name)),
                "clicked" => Value.FromBool(input.IsClicked),
                Canvas => ToPair(input.CanvasSize, TypeOf(name)),
                _ => throw new NotSupportedException(name)
            })]), inputType);

            TypeId TypeOf(string field) => record.FieldTypes[Array.IndexOf(record.FieldNames, field)];

            static Value ToPair(Point point, TypeId type)
                => Value.FromObject(new TupleValue([Value.FromFloat(point.X), Value.FromFloat(point.Y)]), type);

            Value ToList(IReadOnlyList<WindowKey> keys) => Value.FromObject(new ListValue([.. keys.Select(ToValue)]), keyList);

            Value ToValue(WindowKey pressed)
                => Value.FromObject(new TagValue(tags.FindTag(pressed.TagName)!, pressed switch
                {
                    { Content: null } => Value.Void,
                    { TagName: Letter } => Value.FromCodepoint(pressed.Content.Value),
                    _ => Value.FromInt(pressed.Content.Value)
                }), key);
        }
    }
}
