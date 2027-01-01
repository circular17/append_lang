using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Native function with any number of arguments, evaluated from left to right
    /// </summary>
    internal class ASTNativeCall(string name, ASTNode[] arguments, Func<Value[], Value> apply) : ASTNode
    {
        internal override int SubNodeCount => arguments.Length;
        internal override ASTNode GetSubNode(int index) => arguments[index];
        internal override void SetSubNode(int index, ASTNode node) => arguments[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step < arguments.Length)
            {
                if (step > 0)
                    context.PushValue();
                return (ASTSignal.Enter, arguments[step++]);
            }

            var values = new Value[arguments.Length];
            for (int i = values.Length - 1; i >= 0; i--)
            {
                values[i] = context.Value;
                if (i > 0)
                    context.PopValue();
            }
            context.Value = apply(values);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(name, arguments, surroundingPriority);
    }
}
