using System.Text;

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
            var remaining = new Stack<(Value Left, Value Right)>();
            remaining.Push((left, right));
            while (remaining.TryPop(out var pair))
            {
                var (a, b) = pair;
                if (a.IsReference && ReferenceEquals(a.Object, b.Object))
                    continue;
                if (a.Object is PropertyValue && b.Object is PropertyValue)
                    continue; // it is calculated from the other fields, which are compared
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
                    case PropertyValue:
                        break;
                    case FunctionValue:
                        throw new RunException("Functions cannot be compared.");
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
            if (a.TypeId != b.TypeId && (a.Object is not FunctionValue || b.Object is not FunctionValue))
                return false;
            return a.TypeId switch
            {
                TypeId.Bool => a.Data.Bool == b.Data.Bool,
                TypeId.Int or TypeId.Codepoint => a.Data.Int == b.Data.Int,
                TypeId.Float => Number.AreEqual(a.Data.Float, b.Data.Float),
                TypeId.Decimal or TypeId.Percent or TypeId.Angle => DecimalNumber.AreEqual(a, b),
                TypeId.String => StringTypeDef.GetValue(a) == StringTypeDef.GetValue(b),
                TypeId.Range => RangeValue.Of(a) == RangeValue.Of(b),
                TypeId.Picture => a.Object!.Equals(b.Object),
                _ when a.Object is FunctionValue => throw new RunException("Functions cannot be compared."),
                _ => throw new NotSupportedException()
            };
        }

        /// <summary>
        /// Text as in the source code: "#tag a", "(a, b)", "[a, b]", "[a -> b]", "{. x = a }"
        /// </summary>
        public static string ToText(Value nested)
        {
            var result = new StringBuilder();
            var remaining = new Stack<object>(); // text or value
            remaining.Push(nested);
            while (remaining.TryPop(out var item))
            {
                if (item is not Value value)
                    result.Append(item);
                else if (value.Object is TagValue tag)
                {
                    result.Append('#').Append(tag.Tag.Name);
                    if (tag.Tag.HasContent)
                    {
                        PushTagContent(remaining, tag.Content);
                        remaining.Push(" ");
                    }
                }
                else if (value.Object is RecordValue record)
                {
                    result.Append("{. ");
                    // the calculated fields are not data
                    var stored = Enumerable.Range(0, record.Items.Length).Where(i => record.Items[i].Object is not PropertyValue).ToArray();
                    PushItems(remaining, [.. stored.Select(i => record.Items[i])], " }", [.. stored.Select(i => record.FieldNames[i])]);
                }
                else if (value.Object is TupleValue tuple)
                {
                    result.Append('(');
                    PushItems(remaining, tuple.Items, ")");
                }
                else if (value.Object is ListValue list)
                {
                    result.Append('[');
                    PushItems(remaining, list.Items, "]");
                }
                else if (value.Object is DictionaryValue dictionary)
                {
                    remaining.Push("]");
                    for (int i = dictionary.Count - 1; i >= 0; i--)
                    {
                        remaining.Push(dictionary.Values[i]);
                        remaining.Push(" -> ");
                        remaining.Push(dictionary.Keys[i]);
                        if (i > 0)
                            remaining.Push(", ");
                    }
                    remaining.Push("[");
                }
                else
                    result.Append(SimpleValueToText(value));
            }
            return result.ToString();
        }

        private static void PushItems(Stack<object> remaining, IReadOnlyList<Value> items, string end, 
            string[]? names = null)
        {
            remaining.Push(end);
            for (int i = items.Count - 1; i >= 0; i--)
            {
                remaining.Push(items[i]);
                if (names != null)
                    remaining.Push(names[i] + " = ");
                if (i > 0)
                    remaining.Push(", ");
            }
        }

        private static void PushTagContent(Stack<object> remaining, Value value)
        {
            var brackets = value.Object is TagValue { Tag.HasContent: true } or RangeValue
                || value.TypeId is TypeId.Int or TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle && value.ToString().StartsWith('-');
            if (brackets)
                remaining.Push(")");
            remaining.Push(value);
            if (brackets)
                remaining.Push("(");
        }

        private static string SimpleValueToText(Value value)
            => value.TypeId is TypeId.String or TypeId.Codepoint ? StringTypeDef.Escape(value.ToString()) : value.ToString();
    }
}
