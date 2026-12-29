using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Native default and recover evaluate the fallback only for #none and #err.
    /// </summary>
    internal class ASTFallback(string name, ASTNode[] parameters) : ASTNode
    {
        public const string Default = "default";
        public const string Recover = "recover";

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index) => parameters[index];
        internal override void SetSubNode(int index, ASTNode node) => parameters[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            switch (step++)
            {
                case 0:
                    return (ASTSignal.Enter, parameters[0]);
                case 1:
                    if (OutcomeTypeDef.GetValue((TagValue)context.Value.Object!) is not Value value)
                        return (ASTSignal.Enter, parameters[1]);
                    context.Value = value;
                    break;
            }
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(name, parameters, surroundingPriority);
    }
}
