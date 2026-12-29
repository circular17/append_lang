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
        /// Return type of the enclosing function, or None in the main program.
        /// </summary>
        internal TypeId Exit { get; set; }
        internal Tag MessageTag { get; set; } = null!;
        internal OutcomeTypeDef Definition { get; set; } = null!;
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

            TagValue missing;
            if (step == 1)
            {
                if (context.Value.Object is not TagValue tag ||
                    !Definition.IsMissing(tag.Tag))
                {
                    context.Value = Definition.Unwrap(context.Value);
                    return (ASTSignal.Done, null);
                }
                if (Message != null && tag.Tag.Name == OutcomeTypeDef.NoneTag)
                {
                    step++;
                    return (ASTSignal.Enter, Message);
                }
                missing = tag;
            }
            else
                missing = new TagValue(MessageTag, context.Value);

            if (Exit == TypeId.None)
                throw new RunException(missing.Content.TypeId == TypeId.String ? missing.Content.ToString()
                    : "The required value is missing.") { Position = Position, Catchable = false };
            context.Value = Value.FromObject(missing, Exit);
            return (ASTSignal.Return, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Name, Message == null ? [Outcome] : [Outcome, Message], surroundingPriority);
    }
}
