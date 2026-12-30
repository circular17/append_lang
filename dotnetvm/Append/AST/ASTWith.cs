using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Copy of a record with other values in some fields: "a with .name = b" or "a with {. name = b, name = c }"
    /// </summary>
    /// <param name="Paths">Names of the fields to go through for each change. There is only one name, except in "a with .name.name = b".</param>
    /// <param name="IsBetweenBraces">Whether the changes are written like a record</param>
    internal class ASTWith(ASTNode Record, string[][] Paths, ASTNode[] NewValues, bool IsBetweenBraces) : ASTNode
    {
        public const string Name = "with";

        public string[][] Paths { get; } = Paths;

        /// <summary>
        /// Positions of the fields in the records, for each path
        /// </summary>
        internal int[][] Indexes { get; set; } = [];

        /// <summary>
        /// The record, followed by the new values
        /// </summary>
        internal override int SubNodeCount => NewValues.Length + 1;
        internal override ASTNode GetSubNode(int index) => index == 0 ? Record : NewValues[index - 1];
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                Record = node;
            else
                NewValues[index - 1] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step > 0)
            {
                if (step == 1)
                    context.Value = context.Value.Share(); // the original must not change
                context.PushValue();
            }
            if (step < SubNodeCount)
                return (ASTSignal.Enter, GetSubNode(step++));

            var values = new Value[NewValues.Length];
            for (int i = values.Length - 1; i >= 0; i--)
            {
                context.PopValue();
                values[i] = context.Value;
            }
            context.PopValue();
            var result = context.Value;
            for (int i = 0; i < values.Length; i++)
                result = Change(result, Indexes[i], values[i]);
            context.Value = result;
            return (ASTSignal.Done, null);
        }

        private static Value Change(Value value, ReadOnlySpan<int> indexes, Value newValue)
        {
            if (indexes.Length == 0)
                return newValue;
            if (value.Object is TagValue tagged)
            {
                tagged = tagged.ToModifiable();
                tagged.Content = Change(tagged.Content, indexes, newValue);
                return Value.FromObject(tagged, value.TypeId);
            }
            var record = RecordValue.Of(value).ToModifiable();
            record.Items[indexes[0]] = Change(record.Items[indexes[0]], indexes[1..], newValue);
            return Value.FromObject(record, value.TypeId);
        }

        internal override string ToString(int surroundingPriority)
        {
            var start = $"{Record.ToString(Operations.Priorty(Operations.FunctionCall))} {Name} ";
            if (IsBetweenBraces)
                return Operations.Brackets(start + $"{{. {string.Join(", ", Paths.Zip(NewValues, (path, value) => 
                    $"{Tokenizer.ToName(path[0])} = {value.ToString(Operations.Priorty(Operations.Case))}"))} }}", Operations.FunctionCall, surroundingPriority);
            // as in a lambda, the value stops before a pipe
            return Operations.Brackets(start + $"{string.Concat(Paths[0].Select(name => "." + name))} = "
                + NewValues[0].ToString(Operations.Priorty(Operations.Piping)), Operations.Assignment.Split(' ')[0], surroundingPriority);
        }
    }
}
