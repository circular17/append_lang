namespace Append.AST
{
    /// <summary>
    /// Number that is written with a name: "#inf", "-#inf" or "#undef". It is replaced by a constant 
    /// when knowing if it is an int or a float.
    /// </summary>
    public class ASTSpecialNumber(string name) : ASTNodeWithoutSubNodes
    {
        public string Name { get; } = name;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new NotSupportedException();

        internal override string ToString(int surroundingPriority) => Name;
    }
}
