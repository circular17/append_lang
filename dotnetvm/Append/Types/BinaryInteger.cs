using System.Globalization;

namespace Append.Types
{
    /// <summary>
    /// Conversions between bytes and integers, for a size in bits, #signed or #unsigned, and #little or #big
    /// </summary>
    internal static class BinaryInteger
    {
        private const int MaxIntSize = 64;
        private const int MaxDecimalSize = 96; // all the integers of this size are decimals

        /// <summary>
        /// Reads an int, which has special values instead of the two lowest integers and of the highest one
        /// </summary>
        public static Value ReadInt(Value[] arguments)
        {
            var number = Read(arguments, MaxIntSize);
            return number > Number.NegativeInfinity && number < Number.Infinity ? Value.FromInt((long)number)
                : throw new RunException($"The number {ToText(number)} cannot be an int. Read it with 'decimal' instead of 'int'.");
        }

        public static Value ReadDecimal(Value[] arguments) => Value.FromDecimal((decimal)Read(arguments, MaxDecimalSize));

        private static Int128 Read(Value[] arguments, int maxSize)
        {
            var content = BytesValue.Of(arguments[0]).Content.Span;
            var (size, isSigned, isLittle) = ReadFormat(arguments, maxSize);
            if (content.Length != size / 8)
                throw new RunException($"An integer of {size} bits takes {size / 8} {(size == 8 ? "byte" : "bytes")} but there {(content.Length == 1 ? "is" : "are")} {content.Length}.");

            Int128 number = 0;
            for (int i = 0; i < content.Length; i++)
                number = number << 8 | content[isLittle ? content.Length - 1 - i : i];
            return isSigned && number >= Int128.One << (size - 1) ? number - (Int128.One << size) : number;
        }

        public static Value Write(Value[] arguments)
        {
            var (size, isSigned, isLittle) = ReadFormat(arguments, MaxDecimalSize);
            var number = ToInteger(arguments[0]);
            var min = isSigned ? -(Int128.One << (size - 1)) : 0;
            var max = (Int128.One << (isSigned ? size - 1 : size)) - 1;
            if (number < min || number > max)
                throw new RunException($"With {size} bits and #{(isSigned ? "signed" : "unsigned")}, a number is between {ToText(min)} and {ToText(max)} but there is {ToText(number)}.");

            var content = new byte[size / 8];
            for (int i = 0; i < content.Length; i++, number >>= 8)
                content[isLittle ? i : content.Length - 1 - i] = (byte)(number & 0xFF);
            return BytesValue.ToValue(content);
        }

        private static Int128 ToInteger(Value value)
        {
            if (value.TypeId == TypeId.Int && Number.IsFinite(value.Data.Int))
                return value.Data.Int;
            // the largest decimals have 96 bits
            return value.Object is decimal number && decimal.IsInteger(number) ? (Int128)number
                : throw new RunException($"Only an integer can be converted to bytes but there is {value}.");
        }

        private static (int Size, bool IsSigned, bool IsLittle) ReadFormat(Value[] arguments, int maxSize)
        {
            static string NameOf(Value tag) => ((TagValue)tag.Object!).Tag.Name;

            var size = arguments[1].Data.Int;
            if (size < 8 || size > maxSize || size % 8 != 0)
                throw new RunException($"The size of an integer is in bits. It must be a multiple of 8 between 8 and {maxSize} but it is {arguments[1]}.");
            return ((int)size, NameOf(arguments[2]) == "signed", NameOf(arguments[3]) == "little");
        }

        private static string ToText(Int128 number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
