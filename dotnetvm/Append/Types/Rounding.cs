using System.Globalization;
using System.Numerics;

namespace Append.Types
{
    /// <summary>
    /// Rounds numbers from their exact value. Without mode, a half is rounded away from zero, as usual for prices.
    /// </summary>
    internal static class Rounding
    {
        public const string Name = "round";
        public static readonly string[] Modes = ["up", "down", "halfUp", "halfDown", "halfEven"];

        private const int MaxFloatDecimals = 1000;
        private const int MaxDecimals = 28;

        /// <summary>
        /// Arguments are the number, then the decimals or the mode or both. Without decimals, the result is an integer
        /// for a float or a decimal. A percentage or an angle keeps its unit.
        /// </summary>
        public static Value Round(Value[] arguments, TypeId result)
        {
            var value = arguments[0];
            var mode = arguments[^1].Object is TagValue tag ? tag.Tag.Name : null;
            var decimals = 0;
            if (arguments.Length > 1 && arguments[1].TypeId == TypeId.Int)
                decimals = CheckDecimals(arguments[1], value.TypeId == TypeId.Float ? MaxFloatDecimals : MaxDecimals);

            if (value.TypeId == TypeId.Float)
            {
                var number = value.Data.Float;
                if (!double.IsFinite(number))
                    return result == TypeId.Int ? Value.FromInt(Number.FromFloat(number)) : value;
                var digits = Digits(number, decimals, mode);
                return result == TypeId.Int ? ToInt(digits)
                    : Value.FromFloat(double.Parse($"{digits}E-{decimals}", CultureInfo.InvariantCulture));
            }

            if (value.Object is not decimal exact)
                return new(result, value.Data);
            if (result == TypeId.Int)
                return ToInt(Digits(exact, 0, mode));
            return new(result, value.Data, exact.Scale <= decimals ? exact : ToDecimal(Digits(exact, decimals, mode), decimals));
        }

        private static int CheckDecimals(Value decimals, int max)
            => decimals.Data.Int is var count && count >= 0 && count <= max ? (int)count
                : throw new RunException($"The number of decimals must be between 0 and {max} but it is {decimals}.");

        /// <summary>
        /// Text of a finite number. The format "F" of .NET rounds a half to the nearest even digit, contrary to this one.
        /// </summary>
        public static string ToText(double number, int decimals)
        {
            var digits = Digits(number, decimals, null);
            var text = BigInteger.Abs(digits).ToString(CultureInfo.InvariantCulture).PadLeft(decimals + 1, '0');
            return (digits.Sign < 0 ? "-" : "") + text[..^decimals] + (decimals > 0 ? "." + text[^decimals..] : "");
        }

        /// <summary>
        /// Rounded number, multiplied by a power of 10 to be an integer
        /// </summary>
        private static BigInteger Digits(double number, int decimals, string? mode)
        {
            var bits = BitConverter.DoubleToInt64Bits(number);
            var exponent = (int)(bits >> 52 & 0x7FF);
            BigInteger digits = bits & 0xFFFFFFFFFFFFF | (exponent == 0 ? 0 : 1L << 52);
            digits *= BigInteger.Pow(10, decimals) * (number < 0 ? -1 : 1);
            var shift = Math.Max(exponent, 1) - 1075;
            return shift >= 0 ? digits << shift : Divide(digits, BigInteger.One << -shift, mode);
        }

        private static BigInteger Digits(decimal number, int decimals, string? mode)
        {
            var bits = decimal.GetBits(number);
            var digits = ((BigInteger)(uint)bits[2] << 64 | (BigInteger)(uint)bits[1] << 32 | (uint)bits[0]) * (number < 0 ? -1 : 1);
            return Divide(digits * BigInteger.Pow(10, decimals), BigInteger.Pow(10, number.Scale), mode);
        }

        private static BigInteger Divide(BigInteger number, BigInteger divisor, string? mode)
        {
            var quotient = BigInteger.DivRem(number, divisor, out var rest);
            if (rest.IsZero)
                return quotient;
            var half = (BigInteger.Abs(rest) * 2).CompareTo(divisor);
            var isPositive = number.Sign > 0;
            var awayFromZero = mode switch
            {
                "up" => isPositive,
                "down" => !isPositive,
                "halfUp" => half > 0 || half == 0 && isPositive,
                "halfDown" => half > 0 || half == 0 && !isPositive,
                "halfEven" => half > 0 || half == 0 && !quotient.IsEven,
                _ => half >= 0
            };
            return awayFromZero ? quotient + number.Sign : quotient;
        }

        private static Value ToInt(BigInteger number)
            => Value.FromInt(number >= Number.Infinity ? Number.Infinity 
                : number <= Number.NegativeInfinity ? Number.NegativeInfinity : (long)number);

        private static decimal ToDecimal(BigInteger digits, int decimals)
        {
            var bits = decimal.GetBits((decimal)BigInteger.Abs(digits));
            return new decimal(bits[0], bits[1], bits[2], digits.Sign < 0, (byte)decimals);
        }
    }
}
