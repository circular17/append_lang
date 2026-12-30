using System.Globalization;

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
        internal static int CodeLength(string text, int index) => char.IsSurrogatePair(text, index) ? 2 : 1;

        /// <summary>
        /// Position in the string of a code point, according to its index
        /// </summary>
        internal static int FindCode(string text, long index)
        {
            int position = 0;
            while (index > 0 && position < text.Length)
            {
                position += CodeLength(text, position);
                index--;
            }
            return index == 0 ? position : -1;
        }

        /// <summary>
        /// Splits a string after a number of code points, counted from the start
        /// </summary>
        private static (Value Start, Value End) Split(Value text, Value count)
        {
            var value = StringTypeDef.GetValue(text);
            var available = CountCodes(value);
            var index = ListValue.LimitCount(count, available);
            var position = FindCode(value, index);
            return (Value.FromString(value[..position]), Value.FromString(value[position..]));
        }

        // Walk backwards only as far as needed. A surrogate pair is one code point.
        internal static int FromEnd(string text, long count)
        {
            int position = text.Length;
            while (count > 0 && position > 0)
            {
                position -= position >= 2 && char.IsSurrogatePair(text, position - 2) ? 2 : 1;
                count--;
            }
            return count == 0 ? position : -1;
        }

        public static Value TakeOrSkipLast(Value text, Value count, bool take)
        {
            var s = StringTypeDef.GetValue(text);
            int start = Math.Max(0, FromEnd(s, ListValue.LimitCount(count, s.Length)));
            return Value.FromString(take ? s[start..] : s[..start]);
        }

        public static Value FirstOrLast(Value text, bool last, OutcomeTypeDef optional, TypeId result)
        {
            var s = StringTypeDef.GetValue(text);
            return Value.FromObject(s.Length == 0 ? new TagValue(optional.Missing, Value.Void)
                : new TagValue(optional.Ok, ReadCode(s, last ? FromEnd(s, 1) : 0)), result);
        }

        public static Value Take(Value text, Value count) => Split(text, count).Start;
        public static Value Skip(Value text, Value count) => Split(text, count).End;

        /// <summary>
        /// Code point at this index, or null if there is none
        /// </summary>
        public static Value? At(Value text, long index)
        {
            var value = StringTypeDef.GetValue(text);
            if (index < 0 || index >= value.Length)
                return null;
            int position = FindCode(value, index);
            return position >= 0 && position < value.Length ? ReadCode(value, position) : null;
        }

        /// <summary>
        /// Code point with this number, or null if there is none
        /// </summary>
        public static Value? FromNumber(long code)
            => code is >= 0 and <= 0x10FFFF && System.Text.Rune.IsValid((int)code) ? Value.FromCodepoint(code) : null;

        internal static Value ReadCode(string text, int position)
            => Value.FromCodepoint(System.Text.Rune.TryGetRuneAt(text, position, out var rune) 
                ? rune.Value : System.Text.Rune.ReplacementChar.Value);

        public static Value ToCodes(Value text, TypeId listType)
            => Value.FromObject(new ListValue([.. StringTypeDef.GetValue(text).EnumerateRunes().Select(r => Value.FromCodepoint(r.Value))]), listType);

        /// <summary>
        /// Writes the question, then waits for a line. There is none at the end of the input.
        /// </summary>
        public static Value? Ask(Value question)
        {
            Console.Write(StringTypeDef.GetValue(question));
            Console.Out.Flush();
            return Console.ReadLine() is string answer ? Value.FromString(answer) : null;
        }

        /// <summary>
        /// What is seen as characters, each one being a string that can contain several code points
        /// </summary>
        public static Value ToCharacters(Value text, TypeId listType)
        {
            List<Value> characters = [];
            var elements = StringInfo.GetTextElementEnumerator(StringTypeDef.GetValue(text));
            while (elements.MoveNext())
                characters.Add(Value.FromString(elements.GetTextElement()));
            return Value.FromObject(new ListValue([.. characters]), listType);
        }

        /// <summary>
        /// Texts between the separators, including the empty ones so that columns are not shifted
        /// </summary>
        public static Value Split(Value text, Value separator, TypeId listType)
        {
            var by = separator.ToString();
            if (by == "")
                throw new RunException("The separator cannot be empty. Use 'codes' or 'chars' to split everywhere.");
            return Value.FromObject(new ListValue([.. StringTypeDef.GetValue(text).Split(by).Select(Value.FromString)]), listType);
        }

        /// <summary>
        /// Number written in a text, or null. It does not depend on the language of the system.
        /// </summary>
        public static Value? ParseInt(Value text)
            => long.TryParse(StringTypeDef.GetValue(text).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) 
                && Number.IsFinite(number) ? Value.FromInt(number) : null;

        public static Value? ParseFloat(Value text)
            => double.TryParse(StringTypeDef.GetValue(text).Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint 
                | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number) 
                && double.IsFinite(number) ? Value.FromFloat(number) : null;

        public static Value Join(Value list, Value separator)
            => Value.FromString(string.Join(separator.ToString(), ListValue.Of(list).Items.Select(i => i.ToString())));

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
            var missing = width.Data.Int - new StringInfo(StringTypeDef.GetValue(text)).LengthInTextElements;
            if (missing > MaxLength)
                throw new RunException("The string would be too long.");
            return new string(' ', (int)Math.Max(missing, 0));
        }
    }
}
