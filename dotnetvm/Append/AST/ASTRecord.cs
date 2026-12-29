using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Creates a record: "{. name = a, name = b, name => calculation }"
    /// </summary>
    public class ASTRecord(string[] FieldNames, ASTNode[] Items) : ASTItems(Items)
    {
        public string[] FieldNames { get; } = FieldNames;

        /// <summary>
        /// Fields in the order of the type
        /// </summary>
        internal string[] OrderedNames { get; set; } = FieldNames;

        protected override object MakeContent(Value[] items)
            => new RecordValue(OrderedNames, ReferenceEquals(OrderedNames, FieldNames) ? items
                : [.. OrderedNames.Select(name => items[Array.IndexOf(FieldNames, name)])]);

        internal override string ToString(int surroundingPriority)
            => $"{{. {string.Join(", ", FieldNames.Select((name, i) => $"{name} {(GetSubNode(i) is ASTProperty or ASTMakeFunction { IsProperty: true } ? "=>" : "=")} "
                + GetSubNode(i).ToString(Operations.Priorty(Operations.Case))))} }}";
    }

    /// <summary>
    /// Calculation of a field from the other ones: "area => width * height". The type checker replaces it by an ASTMakeFunction
    /// having the record as a parameter.
    /// </summary>
    internal class ASTProperty(ASTNode Body) : ASTNodeWithoutSubNodes
    {
        public ASTNode Body { get; } = Body;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new Exceptions.UnresolvedCallException();

        internal override string ToString(int surroundingPriority) => Body.ToString(surroundingPriority);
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
            if (step == 2)
            {
                context.ExitFunctionValue(this);
                return (ASTSignal.Done, null);
            }
            var item = RecordValue.Of(context.Value).Items[FieldIndex];
            if (item.Object is PropertyValue property)
            {
                step++;
                context.PushValue(); // the record is the parameter
                context.EnterFunctionValue(this, property, returnStep: step);
                return (ASTSignal.Enter, property.Function);
            }
            context.Value = item;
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
        internal override string ToString(int surroundingPriority) => FieldName;
    }
}
