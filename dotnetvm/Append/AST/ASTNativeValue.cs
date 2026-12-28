namespace Append.AST
{
    /// <summary>
    /// Value provided by the language and that does not change while the program runs, like "app"
    /// </summary>
    public class ASTNativeValue(string Name, Value Value) : ASTNodeWithoutSubNodes
    {
        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => Name;
    }
}
