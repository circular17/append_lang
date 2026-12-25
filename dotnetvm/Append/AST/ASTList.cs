using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Creates a value containing several ones
    /// </summary>
    public abstract class ASTItems(ASTNode[] Items) : ASTNode
    {
        protected abstract object MakeContent(Value[] items);

        protected string ItemsToString()
            => string.Join(", ", Items.Select(i => i.ToString(Operations.Priorty(Operations.Case))));

        internal override int SubNodeCount => Items.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Items[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Items[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step > 0)
                context.PushValue(); // push previous item

            if (step < Items.Length)
            {
                var nextNode = Items[step];
                step++;
                return (ASTSignal.Enter, nextNode);
            }

            var items = new Value[Items.Length];
            for (int i = items.Length - 1; i >= 0; i--)
            {
                context.PopValue();
                items[i] = context.Value;
            }
            context.Value = Value.FromObject(MakeContent(items), Type);
            return (ASTSignal.Done, null);
        }

    }

    /// <summary>
    /// Creates a list: "[a, b]"
    /// </summary>
    public class ASTList(ASTNode[] Items) : ASTItems(Items)
    {
        protected override object MakeContent(Value[] items) => new ListValue([.. items]);
        internal override string ToString(int surroundingPriority) => $"[{ItemsToString()}]";
    }

    /// <summary>
    /// Creates a tuple: "(a, b)"
    /// </summary>
    public class ASTTuple(ASTNode[] Items) : ASTItems(Items)
    {
        protected override object MakeContent(Value[] items) => new TupleValue(items);
        internal override string ToString(int surroundingPriority) => $"({ItemsToString()})";
    }

    /// <summary>
    /// Reads an element of a list: "a[index]"
    /// </summary>
    public class ASTIndex(ASTNode List, ASTNode Index) : ASTNode
    {
        /// <summary>
        /// See <see cref="ASTReadVar.IsBorrowed"/>
        /// </summary>
        internal bool IsBorrowed { get; set; }

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index)
        {
            return index switch
            {
                0 => List,
                1 => Index,
                _ => throw new IndexOutOfRangeException(nameof(index))
            };
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                List = node;
            else if (index == 1)
                Index = node;
            else
                throw new IndexOutOfRangeException(nameof(index));
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            step++;
            switch (step)
            {
                case 1:
                    return (ASTSignal.Enter, List);

                case 2:
                    context.PushValue();
                    return (ASTSignal.Enter, Index);

                default:
                    var index = context.Value.Data.Int;
                    context.PopValue();
                    var list = ListValue.Of(context.Value);
                    context.Value = list.Items[list.CheckIndex(index, Position)];
                    if (!IsBorrowed)
                        context.Value.Share();
                    return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => $"{List.ToString(Operations.Priorty(Operations.Indexing))}[{Index}]";
    }

    /// <summary>
    /// Changes an element of a list: "a[index] := value", "a[index][index] += value"
    /// </summary>
    internal class ASTWriteIndex(string VarName, ASTNode[] Indexes, string Assignment, ASTNode NewValue) : ASTNode
    {
        public string VarName { get; } = VarName;

        /// <summary>
        /// ":=" or an operation followed by "="
        /// </summary>
        public string Assignment { get; } = Assignment;
        public int IndexCount => Indexes.Length;
        public Variable? Variable { get; set; }
        internal int ParentHops { get; set; }

        /// <summary>
        /// Variables containing the indexes, so that they are evaluated only once
        /// </summary>
        internal Variable[] IndexVariables { get; set; } = [];

        /// <summary>
        /// Result of the operation with the current element, or null if it is only an assignment
        /// </summary>
        internal ASTNode? Combined { get; set; }

        internal override int SubNodeCount => Indexes.Length + 1;
        internal override ASTNode GetSubNode(int index)
        {
            return index < Indexes.Length ? Indexes[index] : NewValue;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < Indexes.Length)
                Indexes[index] = node;
            else
                NewValue = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable == null)
                throw new Exceptions.UnresolvedVariableException();
            if (step > 0 && step <= Indexes.Length)
                context.WriteVariable(IndexVariables[step - 1], 0, context.Value);
            if (step <= Indexes.Length)
            {
                var nextNode = step < Indexes.Length ? Indexes[step] : Combined ?? NewValue;
                step++;
                return (ASTSignal.Enter, nextNode);
            }

            var newValue = context.Value;
            var value = context.ReadVariable(Variable, ParentHops);
            var list = ListValue.Of(value).ToModifiable();
            context.WriteVariable(Variable, ParentHops, Value.FromObject(list, value.TypeId));
            for (int i = 0; i < IndexVariables.Length; i++)
            {
                var index = list.CheckIndex(context.ReadVariable(IndexVariables[i], 0).Data.Int, Position);
                if (i == IndexVariables.Length - 1)
                    list.Items[index] = newValue;
                else
                {
                    var inner = list.Items[index];
                    var innerList = ListValue.Of(inner).ToModifiable();
                    list.Items[index] = Value.FromObject(innerList, inner.TypeId);
                    list = innerList;
                }
            }
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => VarName + string.Concat(Indexes.Select(i => $"[{i}]")) 
                + $" {Assignment} {NewValue.ToString(surroundingPriority)}";
    }

    /// <summary>
    /// Element that is about to be changed by <see cref="ASTWriteIndex"/>
    /// </summary>
    internal class ASTCurrentElement : ASTNodeWithoutSubNodes
    {
        private readonly ASTWriteIndex _change;

        public ASTCurrentElement(ASTWriteIndex change, TypeId type)
        {
            _change = change;
            Type = type;
            Position = change.Position;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            var value = context.ReadVariable(_change.Variable!, _change.ParentHops);
            foreach (var indexVariable in _change.IndexVariables)
            {
                var list = ListValue.Of(value);
                value = list.Items[list.CheckIndex(context.ReadVariable(indexVariable, 0).Data.Int, Position)];
            }
            context.Value = value.Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => "<current element>";
    }

    /// <summary>
    /// Adds elements at the end of the list of a variable, without copying it: "a ++= b", "a := a ++ b"
    /// </summary>
    internal class ASTAppendToVar(ASTWriteVar Source, ASTNode Added) : ASTNode
    {
        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index) 
            => index == 0 ? Added : throw new IndexOutOfRangeException(nameof(index));
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Added = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Added);
            }
            var added = ListValue.Of(context.Value);
            var value = context.ReadVariable(Source.Variable!, Source.ParentHops);
            var list = ListValue.Of(value).ToModifiable();
            list.Append(added);
            context.WriteVariable(Source.Variable!, Source.ParentHops, Value.FromObject(list, value.TypeId));
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => Source.ToString(surroundingPriority);
    }
}
