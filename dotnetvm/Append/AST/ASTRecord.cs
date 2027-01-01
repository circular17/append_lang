using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Creates a record: "{. name = a, name = b }". If a value is a variable with the same name, it can be written once: "{. name }"
    /// </summary>
    public class ASTRecord(string[] FieldNames, ASTNode[] Items) : ASTItems(Items)
    {
        /// <summary>
        /// Names of the fields that are written, followed by the ones that take their default value
        /// </summary>
        public string[] FieldNames { get; private set; } = FieldNames;

        private readonly int _writtenCount = FieldNames.Length;

        internal void AddDefaults(string[] names, ASTNode[] values)
        {
            FieldNames = [.. FieldNames, .. names];
            AddItems(values);
        }

        /// <summary>
        /// Fields in the order of the type
        /// </summary>
        internal string[] OrderedNames { get; set; } = FieldNames;

        protected override object MakeContent(Value[] items)
            => new RecordValue(OrderedNames, ReferenceEquals(OrderedNames, FieldNames) ? items
                : [.. OrderedNames.Select(name => items[Array.IndexOf(FieldNames, name)])]);

        internal override string ToString(int surroundingPriority)
            => _writtenCount == 0 ? "{. }" : $"{{. {string.Join(", ", FieldNames.Take(_writtenCount).Select((name, i) => FieldToString(name, "=", GetSubNode(i))))} }}";

        internal static string FieldToString(string name, string operation, ASTNode value)
            => operation == "=" && value is ASTReadVar variable && variable.VarName == name ? Tokenizer.ToName(name)
                : $"{Tokenizer.ToName(name)} {operation} {value.ToString(Operations.Priorty(Operations.Case))}";
    }

    /// <summary>
    /// Reads a field of a record, which can be after a tag: "a.name"
    /// </summary>
    public class ASTField(ASTNode Record, string FieldName) : ASTNode
    {
        public string FieldName { get; } = FieldName;
        internal int FieldIndex { get; set; }

        /// <summary>
        /// See <see cref="ASTReadVar.IsBorrowed"/>
        /// </summary>
        internal bool IsBorrowed { get; set; }

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
            => index == 0 ? Record : throw new IndexOutOfRangeException(nameof(index));
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Record = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Record);
            }
            context.Value = RecordValue.Of(context.Value).Items[FieldIndex];
            if (!IsBorrowed)
                context.Value.Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"{Record.ToString(Operations.Priorty(Operations.Indexing))}.{FieldName}";
    }

    /// <summary>
    /// Reads another field in the calculation of a field, where it is written like a variable
    /// </summary>
    internal class ASTOwnField(ASTReadVar Record, string FieldName) : ASTField(Record, FieldName)
    {
        internal override string ToString(int surroundingPriority) => Tokenizer.ToName(FieldName);
    }

    /// <summary>
    /// Reads a calculated field, which is done by a function having the record as a parameter
    /// </summary>
    /// <param name="IsOwn">Whether it is in the calculation of another field, where it is written like a variable</param>
    internal class ASTCalculatedField(ASTFunction Function, ASTNode Record, int ParentHops, bool IsOwn = false) 
        : ASTResolvedCall(Function, [Record], ParentHops)
    {
        internal override string? CalledFunctionName => null;

        internal override string ToString(int surroundingPriority)
            => IsOwn ? Tokenizer.ToName(Function.Name) : $"{GetSubNode(0).ToString(Operations.Priorty(Operations.Indexing))}.{Function.Name}";
    }
}
