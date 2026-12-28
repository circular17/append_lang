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
            => Value.FromInt(CountCodes(StringTypeDef.GetValue(text)));

        private static int CountCodes(string text)
        {
            var count = 0;
            for (int i = 0; i < text.Length; i += CodeLength(text, i))
                count++;
            return count;
        }

        /// <summary>
        /// Number of UTF-16 values of the code point at this position: 1 or 2
        /// </summary>
        private static int CodeLength(string text, int index) => char.IsSurrogatePair(text, index) ? 2 : 1;

        /// <summary>
        /// Position in the string of a code point, according to its index
        /// </summary>
        private static int FindCode(string text, int index)
        {
            var position = 0;
            for (; index > 0; index--)
                position += CodeLength(text, position);
            return position;
        }

        /// <summary>
        /// Splits a string after a number of code points, counted from the start or from the end
        /// </summary>
        private static (Value Start, Value End) Split(Value text, Value count, bool fromEnd)
        {
            var value = StringTypeDef.GetValue(text);
            var available = CountCodes(value);
            var index = ListValue.LimitCount(count, available);
            var position = FindCode(value, fromEnd ? available - index : index);
            return (Value.FromString(value[..position]), Value.FromString(value[position..]));
        }

        public static Value Take(Value text, Value count) => Split(text, count, fromEnd: false).Start;
        public static Value Skip(Value text, Value count) => Split(text, count, fromEnd: false).End;
        public static Value TakeLast(Value text, Value count) => Split(text, count, fromEnd: true).End;
        public static Value SkipLast(Value text, Value count) => Split(text, count, fromEnd: true).Start;

        /// <summary>
        /// Code point at this index, or null if there is none
        /// </summary>
        public static Value? At(Value text, long index)
        {
            var value = StringTypeDef.GetValue(text);
            if (index < 0 || index >= value.Length || index >= CountCodes(value))
                return null;
            return ReadCode(value, FindCode(value, (int)index));
        }

        public static Value? Last(Value text) => At(text, CountCodes(StringTypeDef.GetValue(text)) - 1);

        /// <summary>
        /// Code point with this number, or null if there is none
        /// </summary>
        public static Value? FromNumber(long code)
            => code is >= 0 and <= 0x10FFFF && System.Text.Rune.IsValid((int)code) ? Value.FromCodepoint(code) : null;

        private static Value ReadCode(string text, int position)
            => Value.FromCodepoint(System.Text.Rune.TryGetRuneAt(text, position, out var rune) 
                ? rune.Value : System.Text.Rune.ReplacementChar.Value);

        public static Value ToCodes(Value text, TypeId listType)
            => Value.FromObject(new ListValue([.. StringTypeDef.GetValue(text).EnumerateRunes().Select(r => Value.FromCodepoint(r.Value))]), listType);

        /// <summary>
        /// What is seen as characters, each one being a string that can contain several code points
        /// </summary>
        public static Value ToCharacters(Value text, TypeId listType)
        {
            List<Value> characters = [];
            var elements = System.Globalization.StringInfo.GetTextElementEnumerator(StringTypeDef.GetValue(text));
            while (elements.MoveNext())
                characters.Add(Value.FromString(elements.GetTextElement()));
            return Value.FromObject(new ListValue(characters), listType);
        }

        public static Value Join(Value list, Value separator)
            => Value.FromString(string.Join(StringTypeDef.GetValue(separator), ListValue.Of(list).Items.Select(i => i.ToString())));

        /// <summary>
        /// Whether the text contains this other text or code point
        /// </summary>
        public static Value Has(Value text, Value part)
            => Value.FromBool(StringTypeDef.GetValue(text).Contains(part.ToString(), StringComparison.Ordinal));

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
