namespace Append.Types
{
    /// <summary>
    /// Operations on values containing other values (tags, tuples, records and lists). They can be nested very deeply, 
    /// as with linked lists, so they are browsed without recursion.
    /// </summary>
    internal static class NestedValue
    {
        public static bool AreEqual(Value left, Value right)
        {
            // List searches can compare many scalar values without needing a traversal stack.
            if (left.TypeId is >= TypeId.Bool and <= TypeId.Angle or TypeId.String or TypeId.Range or TypeId.Drawing or TypeId.Bytes)
                return AreSimpleValuesEqual(left, right);

            var remaining = new Stack<(Value Left, Value Right)>();
            remaining.Push((left, right));
            while (remaining.TryPop(out var pair))
            {
                var (a, b) = pair;
                if (a.IsReference && ReferenceEquals(a.Object, b.Object))
                    continue;
                if (a.Object is TagValue x && b.Object is TagValue y)
                {
                    if (x.Tag != y.Tag)
                        return false;
                    if (x.Tag.HasContent)
                        remaining.Push((x.Content, y.Content));
                }
                else if (a.Object is TupleValue t && b.Object is TupleValue u)
                {
                    // a choice can contain different tuples and records
                    if (t.Items.Length != u.Items.Length || (t as RecordValue)?.FieldNames != (u as RecordValue)?.FieldNames)
                        return false;
                    for (int i = t.Items.Length - 1; i >= 0; i--)
                        remaining.Push((t.Items[i], u.Items[i]));
                }
                else if (a.Object is ListValue v && b.Object is ListValue w)
                {
                    if (v.Items.Count != w.Items.Count)
                        return false;
                    for (int i = v.Items.Count - 1; i >= 0; i--)
                        remaining.Push((v.Items[i], w.Items[i]));
                }
                else if (a.Object is DictionaryValue d && b.Object is DictionaryValue e)
                {
                    // the order does not matter
                    if (d.Count != e.Count)
                        return false;
                    for (int i = d.Count - 1; i >= 0; i--)
                        if (e.TryGet(d.Keys[i], out var other))
                            remaining.Push((d.Values[i], other));
                        else
                            return false;
                }
                else if (a.Object is FunctionValue f && b.Object is FunctionValue g)
                {
                    if (f.Definition != g.Definition)
                        return false;
                    // The same definition has the same capture slots. A frame can
                    // have gaps where an enclosing variable was not captured.
                    for (int depth = 0; depth < f.Frames.Length; depth++)
                        for (int i = 0; i < f.Frames[depth].Length; i++)
                            if (f.Frames[depth][i].TypeId != TypeId.None)
                                remaining.Push((f.Frames[depth][i], g.Frames[depth][i]));
                }
                else if (!AreSimpleValuesEqual(a, b))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Number that is the same for equal values, to find them quickly
        /// </summary>
        public static int GetHash(Value nested)
        {
            var hash = new HashCode();
            var remaining = new Stack<Value>();
            remaining.Push(nested);
            while (remaining.TryPop(out var value))
                switch (value.Object)
                {
                    case TagValue tag:
                        hash.Add(tag.Tag.Name);
                        if (tag.Tag.HasContent)
                            remaining.Push(tag.Content);
                        break;
                    case TupleValue tuple:
                        foreach (var item in tuple.Items)
                            remaining.Push(item);
                        break;
                    case ListValue list:
                        hash.Add(list.Items.Count);
                        foreach (var item in list.Items)
                            remaining.Push(item);
                        break;
                    case DictionaryValue dictionary:
                        hash.Add(dictionary.Count); // the order does not matter
                        break;
                    case FunctionValue function:
                        hash.Add(function.Definition);
                        foreach (var frame in function.Frames)
                            foreach (var captured in frame)
                                if (captured.TypeId != TypeId.None)
                                    remaining.Push(captured);
                        break;
                    case null:
                        hash.Add(value.TypeId switch
                        {
                            TypeId.Bool => value.Data.Bool ? 1 : 0,
                            TypeId.Float => value.Data.Float.GetHashCode(),
                            _ => value.Data.Int.GetHashCode()
                        });
                        break;
                    default:
                        hash.Add(value.Object);
                        break;
                }
            return hash.ToHashCode();
        }

        private static bool AreSimpleValuesEqual(Value a, Value b)
        {
            // a choice can contain values of different types
            if (a.TypeId != b.TypeId)
                return false;
            return a.TypeId switch
            {
                TypeId.Bool => a.Data.Bool == b.Data.Bool,
                TypeId.Int or TypeId.Codepoint => a.Data.Int == b.Data.Int,
                TypeId.Float => Number.AreEqual(a.Data.Float, b.Data.Float),
                TypeId.Decimal or TypeId.Percent or TypeId.Angle => DecimalNumber.AreEqual(a, b),
                TypeId.String => StringTypeDef.GetValue(a) == StringTypeDef.GetValue(b),
                TypeId.Range => RangeValue.Of(a) == RangeValue.Of(b),
                TypeId.Drawing or TypeId.Bytes => a.Object!.Equals(b.Object),
                _ => throw new NotSupportedException()
            };
        }

        /// <summary>
        /// Text as in the source code: "#tag a", "(a, b)", "[a, b]", "[a -> b]", "{. x = a }"
        /// </summary>
        public static string ToText(Value nested)
        {
            var writer = new ValueWriter(nested);
            writer.Continue();
            return writer.Text;
        }
    }
}
