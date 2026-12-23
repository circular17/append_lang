using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Value of a type with tags. Values can be nested very deeply, as with linked lists,
    /// so they are browsed without recursion.
    /// </summary>
    public class TagValue(Tag tag, Value[] values)
    {
        public Tag Tag { get; } = tag;
        public Value[] Values { get; } = values;

        public static bool AreEqual(Value left, Value right)
        {
            var remaining = new Stack<(Value Left, Value Right)>();
            remaining.Push((left, right));
            while (remaining.TryPop(out var pair))
            {
                var (a, b) = pair;
                if (a.Object is TagValue x && b.Object is TagValue y)
                {
                    if (x == y)
                        continue;
                    if (x.Tag != y.Tag)
                        return false;
                    for (int i = x.Values.Length - 1; i >= 0; i--)
                        remaining.Push((x.Values[i], y.Values[i]));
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
                _ => throw new NotSupportedException()
            };
        }

        /// <summary>
        /// Text as in the source code: "#tag a; (#tag b)"
        /// </summary>
        public override string ToString()
        {
            var result = new StringBuilder();
            var remaining = new Stack<object>(); // text or value
            remaining.Push(this);
            while (remaining.TryPop(out var item))
            {
                if (item is not TagValue tagValue)
                {
                    result.Append(item);
                    continue;
                }
                result.Append('#').Append(tagValue.Tag.Name);
                for (int i = tagValue.Values.Length - 1; i >= 0; i--)
                {
                    var value = tagValue.Values[i];
                    if (value.Object is TagValue nested)
                    {
                        var brackets = nested.Values.Length > 0;
                        if (brackets)
                            remaining.Push(")");
                        remaining.Push(nested);
                        if (brackets)
                            remaining.Push("(");
                    }
                    else
                    {
                        var text = value.TypeId == TypeId.String ? 
                            StringTypeDef.Escape(value.ToString()) : value.ToString();
                        remaining.Push(text.StartsWith('-') ? $"({text})" : text);
                    }
                    remaining.Push(i == 0 ? " " : "; ");
                }
            }
            return result.ToString();
        }
    }
}
