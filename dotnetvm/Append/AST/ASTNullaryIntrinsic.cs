namespace Append.AST
{
    /// <summary>
    /// Native function without parameter. It is called each time, contrary to <see cref="ASTNativeValue"/>.
    /// </summary>
    internal class ASTNullaryIntrinsic(string name, Func<Value> apply) : ASTNodeWithoutSubNodes
    {
        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = apply();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Parsing.Operations.CallToString(name, [], surroundingPriority);
    }
}
