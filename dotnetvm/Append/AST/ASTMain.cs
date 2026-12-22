namespace Append.AST
{
    public class ASTMain(ASTNode[] Instructions) : ASTVarContainer
    {
        public ASTNode[] Instructions { get; } = Instructions;

        internal override int SubNodeCount => Instructions.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Instructions[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Instructions[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
                context.EnterFrame(this, 0);

            if (step < Instructions.Length)
            {
                var nextNode = Instructions[step];
                step++;
                return ASTBlock.EnterInstruction(context, nextNode);
            }
            else
            {
#if DEBUG
                if (step > Instructions.Length)
                    throw new Exceptions.InvalidStepException();
#endif
                context.ExitFrame();
                return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => string.Join<ASTNode>(Environment.NewLine, Instructions);
    }
}
