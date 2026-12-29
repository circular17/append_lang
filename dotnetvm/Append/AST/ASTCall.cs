using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Call by name, replaced by the type checker once the function is known
    /// </summary>
    internal class ASTCall(string FunctionName, ASTNode[] Parameters) : ASTNode
    {
        /// <summary>
        /// Name of the tag just before, if the call is its content
        /// </summary>
        internal string? OuterTag { get; set; }

        public string FunctionName { get; } = FunctionName;
        public ASTNode[] Parameters { get; } = Parameters;

        /// <summary>
        /// Whether the name was between quotes, so it cannot be a variable
        /// </summary>
        public bool IsQuoted { get; init; }

        internal override string? CalledFunctionName => FunctionName;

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
            throw new Exceptions.UnresolvedCallException();
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(FunctionName, Parameters, surroundingPriority);
    }
}
