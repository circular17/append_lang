using Append.Types;

namespace Append.AST
{
    public record UnaryIntrinsic(string Name, TypeId OperandType,
        Func<Value, Value> Apply, TypeId ResultType)
    {
        public static readonly UnaryIntrinsic[] UnaryIntrinsics =
            [
                new UnaryIntrinsic("-", TypeId.Int, v => Value.FromInt(-v.Data.Int), TypeId.Int),
                new UnaryIntrinsic("-", TypeId.Float, v => Value.FromFloat(-v.Data.Float), TypeId.Float),

                new UnaryIntrinsic("!", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),
                new UnaryIntrinsic("not", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),

                new UnaryIntrinsic("int", TypeId.Float, v => Value.FromInt(FloatToInt(v.Data.Float)), TypeId.Int),
                new UnaryIntrinsic("float", TypeId.Int, v => Value.FromFloat(v.Data.Int), TypeId.Float),

                new UnaryIntrinsic("string", TypeId.Bool, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Int, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Float, ToText, TypeId.String),

                new UnaryIntrinsic("print", TypeId.Bool, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Int, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Float, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.String, Print, TypeId.Void),
            ];

        /// <summary>
        /// Truncates, limiting to the range of integers. NaN gives 0.
        /// </summary>
        private static long FloatToInt(double value)
        {
            if (double.IsNaN(value))
                return 0;
            else if (value <= long.MinValue)
                return long.MinValue;
            else if (value >= long.MaxValue)
                return long.MaxValue;
            else
                return (long)value;
        }

        internal static Value ToText(Value value) => Value.FromString(value.ToString());

        internal static Value Print(Value value)
        {
            Console.WriteLine(value.ToString());
            return Value.Void;
        }
    }
}
