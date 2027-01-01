using Append.Types;
using System.Text;

namespace Append.AST
{
    /// <summary>
    /// String containing values: "text {value} text". There is one more text than values.
    /// </summary>
    public class ASTInterpolation(string[] Texts, ASTNode[] Values) : ASTNode
    {
        /// <summary>
        /// What is written in the program, without the values
        /// </summary>
        internal string WrittenText => string.Concat(Texts);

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

            var parts = new string[Values.Length];
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                context.PopValue();
                parts[i] = context.Value.ToString();
            }
            var result = new StringBuilder(Texts[0]);
            for (int i = 0; i < parts.Length; i++)
                result.Append(parts[i]).Append(Texts[i + 1]);
            context.Value = Value.FromString(result.ToString());
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
        {
            var result = new StringBuilder("\"").Append(StringTypeDef.EscapeText(Texts[0]));
            for (int i = 0; i < Values.Length; i++)
            {
                // a double brace would be a character of the text
                var value = Values[i].ToString()!;
                result.Append(value.StartsWith('{') ? "{ " : "{").Append(value).Append(value.EndsWith('}') ? " }" : "}")
                    .Append(StringTypeDef.EscapeText(Texts[i + 1]));
            }
            return result.Append('"').ToString();
        }
    }
}
