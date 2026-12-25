namespace Append.AST
{
    /// <summary>
    /// Name given to a type or to a choice between several ones: "type name = type | type"
    /// </summary>
    public class ASTTypeDef(string Name, string[] TypeNames) : ASTNodeWithoutSubNodes
    {
        public string Name { get; } = Name;
        public string[] TypeNames { get; } = TypeNames;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"type {Name} = " + string.Join(" | ", TypeNames);
    }
}
