using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Native function with three arguments evaluated from left to right.
    /// </summary>
    internal class ASTTernaryIntrinsic(string name, ASTNode[] arguments, Func<Value, Value, Value, Value> apply) : ASTNode
    {
        internal override int SubNodeCount => arguments.Length;
        internal override ASTNode GetSubNode(int index) => arguments[index];
        internal override void SetSubNode(int index, ASTNode node) => arguments[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step < 3)
            {
                if (step > 0)
                    context.PushValue();
                return (ASTSignal.Enter, arguments[step++]);
            }

            var third = context.Value;
            context.PopValue();
            var second = context.Value;
            context.PopValue();
            context.Value = apply(context.Value, second, third);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(name, arguments, surroundingPriority);
    }
}
