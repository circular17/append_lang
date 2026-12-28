using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Unicode code point, stored as a number. It is written like a string containing only this code point.
    /// </summary>
    public class CodepointTypeDef() : TypeDef("codepoint", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => TryParse(StringTypeDef.Unescape(text), out var value) ? value : throw new Exception("Code point expected");

        public override string ToLiteral(Value value) => StringTypeDef.Escape(value.ToString());

        public static string Format(long code) => char.ConvertFromUtf32((int)code);

        /// <summary>
        /// Code point of a string that contains only one
        /// </summary>
        public static bool TryParse(string text, out Value value)
        {
            var isAlone = Rune.TryGetRuneAt(text + " ", 0, out var rune) && rune.Utf16SequenceLength == text.Length;
            value = isAlone ? Value.FromCodepoint(rune.Value) : default;
            return isAlone;
        }
    }
}
