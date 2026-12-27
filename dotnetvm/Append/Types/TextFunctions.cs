namespace Append.Types
{
    /// <summary>
    /// Functions on strings. The length is in Unicode code points, except to align text, where what matters is what is seen.
    /// </summary>
    internal static class TextFunctions
    {
        private const int MaxLength = 1 << 29;

        /// <summary>
        /// Number of code points, so that the length of two joined strings is the sum of their lengths
        /// </summary>
        public static Value Count(Value text)
            => Value.FromInt(StringTypeDef.GetValue(text).EnumerateRunes().Count());

        public static Value Repeat(Value text, Value count)
        {
            var repeated = StringTypeDef.GetValue(text);
            var times = count.Data.Int;
            if (!Number.IsFinite(times))
                throw new RunException($"A string cannot be repeated {count} times.");
            if (times <= 0 || repeated.Length == 0)
                return Value.FromString("");
            if (times > MaxLength / repeated.Length)
                throw new RunException("The string would be too long.");
            return Value.FromString(new System.Text.StringBuilder().Insert(0, repeated, (int)times).ToString());
        }

        public static Value AlignLeft(Value text, Value width) 
            => Value.FromString(StringTypeDef.GetValue(text) + Padding(text, width));

        public static Value AlignRight(Value text, Value width) 
            => Value.FromString(Padding(text, width) + StringTypeDef.GetValue(text));

        /// <summary>
        /// Spaces to add to reach the width. An accent or an emoji made of several code points is seen as one character.
        /// </summary>
        private static string Padding(Value text, Value width)
        {
            if (!Number.IsFinite(width.Data.Int))
                throw new RunException($"The width of a text cannot be {width}.");
            var missing = width.Data.Int - new System.Globalization.StringInfo(StringTypeDef.GetValue(text)).LengthInTextElements;
            if (missing > MaxLength)
                throw new RunException("The string would be too long.");
            return new string(' ', (int)Math.Max(missing, 0));
        }
    }
}
