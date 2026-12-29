using Append.Types;

namespace Append.AST
{
    public record BinaryIntrinsic(string Name, TypeId LeftType, TypeId RightType,
        Func<Value, Value, Value> Apply, TypeId ResultType)
    {
        public static readonly BinaryIntrinsic[] BinaryIntrinsics =
            [
                new BinaryIntrinsic("+", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Add(l.Data.Int, r.Data.Int)), TypeId.Int),
                new BinaryIntrinsic("-", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Subtract(l.Data.Int, r.Data.Int)), TypeId.Int),
                new BinaryIntrinsic("*", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Multiply(l.Data.Int, r.Data.Int)), TypeId.Int),
                // the result has decimals, so that 1 / 2 is not silently 0. Adding 0 avoids "-0.0", as an int has no negative zero.
                new BinaryIntrinsic("/", TypeId.Int, TypeId.Int, (l, r) => Value.FromFloat(Number.ToFloat(l.Data.Int) / Number.ToFloat(r.Data.Int) + 0.0), TypeId.Float),
                new BinaryIntrinsic("div", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Divide(l.Data.Int, r.Data.Int)), TypeId.Int),
                new BinaryIntrinsic("mod", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Remainder(l.Data.Int, r.Data.Int)), TypeId.Int),
                
                new BinaryIntrinsic("<", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(Number.IsLess(l.Data.Int, r.Data.Int)), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(Number.IsLessOrEqual(l.Data.Int, r.Data.Int)), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(l.Data.Int == r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(l.Data.Int != r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(Number.IsLessOrEqual(r.Data.Int, l.Data.Int)), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Int, TypeId.Int, (l, r) => Value.FromBool(Number.IsLess(r.Data.Int, l.Data.Int)), TypeId.Bool),

                new BinaryIntrinsic("+", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(l.Data.Float + r.Data.Float), TypeId.Float),
                new BinaryIntrinsic("-", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(l.Data.Float - r.Data.Float), TypeId.Float),
                new BinaryIntrinsic("*", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(l.Data.Float * r.Data.Float), TypeId.Float),
                new BinaryIntrinsic("/", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(l.Data.Float / r.Data.Float), TypeId.Float),
                new BinaryIntrinsic("div", TypeId.Float, TypeId.Float, (l, r) => Value.FromInt(Number.IntDivide(l.Data.Float, r.Data.Float)), TypeId.Int),
                new BinaryIntrinsic("mod", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(l.Data.Float % r.Data.Float), TypeId.Float),

                new BinaryIntrinsic("<", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(l.Data.Float < r.Data.Float), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(Number.IsLessOrEqual(l.Data.Float, r.Data.Float)), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(Number.AreEqual(l.Data.Float, r.Data.Float)), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(!Number.AreEqual(l.Data.Float, r.Data.Float)), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(Number.IsLessOrEqual(r.Data.Float, l.Data.Float)), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Float, TypeId.Float, (l, r) => Value.FromBool(l.Data.Float > r.Data.Float), TypeId.Bool),

                new BinaryIntrinsic("+", TypeId.Decimal, TypeId.Decimal, DecimalNumber.Add, TypeId.Decimal),
                new BinaryIntrinsic("-", TypeId.Decimal, TypeId.Decimal, DecimalNumber.Subtract, TypeId.Decimal),
                new BinaryIntrinsic("*", TypeId.Decimal, TypeId.Decimal, DecimalNumber.Multiply, TypeId.Decimal),
                new BinaryIntrinsic("/", TypeId.Decimal, TypeId.Decimal, DecimalNumber.Divide, TypeId.Decimal),
                new BinaryIntrinsic("div", TypeId.Decimal, TypeId.Decimal, DecimalNumber.IntDivide, TypeId.Int),
                new BinaryIntrinsic("mod", TypeId.Decimal, TypeId.Decimal, DecimalNumber.Remainder, TypeId.Decimal),

                new BinaryIntrinsic("<", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(DecimalNumber.IsLess(l, r)), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(!DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(r, l)), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Decimal, TypeId.Decimal, (l, r) => Value.FromBool(DecimalNumber.IsLess(r, l)), TypeId.Bool),

                new BinaryIntrinsic("decimals", TypeId.Decimal, TypeId.Int, DecimalNumber.ToText, TypeId.String),
                new BinaryIntrinsic("decimals", TypeId.Float, TypeId.Int, DecimalNumber.ToText, TypeId.String),
                new BinaryIntrinsic("round", TypeId.Decimal, TypeId.Int, DecimalNumber.Round, TypeId.Decimal),
                new BinaryIntrinsic("string", TypeId.Decimal, TypeId.String, CultureFormat.ToText, TypeId.String),

                new BinaryIntrinsic("+", TypeId.Percent, TypeId.Percent, PercentNumber.Add, TypeId.Percent),
                new BinaryIntrinsic("-", TypeId.Percent, TypeId.Percent, PercentNumber.Subtract, TypeId.Percent),
                new BinaryIntrinsic("*", TypeId.Percent, TypeId.Percent, (l, r) => PercentNumber.FromDecimal(PercentNumber.Of(l, r)), TypeId.Percent),
                new BinaryIntrinsic("/", TypeId.Percent, TypeId.Percent, DecimalNumber.Divide, TypeId.Decimal),
                // with an int, the result is exact. It is a float only if one is given.
                new BinaryIntrinsic("*", TypeId.Decimal, TypeId.Percent, (l, r) => PercentNumber.Of(l, r), TypeId.Decimal),
                new BinaryIntrinsic("*", TypeId.Percent, TypeId.Decimal, (l, r) => PercentNumber.Of(r, l), TypeId.Decimal),
                new BinaryIntrinsic("/", TypeId.Decimal, TypeId.Percent, (l, r) => PercentNumber.WholeOf(l, r), TypeId.Decimal),
                new BinaryIntrinsic("/", TypeId.Percent, TypeId.Decimal, (l, r) => PercentNumber.FromDecimal(DecimalNumber.Divide(l, r)), TypeId.Percent),
                new BinaryIntrinsic("*", TypeId.Int, TypeId.Percent, (l, r) => PercentNumber.Of(DecimalNumber.FromInt(l), r), TypeId.Decimal),
                new BinaryIntrinsic("*", TypeId.Percent, TypeId.Int, (l, r) => PercentNumber.Of(DecimalNumber.FromInt(r), l), TypeId.Decimal),
                new BinaryIntrinsic("/", TypeId.Int, TypeId.Percent, (l, r) => PercentNumber.WholeOf(DecimalNumber.FromInt(l), r), TypeId.Decimal),
                new BinaryIntrinsic("/", TypeId.Percent, TypeId.Int, (l, r) => PercentNumber.FromDecimal(DecimalNumber.Divide(l, DecimalNumber.FromInt(r))), TypeId.Percent),
                new BinaryIntrinsic("*", TypeId.Float, TypeId.Percent, (l, r) => Value.FromFloat(PercentNumber.Of(l.Data.Float, r)), TypeId.Float),
                new BinaryIntrinsic("*", TypeId.Percent, TypeId.Float, (l, r) => Value.FromFloat(PercentNumber.Of(r.Data.Float, l)), TypeId.Float),
                new BinaryIntrinsic("/", TypeId.Float, TypeId.Percent, (l, r) => Value.FromFloat(l.Data.Float / PercentNumber.ToFloat(r)), TypeId.Float),
                new BinaryIntrinsic("/", TypeId.Percent, TypeId.Float, (l, r) => PercentNumber.FromDecimal(DecimalNumber.Divide(l, DecimalNumber.FromFloat(r.Data.Float))), TypeId.Percent),
                new BinaryIntrinsic("<", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(DecimalNumber.IsLess(l, r)), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(!DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(r, l)), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Percent, TypeId.Percent, (l, r) => Value.FromBool(DecimalNumber.IsLess(r, l)), TypeId.Bool),
                new BinaryIntrinsic("decimals", TypeId.Percent, TypeId.Int, PercentNumber.ToText, TypeId.String),
                new BinaryIntrinsic("round", TypeId.Percent, TypeId.Int, (l, r) => PercentNumber.FromDecimal(DecimalNumber.Round(l, r)), TypeId.Percent),
                new BinaryIntrinsic("string", TypeId.Percent, TypeId.String, CultureFormat.ToText, TypeId.String),

                new BinaryIntrinsic("+", TypeId.Angle, TypeId.Angle, AngleNumber.Add, TypeId.Angle),
                new BinaryIntrinsic("-", TypeId.Angle, TypeId.Angle, AngleNumber.Subtract, TypeId.Angle),
                new BinaryIntrinsic("mod", TypeId.Angle, TypeId.Angle, AngleNumber.Remainder, TypeId.Angle),
                new BinaryIntrinsic("/", TypeId.Angle, TypeId.Angle, DecimalNumber.Divide, TypeId.Decimal),
                new BinaryIntrinsic("div", TypeId.Angle, TypeId.Angle, DecimalNumber.IntDivide, TypeId.Int),
                new BinaryIntrinsic("*", TypeId.Angle, TypeId.Int, AngleNumber.Multiply, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Int, TypeId.Angle, (l, r) => AngleNumber.Multiply(r, l), TypeId.Angle),
                new BinaryIntrinsic("/", TypeId.Angle, TypeId.Int, AngleNumber.Divide, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Angle, TypeId.Float, AngleNumber.Multiply, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Float, TypeId.Angle, (l, r) => AngleNumber.Multiply(r, l), TypeId.Angle),
                new BinaryIntrinsic("/", TypeId.Angle, TypeId.Float, AngleNumber.Divide, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Angle, TypeId.Decimal, AngleNumber.Multiply, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Decimal, TypeId.Angle, (l, r) => AngleNumber.Multiply(r, l), TypeId.Angle),
                new BinaryIntrinsic("/", TypeId.Angle, TypeId.Decimal, AngleNumber.Divide, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Angle, TypeId.Percent, AngleNumber.Multiply, TypeId.Angle),
                new BinaryIntrinsic("*", TypeId.Percent, TypeId.Angle, (l, r) => AngleNumber.Multiply(r, l), TypeId.Angle),
                new BinaryIntrinsic("<", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(DecimalNumber.IsLess(l, r)), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(!DecimalNumber.AreEqual(l, r)), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(DecimalNumber.IsLessOrEqual(r, l)), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Angle, TypeId.Angle, (l, r) => Value.FromBool(DecimalNumber.IsLess(r, l)), TypeId.Bool),
                new BinaryIntrinsic("decimals", TypeId.Angle, TypeId.Int, AngleNumber.ToText, TypeId.String),
                new BinaryIntrinsic("round", TypeId.Angle, TypeId.Int, (l, r) => AngleNumber.FromDecimal(DecimalNumber.Round(l, r)), TypeId.Angle),
                new BinaryIntrinsic("string", TypeId.Angle, TypeId.String, CultureFormat.ToText, TypeId.String),

                new BinaryIntrinsic("min", TypeId.Int, TypeId.Int, (l, r) => Number.Choose(l, r, isMax: false), TypeId.Int),
                new BinaryIntrinsic("max", TypeId.Int, TypeId.Int, (l, r) => Number.Choose(l, r, isMax: true), TypeId.Int),
                new BinaryIntrinsic("min", TypeId.Float, TypeId.Float, (l, r) => Number.Choose(l, r, isMax: false), TypeId.Float),
                new BinaryIntrinsic("max", TypeId.Float, TypeId.Float, (l, r) => Number.Choose(l, r, isMax: true), TypeId.Float),
                new BinaryIntrinsic("min", TypeId.Decimal, TypeId.Decimal, (l, r) => Number.Choose(l, r, isMax: false), TypeId.Decimal),
                new BinaryIntrinsic("max", TypeId.Decimal, TypeId.Decimal, (l, r) => Number.Choose(l, r, isMax: true), TypeId.Decimal),
                new BinaryIntrinsic("min", TypeId.Percent, TypeId.Percent, (l, r) => Number.Choose(l, r, isMax: false), TypeId.Percent),
                new BinaryIntrinsic("max", TypeId.Percent, TypeId.Percent, (l, r) => Number.Choose(l, r, isMax: true), TypeId.Percent),
                new BinaryIntrinsic("min", TypeId.Angle, TypeId.Angle, (l, r) => Number.Choose(l, r, isMax: false), TypeId.Angle),
                new BinaryIntrinsic("max", TypeId.Angle, TypeId.Angle, (l, r) => Number.Choose(l, r, isMax: true), TypeId.Angle),

                new BinaryIntrinsic("^", TypeId.Int, TypeId.Int, (l, r) => Value.FromInt(Number.Power(l.Data.Int, r.Data.Int)), TypeId.Int),
                new BinaryIntrinsic("^", TypeId.Float, TypeId.Float, (l, r) => Value.FromFloat(Number.Power(l.Data.Float, r.Data.Float)), TypeId.Float),
                new BinaryIntrinsic("^", TypeId.Float, TypeId.Int, (l, r) => Value.FromFloat(Number.Power(l.Data.Float, Number.ToFloat(r.Data.Int))), TypeId.Float),
                new BinaryIntrinsic("^", TypeId.Decimal, TypeId.Int, DecimalNumber.Power, TypeId.Decimal),

                new BinaryIntrinsic("++", TypeId.String, TypeId.String, 
                    (l, r) => Value.FromString(StringTypeDef.GetValue(l) + StringTypeDef.GetValue(r)), TypeId.String),
                new BinaryIntrinsic("++", TypeId.String, TypeId.Codepoint, 
                    (l, r) => Value.FromString(StringTypeDef.GetValue(l) + r.ToString()), TypeId.String),
                new BinaryIntrinsic("++", TypeId.Codepoint, TypeId.String, 
                    (l, r) => Value.FromString(l.ToString() + StringTypeDef.GetValue(r)), TypeId.String),
                new BinaryIntrinsic("has", TypeId.String, TypeId.String, TextFunctions.Has, TypeId.Bool),
                new BinaryIntrinsic("has", TypeId.String, TypeId.Codepoint, TextFunctions.Has, TypeId.Bool),
                new BinaryIntrinsic("string", TypeId.Int, TypeId.String, CultureFormat.ToText, TypeId.String),
                new BinaryIntrinsic("string", TypeId.Float, TypeId.String, CultureFormat.ToText, TypeId.String),
                new BinaryIntrinsic("repeat", TypeId.String, TypeId.Int, TextFunctions.Repeat, TypeId.String),
                new BinaryIntrinsic("left", TypeId.String, TypeId.Int, TextFunctions.AlignLeft, TypeId.String),
                new BinaryIntrinsic("right", TypeId.String, TypeId.Int, TextFunctions.AlignRight, TypeId.String),
                new BinaryIntrinsic("take", TypeId.String, TypeId.Int, TextFunctions.Take, TypeId.String),
                new BinaryIntrinsic("skip", TypeId.String, TypeId.Int, TextFunctions.Skip, TypeId.String),
                new BinaryIntrinsic("takeLast", TypeId.String, TypeId.Int, TextFunctions.TakeLast, TypeId.String),
                new BinaryIntrinsic("skipLast", TypeId.String, TypeId.Int, TextFunctions.SkipLast, TypeId.String),

                new BinaryIntrinsic("=", TypeId.Bool, TypeId.Bool, (l, r) => Value.FromBool(l.Data.Bool == r.Data.Bool), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Bool, TypeId.Bool, (l, r) => Value.FromBool(l.Data.Bool != r.Data.Bool), TypeId.Bool),
                new BinaryIntrinsic("xor", TypeId.Bool, TypeId.Bool, (l, r) => Value.FromBool(l.Data.Bool != r.Data.Bool), TypeId.Bool),

                new BinaryIntrinsic("<", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) < 0), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) <= 0), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) == 0), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) != 0), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) >= 0), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.String, TypeId.String, (l, r) => Value.FromBool(Compare(l, r) > 0), TypeId.Bool),

                new BinaryIntrinsic("<", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int < r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic("<=", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int <= r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic("=", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int == r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic("!=", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int != r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic(">=", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int >= r.Data.Int), TypeId.Bool),
                new BinaryIntrinsic(">", TypeId.Codepoint, TypeId.Codepoint, (l, r) => Value.FromBool(l.Data.Int > r.Data.Int), TypeId.Bool),
            ];

        /// <summary>
        /// "a ^ -1" with a negative number written in the program, which has decimals like a division
        /// </summary>
        internal static BinaryIntrinsic InversePower => new("^", TypeId.Int, TypeId.Int, 
            (l, r) => Value.FromFloat(Number.Power(Number.ToFloat(l.Data.Int), Number.ToFloat(r.Data.Int))), TypeId.Float);

        /// <summary>
        /// Compares strings by character code, so that the result does not depend on the system language
        /// </summary>
        private static int Compare(Value left, Value right)
            => string.CompareOrdinal(StringTypeDef.GetValue(left), StringTypeDef.GetValue(right));
    }
}
