using Append.Types;

namespace Append.AST
{
    public class ASTConst(Value Value) : ASTNodeWithoutSubNodes
    {
        public Value Value { get; } = Value;

        /// <summary>
        /// Numeric or code point literal as written, preserving precision and control characters, 
        /// or text between "&lt;&lt;" and ">>", as it can have several lines.
        /// An integer too large to be an int is a decimal with a literal.
        /// </summary>
        public string? Literal { get; init; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) 
            => Value.TypeId is TypeId.String or TypeId.Codepoint && Literal != null ? Literal
                : Value.TypeId is TypeId.String or TypeId.Codepoint ? StringTypeDef.Escape(Value.ToString()) : Value.ToString();
    }
}
