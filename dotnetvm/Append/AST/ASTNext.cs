namespace Append.AST
{
    public class ASTNext : ASTNodeWithoutSubNodes
    {
        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            return (ASTSignal.Next, null);
        }

        internal override string ToString(int surroundingPriority)
            => "next";
    }
}
