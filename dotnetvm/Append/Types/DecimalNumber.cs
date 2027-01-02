using System.Globalization;
using System.Numerics;

namespace Append.Types
{
    /// <summary>
    /// Type of the exact decimal numbers, which are the ones of .NET
    /// </summary>
    public class DecimalTypeDef() : TypeDef("decimal", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => DecimalNumber.FromLiteral(text) ?? throw new Exception("Decimal number expected");

        public override string ToLiteral(Value value) => DecimalNumber.Format(value);
    }

    /// <summary>
    /// Calculations on decimal numbers. As with the other numbers, there are special values: inf when the result
    /// is too large, and undef when there is none.
    /// </summary>
    internal static class DecimalNumber
    {
        private const int MaxDecimals = 28;
        private const int MaxDecimalsInText = 1000;

        public static bool IsFinite(Value value) => value.Object is decimal;

        private static decimal Get(Value value) => (decimal)value.Object!;

        private static Value FromSpecial(long special) => new(TypeId.Decimal, new Data64 { Int = special });

        /// <summary>
        /// Special value, or an approximation of a usual one
        /// </summary>
        internal static double ToDouble(Value value)
            => IsFinite(value) ? (double)Get(value) : Number.ToFloat(value.Data.Int);

        public static Value FromInt(Value value)
            => Number.IsFinite(value.Data.Int) ? Value.FromDecimal(value.Data.Int) : FromSpecial(value.Data.Int);

        /// <summary>
        /// A float is rounded to 15 digits, so that 0.1 stays the same
        /// </summary>
        public static Value FromFloat(double value)
        {
            if (double.IsFinite(value))
                try
                {
                    return Value.FromDecimal((decimal)value);
                }
                catch (OverflowException)
                {
                    return FromSpecial(value < 0 ? Number.NegativeInfinity : Number.Infinity);
                }
            return FromSpecial(Number.FromFloat(value));
        }

        /// <summary>
        /// Truncates the value
        /// </summary>
        public static Value ToInt(Value value)
        {
            if (!IsFinite(value))
                return Value.FromInt(value.Data.Int);
            var number = decimal.Truncate(Get(value));
            return Value.FromInt(number >= Number.Infinity ? Number.Infinity : number <= Number.NegativeInfinity ? Number.NegativeInfinity : (long)number);
        }

        public static Value ToFloat(Value value) => Value.FromFloat(ToDouble(value));

        public static Value FromName(string name) => FromSpecial(Number.FromName(name, TypeId.Int).Data.Int);

        public static Value Negate(Value value)
            => IsFinite(value) ? Value.FromDecimal(-Get(value)) : FromSpecial(Number.Negate(value.Data.Int));

        public static Value Add(Value a, Value b) => Apply(a, b, decimal.Add, (a, b) => a + b);
        public static Value Subtract(Value a, Value b) => Apply(a, b, decimal.Subtract, (a, b) => a - b);
        public static Value Multiply(Value a, Value b) => Apply(a, b, decimal.Multiply, (a, b) => a * b);
        public static Value Divide(Value a, Value b) => Apply(a, b, decimal.Divide, (a, b) => a / b);
        public static Value Remainder(Value a, Value b)
            => IsFinite(a) && !IsFinite(b) && b.Data.Int != Number.Undefined ? a : Apply(a, b, decimal.Remainder, (a, b) => a % b);

        /// <summary>
        /// How many times b is entirely in a, so that a = (a div b) * b + a mod b. The remainder is removed before dividing,
        /// as a / b could be rounded to the next integer.
        /// </summary>
        public static Value IntDivide(Value a, Value b)
        {
            var remainder = Remainder(a, b);
            var quotient = IsFinite(a) && IsFinite(b) && IsFinite(remainder) ? Divide(Subtract(a, remainder), b) : Divide(a, b);
            return ToInt(IsFinite(quotient) ? Value.FromDecimal(decimal.Round(Get(quotient))) : quotient);
        }

        public static Value Power(Value number, Value exponent)
        {
            var count = exponent.Data.Int;
            if (!IsFinite(number) || !Number.IsFinite(count))
                return FromFloat(Number.Power(ToDouble(number), Number.ToFloat(count)));
            var result = Value.FromDecimal(1);
            for (var remaining = Math.Abs(count); remaining > 0; remaining >>= 1)
            {
                if ((remaining & 1) != 0)
                    result = Multiply(result, number);
                if (remaining > 1)
                    number = Multiply(number, number);
            }
            return count < 0 ? Divide(Value.FromDecimal(1), result) : result;
        }

        private static Value Apply(Value a, Value b, Func<decimal, decimal, decimal> exact, Func<double, double, double> special)
        {
            if (IsFinite(a) && IsFinite(b))
                try
                {
                    return Value.FromDecimal(exact(Get(a), Get(b)));
                }
                catch (Exception e) when (e is OverflowException or DivideByZeroException)
                {
                    // there is no decimal zero with a sign, contrary to floats
                    var divisor = ToDouble(b);
                    var result = special(ToDouble(a), divisor == 0 ? 0.0 : divisor);
                    return FromSpecial(double.IsNaN(result) ? Number.Undefined : result < 0 ? Number.NegativeInfinity : Number.Infinity);
                }
            // the result is another special value, or 0 when dividing by inf
            return FromFloat(special(ToDouble(a), ToDouble(b)));
        }

