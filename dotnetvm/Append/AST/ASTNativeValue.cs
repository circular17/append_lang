using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Call of a native function without parameters: "() name"
    /// </summary>
    public class ASTNativeValue(string Name, Func<Value> GetValue) : ASTNodeWithoutSubNodes
    {
        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = GetValue();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) 
            => surroundingPriority > 0 ? $"({VoidTypeDef.VoidLitteral} {Name})" : $"{VoidTypeDef.VoidLitteral} {Name}";
    }
}
