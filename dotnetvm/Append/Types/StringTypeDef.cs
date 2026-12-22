namespace Append.Types
{
    public class StringTypeDef()
        : TypeDef("string", [])
    {
        public override Value MakeValueFromLiteral(TypeId type, string text)
        {
            if (!TypeManager.IsRefType(type))
                throw new Exception("A string is always a reference");            

            if (text.StartsWith('\"') && text.EndsWith('\"'))
                return Value.FromObject(Unescape(text), type);
            else
                throw new Exception($"String litteral expected (\"...\")");
        }

        public static string GetValue(Value value)
        {
            if (value.IsReference)
                return (string)value.Object!;
            else
                throw new Exception("Reference type expected");
        }

        public override string ToLiteral(Value value)
        {
            return Escape(GetValue(value));
        }

        /// <summary>
        /// Text of a string literal, given with its quotes
        /// </summary>
        public static string Unescape(string literal)
            => literal[1..^1].Replace("\"\"", "\"").Replace("{{", "{").Replace("}}", "}");

        /// <summary>
        /// String literal with its quotes
        /// </summary>
        public static string Escape(string text)
            => $"\"{EscapeText(text)}\"";

        /// <summary>
        /// Text as it is written inside the quotes of a literal
        /// </summary>
        public static string EscapeText(string text)
            => text.Replace("\"", "\"\"").Replace("{", "{{").Replace("}", "}}");
    }
}
