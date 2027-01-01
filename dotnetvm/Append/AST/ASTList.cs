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

        protected void AddItems(ASTNode[] items) => Items = [.. Items, .. items];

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
        protected override object MakeContent(Value[] items) => new ListValue(items);
        internal override string ToString(int surroundingPriority) => $"[{ItemsToString()}]";
    }

    /// <summary>
    /// Creates a dictionary: "[key -> value, key -> value]". The keys and the values are alternated in the items.
    /// </summary>
    public class ASTDictionary(ASTNode[] Items) : ASTItems(Items)
    {
        protected override object MakeContent(Value[] items)
        {
            var dictionary = new DictionaryValue();
            for (int i = 0; i < items.Length; i += 2)
                dictionary.Set(items[i], items[i + 1]);
            return dictionary;
        }

        internal override string ToString(int surroundingPriority)
        {
            var items = Enumerable.Range(0, SubNodeCount).Select(i => GetSubNode(i).ToString(Operations.Priorty(Operations.Case))).ToArray();
            return $"[{string.Join(", ", items.Chunk(2).Select(i => $"{i[0]} -> {i[1]}"))}]";
        }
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
    /// Reads an element of a list or string: "a[index]", or the optional value of a key in a dictionary: "a[key]"
    /// </summary>
    public class ASTIndex(ASTNode List, ASTNode Index) : ASTNode
    {
        /// <summary>
        /// See <see cref="ASTReadVar.IsBorrowed"/>
        /// </summary>
        internal bool IsBorrowed { get; set; }

        /// <summary>
        /// Type of the result when reading a dictionary
        /// </summary>
        internal OutcomeTypeDef? Outcome { get; set; }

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
                    var key = context.Value;
                    context.PopValue();
                    if (Outcome != null)
                    {
                        var found = DictionaryValue.Of(context.Value).TryGet(key, out var value);
                        context.Value = Value.FromObject(found ? new TagValue(Outcome.Ok, value.Share()) 
                            : new TagValue(Outcome.Missing, Value.Void), Type);
                        return (ASTSignal.Done, null);
                    }
                    if (context.Value.TypeId == TypeId.String)
                    {
                        context.Value = Indexing.Character(context.Value, key);
                        return (ASTSignal.Done, null);
                    }
                    if (context.Value.TypeId == TypeId.Bytes)
                    {
                        context.Value = Indexing.Byte(context.Value, key);
                        return (ASTSignal.Done, null);
                    }
                    var list = ListValue.Of(context.Value);
                    context.Value = list.Items[list.CheckIndex(key, Position)];
                    if (!IsBorrowed)
                        context.Value.Share();
                    return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => $"{List.ToString(Operations.Priorty(Operations.Indexing))}[{Index}]";
    }

    /// <summary>
    /// Adds elements at the end of the list or dictionary of a variable, without copying it: "a ++= b", "a := a ++ b"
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
            var value = context.ReadVariable(Source.Variable!, Source.ParentHops);
            ContainerValue changed;
            if (value.Object is DictionaryValue dictionary)
            {
                dictionary = dictionary.ToModifiable();
                dictionary.Append(DictionaryValue.Of(context.Value));
                changed = dictionary;
            }
            else
            {
                changed = ListValue.Of(value).Append(ListValue.Of(context.Value));
            }
            context.WriteVariable(Source.Variable!, Source.ParentHops, Value.FromObject(changed, value.TypeId));
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => Source.ToString(surroundingPriority);
    }
}
