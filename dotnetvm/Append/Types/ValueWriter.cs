using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Writes a value as in the source code: "#tag a", "(a, b)", "[a, b]", "[a -> b]", "{. x = a }".
    /// It is done without recursion, as values can be nested very deeply.
    /// </summary>
    /// <param name="nameOf">If it is given, writes also the calculated fields and the types of the functions</param>
    internal class ValueWriter(Value nested, Func<TypeId, string>? nameOf = null)
    {
        /// <summary>
        /// Calculated fields can give records having calculated fields, without end
        /// </summary>
        private const int MaxDepth = 3;
        private int _depth;
        private record EndOfCalculation;

        /// <summary>
        /// Texts, values and fields to calculate
        /// </summary>
        private readonly Stack<object> _remaining = new([nested]);
        private readonly StringBuilder _text = new();

        public string Text => _text.ToString();

        /// <summary>
        /// Gives the result of the calculation that was asked by <see cref="Continue"/>
        /// </summary>
        public void AddCalculated(Value value) => _remaining.Push(value);

        /// <summary>
        /// Writes until the end or until a field needs to be calculated
        /// </summary>
        /// <returns>Record and calculation of its field, or null at the end</returns>
        public (Value Record, PropertyValue Property)? Continue()
        {
            while (_remaining.TryPop(out var item))
            {
                if (item is EndOfCalculation)
                    _depth--;
                else if (item is (Value, PropertyValue))
                {
                    if (_depth == MaxDepth)
                        _text.Append("...");
                    else
                    {
                        _depth++;
                        _remaining.Push(new EndOfCalculation());
                        return ((Value, PropertyValue))item;
                    }
                }
                else if (item is not Value value)
                    _text.Append(item);
                else if (value.Object is TagValue tag)
                {
                    _text.Append('#').Append(tag.Tag.Name);
                    if (tag.Tag.HasContent)
                    {
                        PushTagContent(_remaining, tag.Content);
                        _remaining.Push(" ");
                    }
                }
                else if (value.Object is RecordValue record)
                {
                    _text.Append("{. ");
                    // the calculated fields are not data
                    var shown = Enumerable.Range(0, record.Items.Length).Where(i => nameOf != null || record.Items[i].Object is not PropertyValue).ToArray();
                    PushItems(_remaining, [.. shown.Select(i => record.Items[i].Object is PropertyValue property ? (value, property) : (object)record.Items[i])], 
                        " }", [.. shown.Select(i => record.FieldNames[i] + (record.Items[i].Object is PropertyValue ? " => " : " = "))]);
                }
                else if (value.Object is TupleValue tuple)
                {
                    _text.Append('(');
                    PushItems(_remaining, [.. tuple.Items], ")");
                }
                else if (value.Object is ListValue list)
                {
                    _text.Append('[');
                    PushItems(_remaining, [.. list.Items], "]");
                }
                else if (value.Object is DictionaryValue dictionary)
                {
                    _remaining.Push("]");
                    for (int i = dictionary.Count - 1; i >= 0; i--)
                    {
                        _remaining.Push(dictionary.Values[i]);
                        _remaining.Push(" -> ");
                        _remaining.Push(dictionary.Keys[i]);
                        if (i > 0)
                            _remaining.Push(", ");
                    }
                    _remaining.Push("[");
                }
                else if (value.Object is FunctionValue && nameOf != null)
                    _text.Append(nameOf(value.TypeId));
                else
                    _text.Append(SimpleValueToText(value));
            }
            return null;
        }

        private static void PushItems(Stack<object> remaining, object[] items, string end, 
            string[]? names = null)
        {
            remaining.Push(end);
            for (int i = items.Length - 1; i >= 0; i--)
            {
                remaining.Push(items[i]);
                if (names != null)
                    remaining.Push(names[i]);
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
