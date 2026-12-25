using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Takes the value of an outcome, or leaves the function if there is none: 
    /// "a \ require" or "a \ require message". It is written like a call.
    /// </summary>
    public class ASTRequire(ASTNode Outcome, ASTNode? Message = null) : ASTNode
    {
        public const string Name = "require";

        /// <summary>
        /// Type and tag returned by the function when there is no value. There is none in the main program.
        /// </summary>
        internal (TypeId Type, Tag Tag)? Exit { get; set; }

        internal override string? CalledFunctionName => Name;

        internal override int SubNodeCount => Message == null ? 1 : 2;
        internal override ASTNode GetSubNode(int index)
        {
            return index switch
            {
                0 => Outcome,
                1 when Message != null => Message,
                _ => throw new IndexOutOfRangeException(nameof(index))
            };
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                Outcome = node;
            else if (index == 1 && Message != null)
                Message = node;
            else
                throw new IndexOutOfRangeException(nameof(index));
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Outcome);
            }

            Value missing;
            if (step == 1)
            {
                var outcome = (TagValue)context.Value.Object!;
                if (OutcomeTypeDef.GetValue(outcome) is Value value)
                {
                    context.Value = value;
                    return (ASTSignal.Done, null);
                }
                if (Message != null)
                {
                    step++;
                    return (ASTSignal.Enter, Message);
                }
                missing = outcome.Content;
            }
            else
                missing = context.Value;

            if (Exit is not (TypeId type, Tag tag))
                throw new RunException(missing.TypeId == TypeId.String ? missing.ToString()
                    : "The required value is missing.") { Position = Position };
            context.Value = Value.FromObject(new TagValue(tag, missing), type);
            return (ASTSignal.Return, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Name, Message == null ? [Outcome] : [Outcome, Message], surroundingPriority);
    }
}
