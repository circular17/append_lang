using Append.Types;

namespace Append.AST
{
    public class ASTConst(Value Value) : ASTNodeWithoutSubNodes
    {
        public Value Value { get; } = Value;

        /// <summary>
        /// Numeric or code point literal as written, preserving precision and control characters.
        /// </summary>
        public string? Literal { get; init; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) 
            => Value.TypeId == TypeId.Codepoint && Literal != null ? Literal
                : Value.TypeId == TypeId.Decimal && DecimalNumber.IsFinite(Value) && Value.ToString() is var number && !number.Contains('.') && !long.TryParse(number, out _)
                ? number + ".0" // too large to be written as an integer
                : Value.TypeId is TypeId.String or TypeId.Codepoint ? StringTypeDef.Escape(Value.ToString()) : Value.ToString();
    }
}
