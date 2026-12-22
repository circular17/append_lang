using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Call of a known function. ParentHops is the number of levels to go up from 
    /// the calling function to find the one where the called function is defined.
    /// </summary>
    public class ASTResolvedCall(ASTFunction Function, ASTNode[] Parameters, int ParentHops) : ASTNode
    {
        public ASTFunction Function { get; } = Function;

        internal override string? CalledFunctionName => Function.Name;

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
            if (step > 0 && step <= Parameters.Length)
                context.PushValue(); // push previous parameter

            if (step < Parameters.Length)
            {
                var nextNode = Parameters[step];
                step++;
                return (ASTSignal.Enter, nextNode);
            }
            else if (step == Parameters.Length)
            {
                context.EnterFrame(Function, ParentHops);
                step++;
                context.PushUnwind(this, returnStep: step);
                return (ASTSignal.Enter, Function);
            }
            else
            {
#if DEBUG
                if (step > Parameters.Length + 1)
                    throw new Exceptions.InvalidStepException();
#endif
                context.PopUnwind(this);
                context.ExitFrame();
                if (Function.ReturnType == Types.TypeId.Void)
                    context.Value = Value.Void;
                return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Function.Name, Parameters, surroundingPriority);
    }
}