        public static bool AreEqual(Value a, Value b)
            => IsFinite(a) && IsFinite(b) ? Get(a) == Get(b) : IsFinite(a) == IsFinite(b) && a.Data.Int == b.Data.Int;

        public static bool IsLess(Value a, Value b)
            => IsFinite(a) && IsFinite(b) ? Get(a) < Get(b) : ToDouble(a) < ToDouble(b);

        public static bool IsLessOrEqual(Value a, Value b) => IsLess(a, b) || AreEqual(a, b);

        /// <summary>
        /// Text without useless zeros, as they do not tell the precision: two equal numbers have the same text
        /// </summary>
        public static string Format(Value value)
            => !IsFinite(value) ? Number.NameOf(ToDouble(value))
                : Get(value) == 0 ? "0" : Get(value).ToString("0." + new string('#', MaxDecimals), CultureInfo.InvariantCulture);

        /// <summary>
        /// Text with the given number of decimals. A half is rounded away from zero, as usual for prices.
        /// </summary>
        public static Value ToText(Value value, Value decimals)
        {
            var count = decimals.Data.Int;
            if (count is < 0 or > MaxDecimalsInText)
                throw new RunException($"The number of decimals must be between 0 and {MaxDecimalsInText} but it is {decimals}.");
            if (value.TypeId != TypeId.Float ? !IsFinite(value) : !double.IsFinite(value.Data.Float))
                return Value.FromString(value.ToString());
            var text = value.TypeId != TypeId.Float ? Get(value).ToString("F" + count, CultureInfo.InvariantCulture)
                : FloatToText(value.Data.Float, (int)count);
            return Value.FromString(text.StartsWith('-') && text.All(c => c is '-' or '0' or '.') ? text[1..] : text);
        }

        /// <summary>
        /// The format "F" of .NET rounds a half to the nearest even digit, so the exact value of the float is used here
        /// </summary>
        private static string FloatToText(double number, int count)
        {
            var bits = BitConverter.DoubleToInt64Bits(number);
            var exponent = (int)(bits >> 52 & 0x7FF);
            BigInteger digits = bits & 0xFFFFFFFFFFFFF | (exponent == 0 ? 0 : 1L << 52);
            digits *= BigInteger.Pow(10, count);
            var shift = Math.Max(exponent, 1) - 1075;
            digits = shift >= 0 ? digits << shift : digits + (BigInteger.One << -shift - 1) >> -shift;
            var text = digits.ToString(CultureInfo.InvariantCulture).PadLeft(count + 1, '0');
            return (number < 0 ? "-" : "") + text[..^count] + (count > 0 ? "." + text[^count..] : "");
        }

        public static Value Round(Value value, Value decimals)
        {
            var count = decimals.Data.Int;
            if (count is < 0 or > MaxDecimals)
                throw new RunException($"The number of decimals must be between 0 and {MaxDecimals} but it is {decimals}.");
            return IsFinite(value) ? Value.FromDecimal(decimal.Round(Get(value), (int)count, MidpointRounding.AwayFromZero)) : value;
        }

        /// <summary>
        /// Rounds to the number that is written with these decimals, as multiplying by a power of 10 would not be exact
        /// </summary>
        public static Value RoundFloat(Value value, Value decimals)
        {
            var text = StringTypeDef.GetValue(ToText(value, decimals));
            return double.IsFinite(value.Data.Float)
                ? Value.FromFloat(double.Parse(text, CultureInfo.InvariantCulture)) : value;
        }

        public static Value? Parse(Value text)
            => TryParse(StringTypeDef.GetValue(text).Trim(), out var number) ? Value.FromDecimal(number) : null;

        private static bool TryParse(string text, out decimal number)
            => decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint 
                | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out number);

        /// <summary>
        /// Number written in a program, or null if it cannot be exactly a decimal
        /// </summary>
        public static Value? FromLiteral(string text)
        {
            if (!TryParse(text, out var number))
                return null;
            var parts = text.ToLowerInvariant().Split('e');
            var digits = parts[0].Split('.');
            var written = BigInteger.Parse(string.Concat(digits), CultureInfo.InvariantCulture);
            var scale = (digits.Length > 1 ? digits[1].Length : 0) - (parts.Length > 1 ? BigInteger.Parse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0);
            if (written.IsZero || number == 0)
                return written.IsZero ? Value.FromDecimal(0) : null;
            // as there was no overflow and the number is not 0, these powers are limited
            var numberScale = number.Scale;
            var stored = Unscaled(number);
            var isExact = scale >= numberScale ? written == stored * BigInteger.Pow(10, (int)(scale - numberScale))
                : written * BigInteger.Pow(10, (int)(numberScale - scale)) == stored;
            return isExact ? Value.FromDecimal(number) : null;
        }

        private static BigInteger Unscaled(decimal number)
        {
            var bits = decimal.GetBits(number);
            var value = ((BigInteger)(uint)bits[2] << 64) + ((BigInteger)(uint)bits[1] << 32) + (uint)bits[0];
            return number < 0 ? -value : value;
        }
    }
}
