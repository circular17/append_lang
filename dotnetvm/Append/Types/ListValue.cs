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
    /// Memory used by one or several lists, with room for more elements before and after
    /// </summary>
    internal class ListBuffer(Value[] items, int start, int end)
    {
        public Value[] Items { get; } = items;

        /// <summary>
        /// The elements between Start and End may be used by a list. The others are free.
        /// </summary>
        public int Start { get; set; } = start;
        public int End { get; set; } = end;

        /// <summary>
        /// Whether there may be several lists using it, so that its elements must not be modified. 
        /// It is still possible to use the free places.
        /// </summary>
        public bool IsShared { get; set; }
    }

    /// <summary>
    /// Content of a list. It is a part of a buffer, so that taking the rest of a list or adding elements 
    /// at one of its ends does not copy the elements.
    /// </summary>
    public class ListValue : ContainerValue
    {
        private const int MinRoom = 4;

        private ListBuffer _buffer;
        private int _start;
        private int _count;

        private ListValue(ListBuffer buffer, int start, int count)
            => (_buffer, _start, _count) = (buffer, start, count);

        /// <param name="items">They must not be modified afterwards by the caller</param>
        public ListValue(Value[] items) : this(new ListBuffer(items, 0, items.Length), 0, items.Length) { }

        public ListValue() : this([]) { }

        public ArraySegment<Value> Items => new(_buffer.Items, _start, _count);

        /// <summary>
        /// This content if its elements can be modified, otherwise a copy
        /// </summary>
        internal ListValue ToModifiable() => IsShared || _buffer.IsShared ? Copy(_start, _count) : this;

        /// <summary>
        /// Changes an element of this content, which must be modifiable
        /// </summary>
        internal void SetItem(int index, Value value) => _buffer.Items[_start + index] = value;

        private ListValue Copy(int start, int count)
        {
            var items = _buffer.Items.AsSpan(start, count).ToArray();
            ShareItems(items);
            return new ListValue(items);
        }

        private static void ShareItems(ReadOnlySpan<Value> items)
        {
            foreach (var item in items)
                item.Share();
        }

        /// <summary>
        /// Part of this list. A small part is copied, in order not to keep a large list in memory for it. 
        /// By removing elements one by one, the copies are thus rare enough.
        /// </summary>
        internal ListValue Slice(int index, int count)
        {
            if (count < _buffer.Items.Length / 2)
                return Copy(_start + index, count);
            _buffer.IsShared = true;
            return new ListValue(_buffer, _start + index, count);
        }

        private ListValue ToOtherList()
        {
            _buffer.IsShared = true;
            return new ListValue(_buffer, _start, _count);
        }

        /// <summary>
        /// Moves the elements to a larger buffer
        /// </summary>
        /// <param name="before">Free places needed before the elements</param>
        /// <param name="after">Free places needed after the elements</param>
        private void Enlarge(int before, int after)
        {
            // the room depends on the number of elements, so that copies become rarer when the list grows
            var room = Math.Max(MinRoom, (_count + before + after) / 2);
            before = before > 0 ? before + room : Math.Min(_start, room);
            after = after > 0 ? after + room : Math.Min(_buffer.Items.Length - _start - _count, room);
            var size = (long)before + _count + after;
            if (size > Array.MaxLength)
                throw new RunException("The list is too long.");
            var items = new Value[size];
            Items.CopyTo(items, before);
            if (_buffer.IsShared)
                ShareItems(Items);
            _buffer = new ListBuffer(items, before, before + _count);
            _start = before;
        }

        internal static ListValue Of(Value value) => (ListValue)value.Object!;

        internal static Value Concat(Value left, Value right)
        {
            var (start, end) = (Of(left), Of(right));
            var result = (start._count >= end._count ? start : end).ToOtherList();
            if (start._count >= end._count)
                result.AddAfter(end.Items);
            else
                result.AddBefore(start.Items);
            return Value.FromObject(result, left.TypeId);
        }

        /// <summary>
        /// List containing also the elements of the other one. It is this one if it is not used somewhere else.
        /// </summary>
        internal ListValue Append(ListValue other)
        {
            var added = other.Items;
            var result = IsShared ? ToOtherList() : this;
            result.AddAfter(added);
            return result;
        }

        private void AddAfter(ArraySegment<Value> added)
        {
            if (added.Count == 0)
                return;
            var end = _start + _count;
            // another list may already use the next places
            if (end != _buffer.End || added.Count > _buffer.Items.Length - end)
            {
                Enlarge(0, added.Count);
                end = _start + _count;
            }
            ShareItems(added);
            added.CopyTo(_buffer.Items, end);
            _count += added.Count;
            _buffer.End = _start + _count;
        }

        private void AddBefore(ArraySegment<Value> added)
        {
            if (added.Count == 0)
                return;
            if (_start != _buffer.Start || added.Count > _start)
                Enlarge(added.Count, 0);
            ShareItems(added);
            _start -= added.Count;
            _count += added.Count;
            added.CopyTo(_buffer.Items, _start);
            _buffer.Start = _start;
        }

        internal static Value At(Value list, long index, OutcomeTypeDef optional, TypeId result)
        {
            var items = Of(list).Items;
            return Value.FromObject(index >= 0 && index < items.Count
                ? new TagValue(optional.Ok, items[(int)index].Share())
                : new TagValue(optional.Missing, Value.Void), result);
        }

        /// <summary>
        /// Extracts exactly count elements. Check the remaining length instead
        /// of adding start and count, which could overflow.
        /// </summary>
        internal static Value Slice(Value list, Value start, Value count)
        {
            var available = Of(list)._count;
            var index = start.Data.Int;
            var length = count.Data.Int;
            if (index == Number.Undefined || length == Number.Undefined)
                throw new RunException("The number of elements cannot be undef.");
            if (index < 0 || index > available)
                throw new RunException($"The slice cannot start at {start}. Choose a start from 0 to {available}.");
            if (length < 0 || length > available - index)
                throw new RunException($"The slice cannot have {count} elements. Choose a count from 0 to {available - index}.");
            return Part(list, (int)index, (int)length);
        }

        internal static Value Has(Value list, Value item)
        {
            foreach (var x in Of(list).Items)
                if (NestedValue.AreEqual(x, item))
                    return Value.FromBool(true);
            return Value.FromBool(false);
        }

        internal static Value Without(Value list, Value item)
        {
            var kept = new List<Value>();
            foreach (var x in Of(list).Items)
                if (!NestedValue.AreEqual(x, item))
                    kept.Add(x.Share());
            return Value.FromObject(new ListValue(kept.ToArray()), list.TypeId);
        }

        internal static Value DropAt(Value list, Value index)
        {
            var xs = Of(list);
            int i = xs.CheckIndex(index.Data.Int, -1);
            var items = xs.Items.AsSpan();
            var kept = new Value[items.Length - 1];
            items[..i].CopyTo(kept);
            items[(i + 1)..].CopyTo(kept.AsSpan(i));
            ShareItems(kept);
            return Value.FromObject(new ListValue(kept), list.TypeId);
        }

        internal static Value TakeOrSkip(Value list, Value count, bool take, bool last)
        {
            int length = Of(list).Items.Count;
            int n = LimitCount(count, length);
            int size = take ? n : length - n;
            return Part(list, take == last ? length - size : 0, size);
        }

        internal static Value Part(Value list, int index, int count)
            => Value.FromObject(Of(list).Slice(index, count), list.TypeId);

        /// <summary>
        /// Number of elements to take or skip, among the ones that exist
        /// </summary>
        internal static int LimitCount(Value count, int available)
            => count.Data.Int != Number.Undefined ? (int)Math.Clamp(count.Data.Int, 0, available)
                : throw new RunException($"The number of elements cannot be {count}.");

        /// <summary>
        /// Verifies that there is an element at this index
        /// </summary>
        internal int CheckIndex(Value index, int position)
            => index.TypeId == TypeId.Int ? CheckIndex(index.Data.Int, position)
                : Indexing.Resolve(index, _count, allowEnd: false);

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
