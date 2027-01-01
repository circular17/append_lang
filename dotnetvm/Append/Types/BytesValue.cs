using System.Globalization;
using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Content of a file or a part of it. Like a list, it is copied when it is modified while something else may refer to it.
    /// </summary>
    public sealed class BytesValue(Memory<byte> content) : ContainerValue, IEquatable<BytesValue>
    {
        private readonly Memory<byte> _content = content;

        /// <summary>
        /// Whether other bytes may use the same memory
        /// </summary>
        private bool _isMemoryShared;

        public ReadOnlyMemory<byte> Content => _content;

        public static BytesValue Of(Value value) => (BytesValue)value.Object!;

        public static Value ToValue(Memory<byte> content) => Value.FromObject(new BytesValue(content), TypeId.Bytes);

        /// <summary>
        /// Part of these bytes, which are not copied
        /// </summary>
        internal Value Slice(int start, int count)
        {
            _isMemoryShared = true;
            return Value.FromObject(new BytesValue(_content.Slice(start, count)) { _isMemoryShared = true }, TypeId.Bytes);
        }

        /// <summary>
        /// These bytes if they can be modified, otherwise a copy
        /// </summary>
        internal BytesValue ToModifiable() => IsShared || _isMemoryShared ? new BytesValue(_content.ToArray()) : this;

        /// <summary>
        /// Changes a byte of this content, which must be modifiable
        /// </summary>
        internal void SetByte(int index, Value number) => _content.Span[index] = ToByte(number);

        /// <summary>
        /// Changes the bytes from this index. This content must be modifiable.
        /// </summary>
        internal void SetBytes(int index, BytesValue bytes) => bytes._content.CopyTo(_content[index..]);

        private static byte ToByte(Value number)
            => number.Data.Int is >= 0 and <= 255 ? (byte)number.Data.Int
                : throw new RunException($"A byte is between 0 and 255 but there is {number}.");

        public bool Equals(BytesValue? other) => other != null && Content.Span.SequenceEqual(other.Content.Span);

        public override bool Equals(object? other) => Equals(other as BytesValue);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.AddBytes(Content.Span);
            return hash.ToHashCode();
        }

        /// <summary>
        /// Two hexadecimal digits for each byte: "89 50 4E 47"
        /// </summary>
        public override string ToString()
        {
            var text = new StringBuilder(Content.Length * 3);
            foreach (var b in Content.Span)
            {
                if (text.Length > 0)
                    text.Append(' ');
                text.Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }

        /// <summary>
        /// Bytes as written in a program
        /// </summary>
        public string ToLiteral() => $"\"{this}\" bytes";

        /// <summary>
        /// Reads two hexadecimal digits for each byte. The spaces are required, so that a word like "cafe" is not understood as bytes.
        /// </summary>
        public static Value Parse(Value text)
        {
            var parts = StringTypeDef.GetValue(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return ToValue(Array.ConvertAll(parts, ParseByte));
        }

        private static byte ParseByte(string part)
        {
            const int MaxLength = 20;
            if (part.Length == 2 && part.All(char.IsAsciiHexDigit))
                return byte.Parse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

            var isHexadecimal = part.All(char.IsAsciiHexDigit) && part.Length % 2 == 0;
            var suggestion = isHexadecimal ? string.Join(' ', part.Take(MaxLength).Chunk(2).Select(c => new string(c).ToUpperInvariant())) : "0A FF";
            throw new RunException($"'{(part.Length > MaxLength ? string.Concat(part.EnumerateRunes().Take(MaxLength)) + "..." : part)}' is not a byte. "
                + $"Write two hexadecimal digits for each one, with spaces between them, like \"{suggestion}\" bytes. "
                + "For the bytes of a text, use 'encode #utf8'.");
        }

        public static Value FromList(Value numbers)
        {
            var items = ListValue.Of(numbers).Items;
            var content = new byte[items.Count];
            for (int i = 0; i < content.Length; i++)
                content[i] = ToByte(items[i]);
            return ToValue(content);
        }

        public static Value ToList(Value bytes, TypeId listType)
            => Value.FromObject(new ListValue(Array.ConvertAll(Of(bytes).Content.ToArray(), b => Value.FromInt(b))), listType);

        public static Value Count(Value bytes) => Value.FromInt(Of(bytes).Content.Length);

        public static Value Concat(Value first, Value second)
        {
            var (a, b) = (Of(first)._content, Of(second)._content);
            if (a.IsEmpty || b.IsEmpty)
                return Of(a.IsEmpty ? second : first).Slice(0, a.Length + b.Length);
            var result = new byte[checked(a.Length + b.Length)];
            a.CopyTo(result);
            b.CopyTo(result.AsMemory(a.Length));
            return ToValue(result);
        }

        public static Value Join(Value parts, Value separator)
        {
            var between = Of(separator).Content;
            var items = ListValue.Of(parts).Items;
            var result = new MemoryStream();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                    result.Write(between.Span);
                result.Write(Of(items[i]).Content.Span);
            }
            return ToValue(result.ToArray());
        }

        public static Value At(Value bytes, Value index, OutcomeTypeDef optional, TypeId type)
        {
            var content = Of(bytes).Content.Span;
            return Value.FromObject(index.Data.Int >= 0 && index.Data.Int < content.Length
                ? new TagValue(optional.Ok, Value.FromInt(content[(int)index.Data.Int])) : new TagValue(optional.Missing, Value.Void), type);
        }

        public static Value Encode(Value text, Value encoding)
        {
            var s = StringTypeDef.GetValue(text);
            var name = ((TagValue)encoding.Object!).Tag.Name;
            try
            {
                return ToValue(FindEncoding(name).GetBytes(s));
            }
            catch (EncoderFallbackException e)
            {
                var unknown = e.CharUnknownHigh != 0 ? $"{e.CharUnknownHigh}{e.CharUnknownLow}" : e.CharUnknown.ToString();
                throw new RunException($"The character \"{unknown}\" does not exist in #{name}.");
            }
        }

        /// <returns>None if the bytes are not a text in this encoding</returns>
        public static Value Decode(Value bytes, Value encoding, OutcomeTypeDef optional, TypeId type)
        {
            try
            {
                var text = FindEncoding(((TagValue)encoding.Object!).Tag.Name).GetString(Of(bytes).Content.Span);
                return Value.FromObject(new TagValue(optional.Ok, Value.FromString(text)), type);
            }
            catch (DecoderFallbackException)
            {
                return Value.FromObject(new TagValue(optional.Missing, Value.Void), type);
            }
        }

        // what is not possible is an error, rather than being silently replaced
        private static Encoding FindEncoding(string name)
            => Encoding.GetEncoding(name switch { "latin1" => "iso-8859-1", "ascii" => "us-ascii", _ => "utf-8" }, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    }

    public class BytesTypeDef() : TypeDef("bytes", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => BytesValue.Parse(Value.FromString(text));

        public override string ToLiteral(Value value) => BytesValue.Of(value).ToLiteral();
    }
}
