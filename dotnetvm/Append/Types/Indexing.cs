namespace Append.Types
{
    /// <summary>
    /// An #end offset always identifies an element. Only an absolute index can
    /// denote the boundary after the last element of a half-open slice.
    /// </summary>
    internal static class Indexing
    {
        internal static int Resolve(Value index, int count, bool allowEnd)
        {
            if (index.Object is TagValue tag)
            {
                long offset = tag.Content.Data.Int;
                if (offset >= 0 && offset < count)
                    return count - 1 - (int)offset;
            }
            else
            {
                long i = index.Data.Int;
                if (i >= 0 && (i < count || allowEnd && i == count))
                    return (int)i;
            }
            throw new RunException($"Index {index} is out of bounds for a length of {count}.");
        }

        public static Value Character(Value text, Value index)
        {
            var s = StringTypeDef.GetValue(text);
            return TextFunctions.ReadCode(s, TextPosition(s, index, allowEnd: false));
        }

        public static Value Byte(Value bytes, Value index)
        {
            var content = BytesValue.Of(bytes).Content.Span;
            return Value.FromInt(content[Resolve(index, content.Length, allowEnd: false)]);
        }

        private static int FromEnd(string s, TagValue tag)
        {
            long offset = tag.Content.Data.Int;
            return offset >= 0 && offset < s.Length ? TextFunctions.FromEnd(s, offset + 1) : -1;
        }

        private static int TextPosition(string s, Value index, bool allowEnd)
        {
            int position = index.Object is TagValue tag ? FromEnd(s, tag) : TextFunctions.FindCode(s, index.Data.Int);
            if (position < 0 || !allowEnd && position == s.Length)
                throw new RunException($"Index {index} is out of bounds for this string.");
            return position;
        }

        // Optional access avoids throwing on a missing element.
        internal static Value AtEnd(Value source, Value index, OutcomeTypeDef optional, TypeId result)
        {
            var tag = (TagValue)index.Object!;
            if (source.TypeId != TypeId.String)
            {
                long offset = tag.Content.Data.Int;
                int count = ListValue.Of(source).Items.Count;
                return ListValue.At(source, offset >= 0 && offset < count ? count - 1 - offset : -1, optional, result);
            }
            var s = StringTypeDef.GetValue(source);
            int position = FromEnd(s, tag);
            return Value.FromObject(position < 0 ? new TagValue(optional.Missing, Value.Void)
                : new TagValue(optional.Ok, TextFunctions.ReadCode(s, position)), result);
        }

        public static Value Slice(Value source, Value range)
        {
            var r = RangeValue.Of(range);
            return Slice(source, Value.FromInt(r.Start), Value.FromInt(r.End), r.IsEndIncluded);
        }

        public static Value Slice(Value source, Value start, Value end, bool included)
        {
            var (first, last) = FindBounds(source, start, end, included);
            return source.Object switch
            {
                string text => Value.FromString(text[first..last]),
                BytesValue bytes => bytes.Slice(first, last - first),
                _ => ListValue.Part(source, first, last - first)
            };
        }

        /// <returns>Positions of the slice, the last one being excluded</returns>
        private static (int First, int Last) FindBounds(Value source, Value start, Value end, bool included)
        {
            var text = source.Object as string;
            int Position(Value index) => text != null ? TextPosition(text, index, !included)
                : Resolve(index, (source.Object as BytesValue)?.Content.Length ?? ListValue.Of(source).Items.Count, !included);

            int first = Position(start);
            int last = Position(end);
            if (last < first)
                throw new RunException("The end of the slice is before its start.");
            if (included)
                last += text == null ? 1 : TextFunctions.CodeLength(text, last);
            return (first, last);
        }

        /// <summary>
        /// Puts other elements in a slice of a list or of bytes. Its size stays the same, so what follows does not move.
        /// </summary>
        internal static Value WriteSlice(Value target, Value start, Value end, bool included, Value elements)
        {
            var (first, last) = FindBounds(target, start, end, included);
            var given = (elements.Object as BytesValue)?.Content.Length ?? ListValue.Of(elements).Items.Count;
            if (given != last - first)
                throw new RunException($"The size of a slice cannot change: it is {last - first} but there {(given == 1 ? "is" : "are")} {given} to put in it.");

            if (target.Object is BytesValue bytes)
            {
                bytes = bytes.ToModifiable();
                bytes.SetBytes(first, BytesValue.Of(elements));
                return Value.FromObject(bytes, target.TypeId);
            }
            var list = ListValue.Of(target).ToModifiable();
            var items = ListValue.Of(elements).Items;
            for (int i = 0; i < items.Count; i++)
                list.SetItem(first + i, items[i].Share());
            return Value.FromObject(list, target.TypeId);
        }

        internal static Value WriteByte(Value target, Value index, Value number)
        {
            var bytes = BytesValue.Of(target).ToModifiable();
            bytes.SetByte(Resolve(index, bytes.Content.Length, allowEnd: false), number);
            return Value.FromObject(bytes, target.TypeId);
        }
    }
}
