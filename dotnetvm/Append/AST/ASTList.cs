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
