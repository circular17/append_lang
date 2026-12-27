using Append.Types;
using System.Globalization;

namespace Append.AST
{
    public record UnaryIntrinsic(string Name, TypeId OperandType,
        Func<Value, Value> Apply, TypeId ResultType)
    {
        public static readonly UnaryIntrinsic[] UnaryIntrinsics =
            [
                new UnaryIntrinsic("-", TypeId.Int, v => Value.FromInt(Number.Negate(v.Data.Int)), TypeId.Int),
                new UnaryIntrinsic("-", TypeId.Float, v => Value.FromFloat(-v.Data.Float), TypeId.Float),

                new UnaryIntrinsic("!", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),
                new UnaryIntrinsic("not", TypeId.Bool, v => Value.FromBool(!v.Data.Bool), TypeId.Bool),

                new UnaryIntrinsic("int", TypeId.Float, v => Value.FromInt(Number.FromFloat(v.Data.Float)), TypeId.Int),
                new UnaryIntrinsic("float", TypeId.Int, v => Value.FromFloat(Number.ToFloat(v.Data.Int)), TypeId.Float),

                new UnaryIntrinsic("string", TypeId.Bool, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Int, ToText, TypeId.String),
                new UnaryIntrinsic("string", TypeId.Float, ToText, TypeId.String),

                new UnaryIntrinsic("count", TypeId.String, v => Value.FromInt(CountCharacters((string)v.Object!)), TypeId.Int),

                new UnaryIntrinsic("print", TypeId.Bool, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Int, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.Float, Print, TypeId.Void),
                new UnaryIntrinsic("print", TypeId.String, Print, TypeId.Void),
            ];

        internal static Value ToText(Value value) => Value.FromString(value.ToString());

        /// <summary>
        /// Number of characters as they are seen, an accent or an emoji not being counted separately
        /// </summary>
        private static int CountCharacters(string text) => new StringInfo(text).LengthInTextElements;

        internal static Value Print(Value value)
        {
            Console.WriteLine(value.ToString());
            return Value.Void;
        }
    }
}
