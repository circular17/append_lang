using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Creates a value with a tag: "#tag a; b"
    /// </summary>
    public class ASTTag(string TagName, ASTNode[] Values) : ASTNode
    {
        public string TagName { get; } = TagName;
        internal Tag? Tag { get; set; }

        internal override int SubNodeCount => Values.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Values[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Values[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step > 0)
                context.PushValue(); // push previous value

            if (step < Values.Length)
            {
                var nextNode = Values[step];
                step++;
                return (ASTSignal.Enter, nextNode);
            }

            var values = new Value[Values.Length];
            for (int i = values.Length - 1; i >= 0; i--)
            {
                context.PopValue();
                values[i] = context.Value;
            }
            context.Value = Value.FromObject(new TagValue(Tag!, values), Type);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.TagToString(TagName, Values, surroundingPriority);
    }
}
