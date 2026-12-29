namespace Append.Types
{
    /// <summary>
    /// Type of the percentages, like 20%
    /// </summary>
    public class PercentTypeDef() : TypeDef("percent", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => PercentNumber.FromLiteral(text.TrimEnd('%')) ?? throw new Exception("Percentage expected");

        public override string ToLiteral(Value value) => PercentNumber.Format(value);
    }

    /// <summary>
    /// Calculations on percentages. The number is the one that is written, so 12.5 for 12.5%, and it is stored like a decimal.
    /// </summary>
    internal static class PercentNumber
    {
        private static readonly Value _hundred = Value.FromDecimal(100);

        /// <summary>
        /// Percentage with this number before the sign
        /// </summary>
        public static Value FromDecimal(Value number) => new(TypeId.Percent, number.Data, number.Object);

        public static Value? FromLiteral(string number) 
            => DecimalNumber.FromLiteral(number) is Value value ? FromDecimal(value) : null;

        /// <summary>
        /// 0.2 is 20%
        /// </summary>
        public static Value FromRatio(Value number) => FromDecimal(DecimalNumber.Multiply(number, _hundred));

        /// <summary>
        /// 20% is 0.2
        /// </summary>
        public static Value ToRatio(Value percent) => DecimalNumber.Divide(percent, _hundred);

        public static double ToFloat(Value percent) => DecimalNumber.ToDouble(percent) / 100;

        public static Value Add(Value a, Value b) => FromDecimal(DecimalNumber.Add(a, b));
        public static Value Subtract(Value a, Value b) => FromDecimal(DecimalNumber.Subtract(a, b));

        /// <summary>
        /// Percentage of a decimal. Dividing at the end gives the most exact result.
        /// </summary>
        public static Value Of(Value number, Value percent)
        {
            var multiplied = DecimalNumber.Multiply(number, percent);
            return DecimalNumber.IsFinite(multiplied) ? DecimalNumber.Divide(multiplied, _hundred)
                : DecimalNumber.Multiply(number, ToRatio(percent));
        }

        public static double Of(double number, Value percent)
        {
            var result = number * DecimalNumber.ToDouble(percent) / 100;
            return double.IsFinite(result) ? result : number * ToFloat(percent);
        }

        /// <summary>
        /// Decimal of which this is the percentage: 60 is 120% of 50
        /// </summary>
        public static Value WholeOf(Value number, Value percent)
        {
            var multiplied = DecimalNumber.Multiply(number, _hundred);
            return DecimalNumber.IsFinite(multiplied) ? DecimalNumber.Divide(multiplied, percent)
                : DecimalNumber.Divide(number, ToRatio(percent));
        }

        public static string Format(Value percent) => AddSign(percent, DecimalNumber.Format(percent));

        public static Value ToText(Value percent, Value decimals)
            => Value.FromString(AddSign(percent, StringTypeDef.GetValue(DecimalNumber.ToText(
                DecimalNumber.IsFinite(percent) ? percent : new Value(TypeId.Decimal, percent.Data, null), decimals))));

        // #inf and #undef are not percentages
        private static string AddSign(Value percent, string number) => DecimalNumber.IsFinite(percent) ? number + "%" : number;
    }
}
