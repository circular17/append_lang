using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Native function with three arguments evaluated from left to right.
    /// </summary>
    internal class ASTTernaryIntrinsic(string name, ASTNode[] arguments, Func<Value, Value, Value, Value> apply) : ASTNode
    {
        protected string Name { get; } = name;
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
            => Operations.CallToString(Name, arguments, surroundingPriority);
    }

    /// <summary>
    /// Evaluate the collection and both bounds once, in source order, without building a range.
    /// </summary>
    internal class ASTIndexSlice(ASTNode source, string op, ASTNode[] bounds)
        : ASTTernaryIntrinsic(op, [source, .. bounds],
            (value, start, end) => Types.Indexing.Slice(value, start, end, op == Types.RangeValue.Included))
    {
        internal override string ToString(int surroundingPriority)
            => $"{GetSubNode(0).ToString(Operations.Priorty(Operations.Indexing))}[{Operations.CallToString(
                Name, [GetSubNode(1), GetSubNode(2)], -1)}]";
    }
}
