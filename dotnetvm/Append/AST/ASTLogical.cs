using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Logical "and" or "or". The right operand is evaluated only if the left one is not enough.
    /// </summary>
    public class ASTLogical(ASTNode LeftNode, ASTNode RightNode, bool IsAnd) : ASTNode
    {
        public string OperatorName => IsAnd ? Operations.BitAnd : Operations.Or;

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index)
        {
            return index switch
            {
                0 => LeftNode,
                1 => RightNode,
                _ => throw new IndexOutOfRangeException(nameof(index))
            };
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            switch (index)
            {
                case 0:
                    LeftNode = node;
                    break;

                case 1:
                    RightNode = node;
                    break;

                default:
                    throw new IndexOutOfRangeException(nameof(index));
            }
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, LeftNode);
            }
#if DEBUG
            if (step > 2)
                throw new Exceptions.InvalidStepException();
            if (context.Value.TypeId != Types.TypeId.Bool)
                throw new Exceptions.InvalidValueTypeException();
#endif
            if (step == 1 && context.Value.Data.Bool == IsAnd)
            {
                step++;
                return (ASTSignal.Enter, RightNode);
            }
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
        {
            var myPriority = Operations.Priorty(OperatorName);
            return Operations.Brackets(
                $"{LeftNode.ToString(myPriority)} {OperatorName} {RightNode.ToString(myPriority)}",
                myPriority, surroundingPriority);
        }
    }
}
