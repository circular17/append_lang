using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Protects the evaluation of a whole expression. The handler itself is outside the protected region.
    /// </summary>
    internal class ASTProtect(ASTNode expression, ASTNode? handler = null, string? capture = null) : ASTNode
    {
        public bool IsCatch => handler == null;
        public string? Capture => capture;
        internal Variable? Message { get; set; }
        internal Tag? Error { get; set; }
        internal Tag? Done { get; set; }

        internal override int SubNodeCount => IsCatch ? 1 : 2;
        internal override ASTNode GetSubNode(int index) => index == 0 ? expression : handler!;
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                expression = node;
            else
                handler = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                context.PushUnwind(this, exceptionStep: 2);
                step++;
                return (ASTSignal.Enter, expression);
            }
            context.PopUnwind(this);
            if (step == 1)
            {
                if (Done != null)
                    context.Value = Value.FromObject(new TagValue(Done, Value.Void), Type);
            }
            else if (IsCatch)
                context.Value = Value.FromObject(new TagValue(Error!, context.Value), Type);
            else
            {
                if (Message != null)
                    context.WriteVariable(Message, 0, context.Value);
                return (ASTSignal.Jump, handler);
            }
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
        {
            var priority = Operations.Priorty(IsCatch ? Operations.Piping : "?");
            var suffix = IsCatch ? "\\ catch" : "except " + (capture == null ? "" : $"@{capture} ") + handler!.ToString(priority);
            return Operations.Brackets($"{expression.ToString(priority)} {suffix}", priority, surroundingPriority);
        }
    }
}
