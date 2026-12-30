using Append.AST;
using Append.Types;

namespace Append.Drawings
{
    /// <summary>
    /// Function "play" of the language, and the types that describe the keyboard and the mouse
    /// </summary>
    internal static class GameFunctions
    {
        public const string Play = "play";

        /// <summary>
        /// It is generic like a function of a program, except that its body is native
        /// </summary>
        /// <param name="free">Name of the type of the state, which must not be the one of another type</param>
        public static string PlayHeader(string free) 
            => $"any {free} func start: {free} '{Play}' options: {free}-{OptionsTypeName} -> {free}";

        public const string OptionsTypeName = "playOptions";

        /// <summary>
        /// Definition of the type of the second parameter, which has default values
        /// </summary>
        public static string OptionsDefinition(string free)
            => $"type {free}-{OptionsTypeName} = {{. {Size}: int^2 = (800, 600), {Title}: string = \"{DrawingFunctions.DefaultTitle}\", "
                + $"{Draw}: ({free} => (drawing | [drawing])), {Step}: ({free}; {InputTypeName} => {free}) }}";

        public const string Title = "title";
        public const string Size = "size";
        public const string Draw = "draw";
        public const string Step = "step";

        public const string InputTypeName = "input";
        public const string KeyTypeName = "inputKey";

        public const string Letter = "letter";
        public const string Digit = "digit";

        public static ASTTypeDef KeyDefinition
            => new(KeyTypeName, ["#left", "#right", "#up", "#down", "#space", "#enter", "#backspace", "#tab", "#shift", "#control", "#alt",
                $"#{Letter} codepoint", $"#{Digit} int"]);

        public static ASTTypeDef InputDefinition
            => new(InputTypeName, [RecordTypeDef.NameFor([("seconds", "float"), ("held", $"[{KeyTypeName}]"), ("pressed", $"[{KeyTypeName}]"), 
                ("mouse", "(float, float)"), ("clicked", "bool")])]);

        /// <summary>
        /// Function that makes the value given to the program
        /// </summary>
        public static Func<double, WindowInput, Value> MakeConverter(TypeManager types, TypeId inputType)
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
                "mouse" => Value.FromObject(new TupleValue([Value.FromFloat(input.Mouse.X), Value.FromFloat(input.Mouse.Y)]), TypeOf(name)),
                "clicked" => Value.FromBool(input.IsClicked),
                _ => throw new NotSupportedException(name)
            })]), inputType);

            TypeId TypeOf(string field) => record.FieldTypes[Array.IndexOf(record.FieldNames, field)];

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
