namespace Append.AST
{
    /// <summary>
    /// Gives names to what a value contains: "let (@x, @y) = value"
    /// </summary>
    internal class ASTDefinePattern(Pattern Pattern, ASTNode Value) : ASTNode
    {
        public Pattern Pattern { get; } = Pattern;

        /// <summary>
        /// Equivalent instructions
        /// </summary>
        internal ASTNode? Translation { get; set; }

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            return Value;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Value = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Translation == null)
                throw new Exceptions.MissingNodeException();
            return (ASTSignal.Jump, Translation);
        }

        internal override string ToString(int surroundingPriority) => $"let {Pattern} = {Value}";
    }
}
