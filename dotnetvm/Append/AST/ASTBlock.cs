namespace Append.AST
{
    public class ASTBlock(ASTNode[] Instructions) : ASTNode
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
            if (step < Instructions.Length)
            {
                var nextNode = Instructions[step];
                step++;
                return EnterInstruction(context, nextNode);
            }
            else
            {
#if DEBUG
                if (step > Instructions.Length)
                    throw new Exceptions.InvalidStepException();
#endif
                if (Instructions.Length == 0)
                    context.Value = Value.Void;
                return (ASTSignal.Done, null);
            }
        }

        /// <summary>
        /// Enters an instruction of a block. There is nothing to run for a function definition.
        /// </summary>
        internal static (ASTSignal, ASTNode?) EnterInstruction(VMThread context, ASTNode instruction)
        {
            if (instruction is ASTFunction)
            {
                context.Value = Value.Void;
                return (ASTSignal.Continue, null);
            }
            else
                return (ASTSignal.Enter, instruction);
        }

        internal override string ToString(int surroundingPriority)
        {
            if (Instructions.Length == 0)
                return "{ }";
            var text = "{" + Environment.NewLine
                + Parsing.Formatting.Indent(string.Join<ASTNode>(Environment.NewLine, Instructions))
                + Environment.NewLine + "}";
            return surroundingPriority <= Parsing.Operations.Priorty(Parsing.Operations.Piping) ? text : $"({text})";
        }
    }
}
