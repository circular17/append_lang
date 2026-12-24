using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Operations on values containing other values (tags and lists). They can be nested very deeply, 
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
                if (a.Object is TagValue x && b.Object is TagValue y)
                {
                    if (x.Tag != y.Tag)
                        return false;
                    for (int i = x.Values.Length - 1; i >= 0; i--)
                        remaining.Push((x.Values[i], y.Values[i]));
                }
                else if (a.Object is ListValue v && b.Object is ListValue w)
                {
                    if (v.Items.Count != w.Items.Count)
                        return false;
                    for (int i = v.Items.Count - 1; i >= 0; i--)
                        remaining.Push((v.Items[i], w.Items[i]));
                }
                else if (!AreSimpleValuesEqual(a, b))
                    return false;
            }
            return true;
        }

        private static bool AreSimpleValuesEqual(Value a, Value b)
        {
            return a.TypeId switch
            {
                TypeId.Bool => a.Data.Bool == b.Data.Bool,
                TypeId.Int => a.Data.Int == b.Data.Int,
                TypeId.Float => a.Data.Float == b.Data.Float,
                TypeId.String => StringTypeDef.GetValue(a) == StringTypeDef.GetValue(b),
                TypeId.Range => RangeValue.Of(a) == RangeValue.Of(b),
                _ when a.Object is FunctionValue => throw new RunException("Functions cannot be compared."),
                _ => throw new NotSupportedException()
            };
        }

        /// <summary>
        /// Text as in the source code: "#tag a; (#tag b)", "[a, b]"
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
                    for (int i = tag.Values.Length - 1; i >= 0; i--)
                    {
                        PushTagField(remaining, tag.Values[i]);
                        remaining.Push(i == 0 ? " " : "; ");
                    }
                }
                else if (value.Object is ListValue list)
                {
                    result.Append('[');
                    remaining.Push("]");
                    for (int i = list.Items.Count - 1; i >= 0; i--)
                    {
                        remaining.Push(list.Items[i]);
                        if (i > 0)
                            remaining.Push(", ");
                    }
                }
                else
                    result.Append(SimpleValueToText(value));
            }
            return result.ToString();
        }

        private static void PushTagField(Stack<object> remaining, Value value)
        {
            var brackets = value.Object is TagValue { Values.Length: > 0 } or RangeValue
                || value.TypeId is TypeId.Int or TypeId.Float && value.ToString().StartsWith('-');
            if (brackets)
                remaining.Push(")");
            remaining.Push(value);
            if (brackets)
                remaining.Push("(");
        }

        private static string SimpleValueToText(Value value)
            => value.TypeId == TypeId.String ? StringTypeDef.Escape(value.ToString()) : value.ToString();
    }
}
