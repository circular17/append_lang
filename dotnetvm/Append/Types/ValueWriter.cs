using System.Text;
using Append.AST;
using Append.Parsing;

namespace Append.Types
{
    /// <summary>
    /// Writes a value as in the source code: "#tag a", "(a, b)", "[a, b]", "[a -> b]", "{. x = a }".
    /// It is done without recursion, as values can be nested very deeply.
    /// </summary>
    /// <param name="types">If it is given, writes also the calculated fields and the types of the functions</param>
    /// <param name="type">Type that the value has in the program, which tells what is calculated</param>
    internal class ValueWriter(Value nested, TypeManager? types = null, TypeId type = TypeId.None)
    {
        /// <summary>
        /// Calculated fields can give records having calculated fields, without end
        /// </summary>
        public const int MaxDepth = 3;
        private int _depth;
        private record EndOfCalculation;
        private record Item(Value Value, TypeId Type);
        private record Calculation(Value Record, ASTFunction Function);

        /// <summary>
        /// Texts, values and fields to calculate
        /// </summary>
        private readonly Stack<object> _remaining = new([new Item(nested, type)]);
        private readonly StringBuilder _text = new();

        public string Text => _text.ToString();

        /// <summary>
        /// Gives the result of the calculation that was asked by <see cref="Continue"/>
        /// </summary>
        public void AddCalculated(Value value, TypeId type) => _remaining.Push(new Item(value, type));

        /// <summary>
        /// Writes until the end or until a field needs to be calculated
        /// </summary>
        /// <returns>Record and function to apply to it, or null at the end</returns>
        public (Value Record, ASTFunction Function)? Continue()
        {
            while (_remaining.TryPop(out var next))
            {
                if (next is EndOfCalculation)
                    _depth--;
                else if (next is Calculation calculation)
                {
                    if (_depth == MaxDepth)
                        _text.Append("...");
                    else
                    {
                        _depth++;
                        _remaining.Push(new EndOfCalculation());
                        return (calculation.Record, calculation.Function);
                    }
                }
                else if (next is Item item)
                    Write(item.Value, item.Type);
                else
                    _text.Append(next);
            }
            return null;
        }

        private void Write(Value value, TypeId type)
        {
            // in a choice, the value tells its type
            var definition = types == null || type == TypeId.None ? null : types.GetTypeDef(type);
            if (definition is TagTypeDef && value.Object is not TagValue)
                definition = types!.GetTypeDef(type = value.TypeId);
            TypeId TypeOf(int index) => definition == null ? TypeId.None : definition.Parameters[index];

            if (value.Object is TagValue tag)
            {
                _text.Append('#').Append(tag.Tag.Name);
                if (tag.Tag.HasContent)
                {
                    PushTagContent(tag);
                    _remaining.Push(" ");
                }
            }
            else if (value.Object is RecordValue record)
            {
                _text.Append("{. ");
                var calculations = definition is RecordTypeDef recordType ? recordType.Calculations : [];
                PushItems([.. record.Items.Select((item, i) => new Item(item, TypeOf(i))), .. calculations.Select(c => new Calculation(value, c))], " }", 
                    [.. record.FieldNames.Select(n => Tokenizer.ToName(n) + " = "), .. calculations.Select(c => Tokenizer.ToName(c.Name) + " => ")]);
            }
            else if (value.Object is TupleValue tuple)
            {
                _text.Append('(');
                PushItems([.. tuple.Items.Select((item, i) => new Item(item, TypeOf(i)))], ")");
            }
            else if (value.Object is ListValue list)
            {
                _text.Append('[');
                PushItems([.. list.Items.Select(item => new Item(item, TypeOf(0)))], "]");
            }
            else if (value.Object is DictionaryValue dictionary)
            {
                _remaining.Push("]");
                for (int i = dictionary.Count - 1; i >= 0; i--)
                {
                    _remaining.Push(new Item(dictionary.Values[i], TypeOf(1)));
                    _remaining.Push(" -> ");
                    _remaining.Push(new Item(dictionary.Keys[i], TypeOf(0)));
                    if (i > 0)
                        _remaining.Push(", ");
                }
                _remaining.Push("[");
            }
            else if (value.Object is FunctionValue && definition != null)
                _text.Append(ModuleName.RemovePrefixes(definition.Name));
            else
                _text.Append(SimpleValueToText(value));
        }

        private void PushItems(object[] items, string end, string[]? names = null)
        {
            _remaining.Push(end);
            for (int i = items.Length - 1; i >= 0; i--)
            {
                _remaining.Push(items[i]);
                if (names != null)
                    _remaining.Push(names[i]);
                if (i > 0)
                    _remaining.Push(", ");
            }
        }

        private void PushTagContent(TagValue tag)
        {
            var value = tag.Content;
            var brackets = value.Object is TagValue { Tag.HasContent: true } or RangeValue or BytesValue
                || value.TypeId is TypeId.Int or TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle && value.ToString().StartsWith('-');
            if (brackets)
                _remaining.Push(")");
            _remaining.Push(new Item(value, tag.Tag.ContentType));
            if (brackets)
                _remaining.Push("(");
        }

        private static string SimpleValueToText(Value value)
            => value.TypeId is TypeId.String or TypeId.Codepoint ? StringTypeDef.Escape(value.ToString())
                : value.Object is BytesValue bytes ? bytes.ToLiteral() : value.ToString();
    }
}
