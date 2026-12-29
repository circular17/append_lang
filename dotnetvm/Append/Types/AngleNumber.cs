namespace Append.Types
{
    /// <summary>
    /// Type of the angles, like 90°
    /// </summary>
    public class AngleTypeDef() : TypeDef("angle", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => AngleNumber.FromLiteral(text.TrimEnd('°')) ?? throw new Exception("Angle expected");

        public override string ToLiteral(Value value) => AngleNumber.Format(value);
    }

    /// <summary>
    /// Calculations on angles. The number is in degrees and it is stored like a decimal, so that adding 0.1° is exact.
    /// </summary>
    internal static class AngleNumber
    {
        /// <summary>
        /// Decimals to try when looking for a simple angle
        /// </summary>
        private const int MaxSimpleDecimals = 10;

        /// <summary>
        /// Angle with this number of degrees
        /// </summary>
        public static Value FromDecimal(Value degrees) => new(TypeId.Angle, degrees.Data, degrees.Object);

        public static Value? FromLiteral(string number)
            => DecimalNumber.FromLiteral(number) is Value value ? FromDecimal(value) : null;

        public static Value FromRadians(double radians) => FromDegrees(double.RadiansToDegrees(radians));

        /// <summary>
        /// The conversion to a decimal keeps 15 digits, so the last ones that are not exact are removed
        /// </summary>
        private static Value FromDegrees(double degrees) => FromDecimal(DecimalNumber.FromFloat(degrees));

        public static Value ToRadians(Value angle) => Value.FromFloat(double.DegreesToRadians(DecimalNumber.ToDouble(angle)));

        public static Value Add(Value a, Value b) => FromDecimal(DecimalNumber.Add(a, b));
        public static Value Subtract(Value a, Value b) => FromDecimal(DecimalNumber.Subtract(a, b));
        public static Value Remainder(Value a, Value b) => FromDecimal(DecimalNumber.Remainder(a, b));

        /// <param name="number">int, float, decimal or percent</param>
        public static Value Multiply(Value angle, Value number) => FromDecimal(DecimalNumber.Multiply(angle, ToDecimal(number)));

        /// <param name="number">int, float, decimal or percent</param>
        public static Value Divide(Value angle, Value number) => FromDecimal(DecimalNumber.Divide(angle, ToDecimal(number)));

        private static Value ToDecimal(Value number)
            => number.TypeId switch
            {
                TypeId.Int => DecimalNumber.FromInt(number),
                TypeId.Float => DecimalNumber.FromFloat(number.Data.Float),
                TypeId.Percent => PercentNumber.ToRatio(number),
                _ => number
            };

        public static Value Sin(Value angle) => Value.FromFloat(angle.Object is decimal degrees ? Sin(degrees) : double.NaN);
        public static Value Cos(Value angle) => Value.FromFloat(angle.Object is decimal degrees ? Cos(degrees) : double.NaN);

        public static Value Tan(Value angle)
        {
            if (angle.Object is not decimal degrees)
                return Value.FromFloat(double.NaN);
            var (sin, cos) = (Sin(degrees), Cos(degrees));
            return Value.FromFloat(sin / cos + 0.0); // without negative zero
        }

        private static double Cos(decimal degrees) => Sin(degrees % 360 + 90);

        /// <summary>
        /// Goes back to an angle between 0° and 90°, which is exact with a decimal. The results are thus the same 
        /// on each side, and exact when a float can be.
        /// </summary>
        private static double Sin(decimal degrees)
        {
            degrees %= 360;
            if (degrees < 0)
                degrees += 360;
            if (degrees >= 180)
                return 0.0 - Sin(degrees - 180);
            if (degrees > 90)
                degrees = 180 - degrees;
            return degrees switch
            {
                30 => 0.5,
                45 => Math.Sqrt(0.5), // the square roots are the nearest floats
                60 => Math.Sqrt(0.75),
                < 45 => Math.Sin(double.DegreesToRadians((double)degrees)),
                _ => Math.Cos(double.DegreesToRadians((double)(90 - degrees)))
            };
        }

        public static Value Asin(Value sine) => Simplify(Math.Asin(sine.Data.Float), sine.Data.Float, Sin);
        public static Value Acos(Value cosine) => Simplify(Math.Acos(cosine.Data.Float), cosine.Data.Float, Cos);
        public static Value Atan(Value tangent) => FromRadians(Math.Atan(tangent.Data.Float));

        /// <summary>
        /// Several angles can have the same sine once it is rounded to a float, especially near 90°. The one with 
        /// the fewest decimals is as exact as the others, so that the angle that gave the sine is found again.
        /// </summary>
        private static Value Simplify(double radians, double wanted, Func<decimal, double> function)
        {
            var angle = FromRadians(radians);
            if (angle.Object is decimal degrees)
                for (int decimals = 0; decimals <= MaxSimpleDecimals; decimals++)
                {
                    var simple = decimal.Round(degrees, decimals);
                    if (function(simple) == wanted)
                        return FromDecimal(Value.FromDecimal(simple));
                }
            return angle;
        }

        /// <summary>
        /// Angle from the direction of x to the one of the point, or #undef for (0, 0) which has no direction
        /// </summary>
        public static Value Direction(double x, double y)
            => FromRadians(x == 0 && y == 0 ? double.NaN : Math.Atan2(y + 0.0, x + 0.0));

        public static string Format(Value angle) => AddSign(angle, DecimalNumber.Format(angle));

        public static Value ToText(Value angle, Value decimals)
            => Value.FromString(AddSign(angle, StringTypeDef.GetValue(DecimalNumber.ToText(
                DecimalNumber.IsFinite(angle) ? angle : new Value(TypeId.Decimal, angle.Data, null), decimals))));

        private static string AddSign(Value angle, string number) => DecimalNumber.IsFinite(angle) ? number + "°" : number;
    }
}
