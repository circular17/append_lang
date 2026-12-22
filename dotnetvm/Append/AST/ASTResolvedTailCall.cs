using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Call of a function by itself as its last action, reusing its frame
    /// </summary>
    public class ASTResolvedTailCall(ASTFunction Function, ASTNode[] Parameters) : ASTNode
    {
        public ASTFunction Function { get; } = Function;

        internal override int SubNodeCount => Parameters.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Parameters[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Parameters[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step > 0)
                context.PushValue(); // push previous parameter

            if (step < Parameters.Length)
            {
                var nextNode = Parameters[step];
                step++;
                return (ASTSignal.Enter, nextNode);
            }
#if DEBUG
            if (step > Parameters.Length)
                throw new Exceptions.InvalidStepException();
#endif
            return (ASTSignal.TailCall, Function);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Function.Name, Parameters, surroundingPriority);
    }
}
