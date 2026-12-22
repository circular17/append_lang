namespace Append.AST
{
    public abstract class ASTNode
    {
        /// <summary>
        /// Type of the value, set by the type checker. It is None when the node
        /// never yields a value because the control goes elsewhere (return, break...)
        /// </summary>
        public Types.TypeId Type { get; internal set; }

        /// <summary>
        /// Index in the source code, or -1 if unknown
        /// </summary>
        public int Position { get; internal set; } = -1;

        internal abstract int SubNodeCount { get; }
        internal abstract ASTNode GetSubNode(int index);
        internal abstract void SetSubNode(int index, ASTNode node);

        internal abstract (ASTSignal, ASTNode?) Step(VMThread context, ref int step);

        internal abstract string ToString(int surroundingPriority);
        public override string ToString() => ToString(-1);
    }
}
