namespace Append.Types
{
    /// <summary>
    /// Content made of other values. It behaves like a number: changing a variable never changes another one.
    /// To avoid useless copies, the content is only copied when it is modified 
    /// while something else may refer to it.
    /// </summary>
    public abstract class ContainerValue
    {
        /// <summary>
        /// Whether there may be other references to this content, so that it must not be modified
        /// </summary>
        public bool IsShared { get; internal set; }
    }

    /// <summary>
    /// Content of a list
    /// </summary>
    public class ListValue(List<Value> items) : ContainerValue
    {
        public List<Value> Items { get; } = items;

        public ListValue() : this([]) { }

        /// <summary>
        /// This content if it can be modified, otherwise a copy
        /// </summary>
        internal ListValue ToModifiable()
        {
            if (!IsShared)
                return this;
            var copy = new ListValue([.. Items]);
            copy.ShareItems();
            return copy;
        }

        private void ShareItems()
        {
            foreach (var item in Items)
                item.Share();
        }

        internal static ListValue Of(Value value) => (ListValue)value.Object!;

        internal static Value Concat(Value left, Value right)
        {
            var result = new ListValue([.. Of(left).Items, .. Of(right).Items]);
            result.ShareItems();
            return Value.FromObject(result, left.TypeId);
        }

        /// <summary>
        /// Adds the elements of the other list to this one, which must be modifiable
        /// </summary>
        internal void Append(ListValue other)
        {
            var start = Items.Count;
            Items.AddRange(other.Items);
            for (int i = start; i < Items.Count; i++)
                Items[i].Share();
        }

        /// <summary>
        /// Verifies that there is an element at this index
        /// </summary>
        internal int CheckIndex(long index, int position)
        {
            if (index < 0 || index >= Items.Count)
                throw new RunException(Items.Count == 0 ? $"There is no element {IntTypeDef.Format(index)}: the list is empty."
                    : $"There is no element {IntTypeDef.Format(index)}: the list goes from 0 to {Items.Count - 1}.") { Position = position };
            return (int)index;
        }
    }

    /// <summary>
    /// List of values of the same type: "[type]"
    /// </summary>
    public class ListTypeDef(string elementTypeName, TypeId elementType) : TypeDef(NameFor(elementTypeName), [elementType])
    {
        public TypeId ElementType => Parameters[0];

        public static string NameFor(string elementTypeName) => $"[{TypeName.RemoveBrackets(elementTypeName)}]";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}
