using Append.Types;

namespace Append.AST
{
    public record UnaryIntrinsic(string Name, TypeId OperandType,
        Func<Value, Value> Apply, TypeId ResultType)
    {
        public static readonly UnaryIntrinsic[] UnaryIntrinsics =
            [
                new UnaryIntrinsic("-", TypeId.Int, v => Value.FromInt(Number.Negate(v.Data.Int)), TypeId.Int),
                new UnaryIntrinsic("-", TypeId.Float, v => Value.FromFloat(-v.Data.Float), TypeId.Float),

                new UnaryIntrinsic("-", TypeId.Decimal, DecimalNumber.Negate, TypeId.Decimal),

                new UnaryIntrinsic("!", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),
                new UnaryIntrinsic("not", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),

                new UnaryIntrinsic("int", TypeId.Float, v => Value.FromInt(Number.FromFloat(v.Data.Float)), TypeId.Int),
                IntToFloat,

                new UnaryIntrinsic("int", TypeId.Decimal, DecimalNumber.ToInt, TypeId.Int),
                new UnaryIntrinsic("float", TypeId.Decimal, DecimalNumber.ToFloat, TypeId.Float),
                IntToDecimal,
                new UnaryIntrinsic("decimal", TypeId.Float, v => DecimalNumber.FromFloat(v.Data.Float), TypeId.Decimal),

                new UnaryIntrinsic("-", TypeId.Percent, v => PercentNumber.FromDecimal(DecimalNumber.Negate(v)), TypeId.Percent),
                new UnaryIntrinsic("percent", TypeId.Decimal, PercentNumber.FromRatio, TypeId.Percent),
                new UnaryIntrinsic("percent", TypeId.Float, v => PercentNumber.FromRatio(DecimalNumber.FromFloat(v.Data.Float)), TypeId.Percent),
                new UnaryIntrinsic("decimal", TypeId.Percent, PercentNumber.ToRatio, TypeId.Decimal),
                new UnaryIntrinsic("float", TypeId.Percent, v => Value.FromFloat(PercentNumber.ToFloat(v)), TypeId.Float),
                new UnaryIntrinsic("string", TypeId.Percent, ToText, TypeId.String),
                new UnaryIntrinsic("print", TypeId.Percent, Print, TypeId.Void),

                new UnaryIntrinsic("-", TypeId.Angle, v => AngleNumber.FromDecimal(DecimalNumber.Negate(v)), TypeId.Angle),
                new UnaryIntrinsic("angle", TypeId.Float, v => AngleNumber.FromRadians(v.Data.Float), TypeId.Angle),
                new UnaryIntrinsic("radians", TypeId.Angle, AngleNumber.ToRadians, TypeId.Float),
                new UnaryIntrinsic("string", TypeId.Angle, ToText, TypeId.String),
                new UnaryIntrinsic("print", TypeId.Angle, Print, TypeId.Void),
                new UnaryIntrinsic("sin", TypeId.Angle, AngleNumber.Sin, TypeId.Float),
                new UnaryIntrinsic("sin", TypeId.Float, v => Value.FromFloat(Math.Sin(v.Data.Float)), TypeId.Float),
                new UnaryIntrinsic("cos", TypeId.Angle, AngleNumber.Cos, TypeId.Float),
                new UnaryIntrinsic("cos", TypeId.Float, v => Value.FromFloat(Math.Cos(v.Data.Float)), TypeId.Float),
                new UnaryIntrinsic("tan", TypeId.Angle, AngleNumber.Tan, TypeId.Float),
                new UnaryIntrinsic("tan", TypeId.Float, v => Value.FromFloat(Math.Tan(v.Data.Float)), TypeId.Float),
                new UnaryIntrinsic("asin", TypeId.Float, AngleNumber.Asin, TypeId.Angle),
                new UnaryIntrinsic("acos", TypeId.Float, AngleNumber.Acos, TypeId.Angle),
                new UnaryIntrinsic("atan", TypeId.Float, AngleNumber.Atan, TypeId.Angle),

                new UnaryIntrinsic("sqrt", TypeId.Float, v => Value.FromFloat(Math.Sqrt(v.Data.Float)), TypeId.Float),
                new UnaryIntrinsic("sqrt", TypeId.Int, v => Value.FromFloat(Math.Sqrt(Number.ToFloat(v.Data.Int))), TypeId.Float),
                new UnaryIntrinsic("abs", TypeId.Int, v => Value.FromInt(v.Data.Int < 0 ? Number.Negate(v.Data.Int) : v.Data.Int), TypeId.Int),
                new UnaryIntrinsic("abs", TypeId.Float, v => Value.FromFloat(Math.Abs(v.Data.Float)), TypeId.Float),
                new UnaryIntrinsic("abs", TypeId.Decimal, DecimalNumber.Abs, TypeId.Decimal),
                new UnaryIntrinsic("abs", TypeId.Percent, v => PercentNumber.FromDecimal(DecimalNumber.Abs(v)), TypeId.Percent),
                new UnaryIntrinsic("abs", TypeId.Angle, v => AngleNumber.FromDecimal(DecimalNumber.Abs(v)), TypeId.Angle),

                new UnaryIntrinsic("string", TypeId.Decimal, ToText, TypeId.String),
                new UnaryIntrinsic("print", TypeId.Decimal, Print, TypeId.Void),
                new UnaryIntrinsic("string", TypeId.Bool, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Int, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Float, ToText, TypeId.String),

                new UnaryIntrinsic("string", TypeId.String, v => v, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Codepoint, ToText, TypeId.String),
                new UnaryIntrinsic("print", TypeId.Codepoint, Print, TypeId.Void),
                new UnaryIntrinsic("ordinal", TypeId.Codepoint, c => Value.FromInt(c.Data.Int), TypeId.Int),

                new UnaryIntrinsic("count", TypeId.String, TextFunctions.Count, TypeId.Int),
                new UnaryIntrinsic("isEmpty", TypeId.String, s => Value.FromBool(StringTypeDef.GetValue(s).Length == 0), TypeId.Bool),
                new UnaryIntrinsic("trim", TypeId.String, s => Value.FromString(StringTypeDef.GetValue(s).Trim()), TypeId.String),

                new UnaryIntrinsic("print", TypeId.Bool, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Int, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Float, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.String, Print, TypeId.Void),
            ];

        /// <summary>
        /// It is also done when calculating with both, as it is exact up to 2^53
        /// </summary>
        internal static UnaryIntrinsic IntToFloat => new("float", TypeId.Int, v => Value.FromFloat(Number.ToFloat(v.Data.Int)), TypeId.Float);

        /// <summary>
        /// It is exact, so it is also done when calculating with both
        /// </summary>
        internal static UnaryIntrinsic IntToDecimal => new("decimal", TypeId.Int, DecimalNumber.FromInt, TypeId.Decimal);

        /// <summary>
        /// Tells the type of a number written in the program
        /// </summary>
        internal static UnaryIntrinsic DecimalLiteral => new("decimal", TypeId.Decimal, v => v, TypeId.Decimal);

        internal static UnaryIntrinsic PrintText => new("print", TypeId.String, Print, TypeId.Void);

        internal static Value ToText(Value value) => Value.FromString(value.ToString());

        internal static Value Print(Value value)
        {
            Console.WriteLine(value.ToString());
            return Value.Void;
        }
    }
}
