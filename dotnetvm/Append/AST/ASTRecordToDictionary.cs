using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Dictionary with the names and the values of the fields of a record: "a dictionary"
    /// </summary>
    /// <param name="recordType">Type of the record</param>
    /// <param name="resultType">Type of the dictionary</param>
    internal class ASTRecordToDictionary(ASTNode record, TypeId recordType, TypeId resultType) : ASTNodeWithOptionalSubNode(record)
    {
        public const string Name = "dictionary";

        public TypeId RecordType => recordType;
        public TypeId ResultType => resultType;

        /// <summary>
        /// Gives the type of the dictionary to the value of a field, from its index
        /// </summary>
        public Func<int, Value, Value> Convert { get; set; } = (_, value) => value.Share();

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, SubNode);
            }
            var record = RecordValue.Of(context.Value);
            var dictionary = new DictionaryValue();
            for (int i = 0; i < record.Items.Length; i++)
                dictionary.Set(Value.FromString(record.FieldNames[i]), Convert(i, record.Items[i]));
            context.Value = Value.FromObject(dictionary, resultType);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Name, [SubNode!], surroundingPriority);
    }
}
