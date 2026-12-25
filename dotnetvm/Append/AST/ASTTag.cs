using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Creates a value with a tag: "#tag" or "#tag content"
    /// </summary>
    public class ASTTag(string TagName, ASTNode? Content) : ASTNodeWithOptionalSubNode(Content)
    {
        public string TagName { get; } = TagName;
        internal Tag? Tag { get; set; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0 && SubNode != null)
            {
                step++;
                return (ASTSignal.Enter, SubNode);
            }
            context.Value = Value.FromObject(new TagValue(Tag!, SubNode == null ? Value.Void : context.Value), Type);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.TagToString(TagName, SubNode, surroundingPriority);
    }
}
