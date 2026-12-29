using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Native default and recover evaluate the fallback only for #none and #err.
    /// </summary>
    internal class ASTFallback(string name, ASTNode[] parameters, OutcomeTypeDef outcome) : ASTNode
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
                    var tag = (context.Value.Object as TagValue)?.Tag;
                    if (name == Recover ? tag == outcome.Missing : tag?.Name == OutcomeTypeDef.NoneTag)
                        return (ASTSignal.Enter, parameters[1]);
                    if (outcome.Optional && outcome.CanFail)
                        context.Value = name == Recover || tag == outcome.Missing
                            ? OutcomeTypeDef.AsChoice(context.Value, Type)
                            : OutcomeTypeDef.AsChoice(outcome.Unwrap(context.Value), Type);
                    else
                        context.Value = outcome.Unwrap(context.Value);
                    break;
                case 2:
                    if (outcome.Optional && outcome.CanFail)
                        context.Value = name == Recover
                            ? Value.FromObject(new TagValue(outcome.Ok, context.Value), Type)
                            : OutcomeTypeDef.AsChoice(context.Value, Type);
                    break;
            }
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(name, parameters, surroundingPriority);
    }
}
