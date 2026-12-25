namespace Append.AST
{
    /// <summary>
    /// Node with one subnode at most
    /// </summary>
    public abstract class ASTNodeWithOptionalSubNode(ASTNode? subNode) : ASTNode
    {
        protected ASTNode? SubNode { get; private set; } = subNode;

        internal override int SubNodeCount => SubNode == null ? 0 : 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index != 0 || SubNode == null)
                throw new IndexOutOfRangeException(nameof(index));
            return SubNode;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0 || SubNode == null)
                throw new IndexOutOfRangeException(nameof(index));
            SubNode = node;
        }
    }
}
