using Append.Parsing;

namespace Append.AST
{
    public class ASTUnaryIntrinsic(ASTNode Operand, UnaryIntrinsic Operation) : ASTNode
    {
        public UnaryIntrinsic Operation { get; } = Operation;

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            return Operand;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Operand = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Operand);
            }
#if DEBUG
            if (step != 1)
                throw new Exceptions.InvalidStepException();
            if (!context.Value.Matches(Operation.OperandType))
                throw new Exceptions.InvalidValueTypeException();
#endif
            context.Value = Operation.Apply(context.Value);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Operation.Name, [Operand], surroundingPriority);
    }
}
