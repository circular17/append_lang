using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Reads a value of the expected type in a JSON text: "text parseJson", or gives the text of a value: "a formatJson"
    /// </summary>
    /// <param name="valueType">Type of the value to read or write</param>
    /// <param name="resultType">Type of the result</param>
    internal class ASTJson(ASTNode operand, bool isParsing, TypeId valueType, TypeId resultType, TypeManager types) : ASTNode
    {
        public const string Parse = "parseJson";
        public const string Format = "formatJson";

        public bool IsParsing { get; } = isParsing;
        public TypeId ValueType { get; set; } = valueType;
        public TypeId ResultType => resultType;

        /// <summary>
        /// Default values that may be needed for fields that are missing. They are calculated before reading.
        /// </summary>
        public List<(TypeId Record, string Field, ASTNode Value)> Defaults { get; } = [];

        internal override int SubNodeCount => 1 + Defaults.Count;
        internal override ASTNode GetSubNode(int index) => index == 0 ? operand : Defaults[index - 1].Value;
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                operand = node;
            else
                Defaults[index - 1] = Defaults[index - 1] with { Value = node };
        }

        private record Progress(string Text, Dictionary<(TypeId, string), Value> Defaults);

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, operand);
            }
            if (!IsParsing)
            {
                context.Value = Value.FromString(new JsonWriter(types).Write(context.Value, ValueType));
                return (ASTSignal.Done, null);
            }

            Progress progress;
            if (step == 1)
                progress = new Progress(StringTypeDef.GetValue(context.Value), []);
            else
            {
                var value = context.Value;
                context.PopValue();
                progress = (Progress)context.Value.Object!;
                var (record, field, _) = Defaults[step - 2];
                progress.Defaults[(record, field)] = value;
            }
            if (step <= Defaults.Count)
            {
                context.Value = new Value(TypeId.Void, default, progress);
                context.PushValue();
                return (ASTSignal.Enter, Defaults[step++ - 1].Value);
            }
            context.Value = new JsonReader(types, progress.Defaults).Read(progress.Text, ValueType, resultType);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(IsParsing ? Parse : Format, [operand], surroundingPriority);
    }
}
