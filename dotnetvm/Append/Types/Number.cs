namespace Append.Types
{
    /// <summary>
    /// Calculations on integers. As with floats, there are special values: #inf when the result is too large, 
    /// and #undef when there is none, like 0 / 0.
    /// </summary>
    internal static class Number
    {
        public const string InfinityName = "#inf";
        public const string UndefinedName = "#undef";

        // in this order, so that numbers that are not #undef can be directly compared
        public const long Undefined = long.MinValue;
        public const long NegativeInfinity = long.MinValue + 1;
        public const long Infinity = long.MaxValue;

        public static bool IsFinite(long value) => value > NegativeInfinity && value < Infinity;

        /// <summary>
        /// Whether the value is an int or a float that is #undef
        /// </summary>
        public static bool IsUndefined(Value value)
            => value.TypeId is TypeId.Int or TypeId.Decimal or TypeId.Percent or TypeId.Angle && value.Data.Int == Undefined
                || value.TypeId == TypeId.Float && double.IsNaN(value.Data.Float);

        public static long Add(long a, long b)
        {
            if (IsFinite(a) && IsFinite(b))
            {
                var sum = unchecked(a + b);
                // both have the same sign, contrary to the sum
                return ((a ^ sum) & (b ^ sum)) < 0 ? InfinityLike(a) : Limit(sum);
            }
            if (a == Undefined || b == Undefined || !IsFinite(a) && !IsFinite(b) && a != b)
                return Undefined;
            return IsFinite(a) ? b : a;
        }

        public static long Negate(long a) => a == Undefined ? a : -a;

        public static long Subtract(long a, long b) => Add(a, Negate(b));

        public static long Multiply(long a, long b)
        {
            if (IsFinite(a) && IsFinite(b))
            {
                var high = Math.BigMul(a, b, out var low);
                return high == low >> 63 ? Limit(low) : InfinityLike(a ^ b);
            }
            return a == Undefined || b == Undefined || a == 0 || b == 0 ? Undefined : InfinityLike(a ^ b);
        }

        public static long Divide(long a, long b)
        {
            if (a == Undefined || b == Undefined)
                return Undefined;
            if (b == 0)
                return a == 0 ? Undefined : InfinityLike(a);
            if (IsFinite(a))
                return IsFinite(b) ? a / b : 0;
            return IsFinite(b) ? InfinityLike(a ^ b) : Undefined;
        }

        /// <summary>
        /// How many times b is entirely in a. The remainder is removed before dividing, as a / b could be rounded 
        /// to the next integer: 1 / 0.1 is 10.0, but the float 0.1 is a bit more than a tenth so it is only 9 times in 1.
        /// </summary>
        public static long IntDivide(double a, double b)
            => FromFloat(double.IsFinite(a) && double.IsFinite(b) && b != 0 ? Math.Round((a - a % b) / b) : a / b + 0.0);

        public static long Remainder(long a, long b)
        {
            if (!IsFinite(a) || b is Undefined or 0)
                return Undefined;
            return IsFinite(b) ? a % b : a;
        }

        /// <summary>
        /// The result is #undef when it is not an integer, which can happen with a negative exponent
        /// </summary>
        public static long Power(long a, long b)
        {
            if (!IsFinite(a) || !IsFinite(b) || b < 0)
            {
                var power = Power(ToFloat(a), ToFloat(b));
                return double.IsFinite(power) && (power != Math.Truncate(power) || power == 0 && IsFinite(a) && IsFinite(b)) ? Undefined : FromFloat(power);
            }
            long result = 1;
            while (true)
            {
                if ((b & 1) != 0)
                    result = Multiply(result, a);
                b >>= 1;
                if (b == 0)
                    return result;
                a = Multiply(a, a);
            }
        }

        /// <summary>
        /// The least of two numbers of the same type, or #undef if one of them is
        /// </summary>
        /// <param name="isMax">To have the greatest one instead</param>
        public static Value Choose(Value a, Value b, bool isMax)
        {
            if (IsUndefined(a) || IsUndefined(b))
                return IsUndefined(a) ? a : b;
            var isLess = a.TypeId switch
            {
                TypeId.Int => IsLess(a.Data.Int, b.Data.Int),
                TypeId.Float => a.Data.Float < b.Data.Float,
                _ => DecimalNumber.IsLess(a, b)
            };
            return isLess != isMax ? a : b;
        }

        // contrary to .NET, #undef is always kept
        public static double Power(double a, double b) 
            => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : a == 0 && b < 0 ? double.PositiveInfinity : Math.Pow(a, b) + 0.0;

        public static bool AreEqual(double a, double b) => a == b || double.IsNaN(a) && double.IsNaN(b);

        // #undef is not less or greater than anything
        public static bool IsLess(long a, long b) => a < b && a != Undefined;
        public static bool IsLessOrEqual(long a, long b) => a == b || IsLess(a, b);
        public static bool IsLessOrEqual(double a, double b) => a < b || AreEqual(a, b);

        /// <summary>
        /// Truncates the value
        /// </summary>
        public static long FromFloat(double value)
        {
            if (double.IsNaN(value))
                return Undefined;
            else if (value <= long.MinValue)
                return NegativeInfinity;
            else if (value >= long.MaxValue)
                return Infinity;
            else
                return (long)value;
        }

        public static double ToFloat(long value)
            => value switch
            {
                Undefined => double.NaN,
                NegativeInfinity => double.NegativeInfinity,
                Infinity => double.PositiveInfinity,
                _ => value
            };

        /// <summary>
        /// Special value of the given type: "#inf", "-#inf" or "#undef"
        /// </summary>
        public static Value FromName(string name, TypeId type)
        {
            var value = name == UndefinedName ? Undefined : name == InfinityName ? Infinity : NegativeInfinity;
            return type == TypeId.Decimal ? DecimalNumber.FromName(name) : type == TypeId.Float ? Value.FromFloat(ToFloat(value)) : Value.FromInt(value);
        }

        /// <summary>
        /// Name of a special value
        /// </summary>
        public static string NameOf(double value)
            => double.IsNaN(value) ? UndefinedName : value > 0 ? InfinityName : "-" + InfinityName;

        /// <summary>
        /// Integers that are used to represent special values are too large to be usual ones
        /// </summary>
        private static long Limit(long value) => value == Undefined ? NegativeInfinity : value;

        private static long InfinityLike(long sign) => sign < 0 ? NegativeInfinity : Infinity;
    }
}
