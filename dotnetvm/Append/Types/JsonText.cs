using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Append.Types
{
    /// <summary>
    /// Correspondence between the types of the language and the values of JSON, see RFC 8259
    /// </summary>
    internal static class JsonText
    {
        /// <summary>
        /// Default limit of .NET. Values are read and written with recursive functions.
        /// </summary>
        public const int MaxDepth = 64;
        public const string NullTag = "null";

        /// <summary>
        /// Name of the kind of JSON value for a type that is not a choice, or null if there is none
        /// </summary>
        public static string? KindOf(TypeId type, TypeManager types) => type switch
        {
            TypeId.None or TypeId.Void => null,
            TypeId.Int or TypeId.Float or TypeId.Decimal => "number",
            TypeId.Bool => "bool",
            TypeId.String or TypeId.Codepoint => "string",
            _ => types.GetTypeDef(type) switch
            {
                ListTypeDef => "list",
                DictionaryTypeDef { KeyType: TypeId.String } => "object",
                RecordTypeDef => "object",
                TupleTypeDef => "list",
                _ => null
            }
        };

        public static bool IsNumber(TypeId type) => type is TypeId.Int or TypeId.Float or TypeId.Decimal;

        /// <summary>
        /// Tag "#null" of a choice like the type "json", or null if there is none
        /// </summary>
        public static Tag? FindNull(TagTypeDef choice) => choice.Tags.FirstOrDefault(t => t.Name == NullTag && !t.HasContent);

        public static bool IsOptional(TypeId type, TypeManager types) 
            => type != TypeId.None && types.GetTypeDef(type) is OutcomeTypeDef { Optional: true, CanFail: false };
    }

    /// <summary>
    /// Reads a JSON text according to a type. The defaults are the values of the fields that can be missing.
    /// </summary>
    internal class JsonReader(TypeManager types, Dictionary<(TypeId, string), Value> defaults)
    {
        private class MismatchException(string message) : Exception(message);

        /// <summary>
        /// Where the current value is, to describe an error: field names and indexes
        /// </summary>
        private readonly List<string> _path = [];

        public Value Read(string text, TypeId type, TypeId resultType)
        {
            string message;
            try
            {
                using var document = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = JsonText.MaxDepth });
                return OutcomeTypeDef.AsChoice(Read(document.RootElement, type), resultType);
            }
            catch (JsonException e)
            {
                message = text.Trim() == "" ? "The JSON text is empty." 
                    : IsTooDeep(text) ? $"The JSON text has more than {JsonText.MaxDepth} levels." : $"The JSON text is not valid at line {(e.LineNumber ?? 0) + 1}, column {ColumnOf(text, e)}.";
            }
            catch (MismatchException e)
            {
                var path = string.Concat(_path);
                message = (path == "" ? "" : path.TrimStart('.') + ": ") + e.Message;
            }
            var result = (OutcomeTypeDef)types.GetTypeDef(resultType);
            return Value.FromObject(new TagValue(result.Missing, Value.FromString(message)), resultType);
        }

        /// <summary>
        /// Whether the only problem of the text is its depth
        /// </summary>
        private static bool IsTooDeep(string text)
        {
            try
            {
                using var _ = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = int.MaxValue });
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// The position is given in bytes
        /// </summary>
        private static long ColumnOf(string text, JsonException e)
        {
            var line = text.Split('\n').ElementAtOrDefault((int)(e.LineNumber ?? 0)) ?? "";
            var bytes = Encoding.UTF8.GetBytes(line);
            return Encoding.UTF8.GetString(bytes, 0, (int)Math.Min(e.BytePositionInLine ?? 0, bytes.Length)).EnumerateRunes().Count() + 1;
        }

        private Value Read(JsonElement json, TypeId type)
        {
            var isNull = json.ValueKind == JsonValueKind.Null;
            switch (type)
            {
                case TypeId.Int or TypeId.Float or TypeId.Decimal when isNull:
                    return Number.FromName(Number.UndefinedName, type);
                case TypeId.Int or TypeId.Float or TypeId.Decimal when json.ValueKind == JsonValueKind.Number:
                    return ReadNumber(json, type);
                case TypeId.Bool when json.ValueKind is JsonValueKind.True or JsonValueKind.False:
                    return Value.FromBool(json.GetBoolean());
                case TypeId.String when json.ValueKind == JsonValueKind.String:
                    return Value.FromString(ReadString(json));
                case TypeId.Codepoint when json.ValueKind == JsonValueKind.String && CodepointTypeDef.TryParse(ReadString(json), out var codepoint):
                    return codepoint;
                case TypeId.Bool or TypeId.String or TypeId.Codepoint or TypeId.Int or TypeId.Float or TypeId.Decimal:
                    throw Mismatch(json, type);
            }

            switch (types.GetTypeDef(type))
            {
                case OutcomeTypeDef { CanFail: false } optional:
                    return Value.FromObject(isNull ? new TagValue(optional.Missing, Value.Void) 
                        : new TagValue(optional.Ok, Read(json, optional.ValueType)), type);

                case TagTypeDef choice:
                    if (isNull && JsonText.FindNull(choice) is Tag none)
                        return Value.FromObject(new TagValue(none, Value.Void), type);
                    var kind = json.ValueKind switch
                    {
                        JsonValueKind.Number => "number",
                        JsonValueKind.True or JsonValueKind.False => "bool",
                        JsonValueKind.String => "string",
                        JsonValueKind.Array => "list",
                        JsonValueKind.Object => "object",
                        _ => ""
                    };
                    var chosen = choice.Others.FirstOrDefault(o => JsonText.KindOf(o, types) == kind);
                    return chosen == TypeId.None ? throw Mismatch(json, type) : Read(json, chosen);

                case ListTypeDef list when json.ValueKind == JsonValueKind.Array:
                    return Value.FromObject(new ListValue(ReadItems(json, _ => list.ElementType)), type);

                case TupleTypeDef tuple when json.ValueKind == JsonValueKind.Array:
                    if (json.GetArrayLength() != tuple.ElementTypes.Length)
                        throw new MismatchException($"{tuple.ElementTypes.Length} values are needed but there are {json.GetArrayLength()}.");
                    return Value.FromObject(new TupleValue(ReadItems(json, i => tuple.ElementTypes[i])), type);

                case DictionaryTypeDef dictionary when json.ValueKind == JsonValueKind.Object:
                    var result = new DictionaryValue();
                    foreach (var property in json.EnumerateObject())
                        result.Set(Value.FromString(NameOf(property)), At(PathOf(NameOf(property)), property.Value, dictionary.ValueType));
                    return Value.FromObject(result, type);

                case RecordTypeDef record when json.ValueKind == JsonValueKind.Object:
                    return Value.FromObject(new RecordValue(record.FieldNames, ReadFields(json, record, type)), type);

                default:
                    throw Mismatch(json, type);
            }
        }

        private Value[] ReadItems(JsonElement json, Func<int, TypeId> typeOf)
        {
            var items = new Value[json.GetArrayLength()];
            var index = 0;
            foreach (var item in json.EnumerateArray())
            {
                items[index] = At($"[{index}]", item, typeOf(index));
                index++;
            }
            return items;
        }

        private Value[] ReadFields(JsonElement json, RecordTypeDef record, TypeId type)
        {
            var items = new Value[record.FieldNames.Length];
            var found = new bool[items.Length];
            foreach (var property in json.EnumerateObject())
                if (Array.IndexOf(record.FieldNames, NameOf(property)) is >= 0 and var index)
                {
                    items[index] = At(PathOf(record.FieldNames[index]), property.Value, record.FieldTypes[index]);
                    found[index] = true;
                }
            for (int i = 0; i < items.Length; i++)
                if (!found[i])
                    items[i] = ReadMissing(record, i, type);
            return items;
        }

        private Value ReadMissing(RecordTypeDef record, int index, TypeId type)
        {
            var fieldType = record.FieldTypes[index];
            if (defaults.TryGetValue((type, record.FieldNames[index]), out var value))
                return value.Share();
            if (JsonText.IsNumber(fieldType))
                return Number.FromName(Number.UndefinedName, fieldType);
            if (JsonText.IsOptional(fieldType, types))
                return Value.FromObject(new TagValue(((OutcomeTypeDef)types.GetTypeDef(fieldType)).Missing, Value.Void), fieldType);
            throw new MismatchException($"The field '{record.FieldNames[index]}' is missing.");
        }

        private Value At(string step, JsonElement json, TypeId type)
        {
            _path.Add(step);
            var value = Read(json, type);
            _path.RemoveAt(_path.Count - 1);
            return value;
        }

        private static string PathOf(string name) => "." + Parsing.Tokenizer.ToName(name);

        private Value ReadNumber(JsonElement json, TypeId type)
        {
            if (type == TypeId.Float)
                return json.TryGetDouble(out var number) && double.IsFinite(number) ? Value.FromFloat(number) : throw TooLarge();
            if (type == TypeId.Int && json.TryGetInt64(out var integer))
                return Number.IsFinite(integer) ? Value.FromInt(integer) : throw TooLarge();
            if (!json.TryGetDecimal(out var exact))
                throw TooLarge();
            if (type == TypeId.Decimal)
                return Value.FromDecimal(exact);
            // 5.0 and 5e2 are integers as well
            if (decimal.Truncate(exact) != exact)
                throw Mismatch(json, type);
            return Math.Abs(exact) < long.MaxValue ? Value.FromInt((long)exact) : throw TooLarge();

            MismatchException TooLarge() => new($"The number {Shorten(json.GetRawText())} is too large for the type {types.GetTypeDef(type).Name}.");
        }

        private static string ReadString(JsonElement json) => Decode(() => json.GetString()!);
        private static string NameOf(JsonProperty property) => Decode(() => property.Name);

        private static string Decode(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (InvalidOperationException) // half of a surrogate pair
            {
                throw new MismatchException("The text contains invalid characters.");
            }
        }

        private MismatchException Mismatch(JsonElement json, TypeId type)
        {
            var given = json.ValueKind switch
            {
                JsonValueKind.Array => "a list",
                JsonValueKind.Object => "an object",
                _ => Shorten(json.GetRawText())
            };
            return new($"A value of type {types.GetTypeDef(type).Name} is needed but there is {given}.");
        }

        private static string Shorten(string text) => text.Length <= 40 ? text : text[..(char.IsHighSurrogate(text[36]) ? 36 : 37)] + "...";
    }

    /// <summary>
    /// Writes a value in JSON, on one line
    /// </summary>
    internal class JsonWriter(TypeManager types)
    {
        // the text is not going to be put in HTML, so letters like "é" can stay as they are
        private static readonly JsonWriterOptions _options = new() 
        { 
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, 
            MaxDepth = JsonText.MaxDepth
        };

        private int _depth;

        public string Write(Value value, TypeId type)
        {
            var buffer = new ArrayBufferWriter<byte>();
            using (var writer = new Utf8JsonWriter(buffer, _options))
                Write(writer, value, type);
            return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }

        private void Write(Utf8JsonWriter writer, Value value, TypeId type)
        {
            if (types.GetTypeDef(type) is TagTypeDef and not OutcomeTypeDef && value.Object is not TagValue)
                type = value.TypeId; // in a choice, the value tells its type
            if (JsonText.IsNumber(type))
            {
                WriteNumber(writer, value);
                return;
            }
            switch (type)
            {
                case TypeId.Bool:
                    writer.WriteBooleanValue(value.Data.Bool);
                    return;
                case TypeId.String:
                    writer.WriteStringValue(StringTypeDef.GetValue(value));
                    return;
                case TypeId.Codepoint:
                    writer.WriteStringValue(new Rune((int)value.Data.Int).ToString());
                    return;
            }
            if (value.Object is TagValue tag)
            {
                if (!tag.Tag.HasContent)
                    writer.WriteNullValue();
                else if (Number.IsUndefined(tag.Content))
                    throw new RunException("undef cannot be written in JSON as an optional value, because it would be the same as #none.");
                else
                    Write(writer, tag.Content, tag.Tag.ContentType);
                return;
            }
            if (++_depth > JsonText.MaxDepth)
                throw new RunException($"The value cannot be written in JSON, as it has more than {JsonText.MaxDepth} levels.");
            switch (types.GetTypeDef(type))
            {
                case ListTypeDef list:
                    writer.WriteStartArray();
                    foreach (var item in ListValue.Of(value).Items)
                        Write(writer, item, list.ElementType);
                    writer.WriteEndArray();
                    break;

                case DictionaryTypeDef dictionary:
                    writer.WriteStartObject();
                    var content = DictionaryValue.Of(value);
                    for (int i = 0; i < content.Count; i++)
                    {
                        writer.WritePropertyName(StringTypeDef.GetValue(content.Keys[i]));
                        Write(writer, content.Values[i], dictionary.ValueType);
                    }
                    writer.WriteEndObject();
                    break;

                case RecordTypeDef record:
                    writer.WriteStartObject();
                    var fields = ((TupleValue)value.Object!).Items;
                    for (int i = 0; i < fields.Length; i++)
                    {
                        // without the field, reading gives the default value
                        if (IsMissing(fields[i], record.FieldTypes[i]) && record.Definition?.Defaults.Any(d => d.Name == record.FieldNames[i]) != true)
                            continue;
                        writer.WritePropertyName(record.FieldNames[i]);
                        Write(writer, fields[i], record.FieldTypes[i]);
                    }
                    writer.WriteEndObject();
                    break;

                case TupleTypeDef tuple:
                    writer.WriteStartArray();
                    for (int i = 0; i < tuple.ElementTypes.Length; i++)
                        Write(writer, ((TupleValue)value.Object!).Items[i], tuple.ElementTypes[i]);
                    writer.WriteEndArray();
                    break;
            }
            _depth--;
        }

        private bool IsMissing(Value value, TypeId type)
            => JsonText.IsNumber(type) && Number.IsUndefined(value) || JsonText.IsOptional(type, types) && value.Object is TagValue { Tag.HasContent: false };

        private static void WriteNumber(Utf8JsonWriter writer, Value value)
        {
            if (Number.IsUndefined(value))
                writer.WriteNullValue();
            else if (value.TypeId == TypeId.Float && double.IsFinite(value.Data.Float))
                writer.WriteNumberValue(value.Data.Float);
            else if (value.TypeId == TypeId.Int && Number.IsFinite(value.Data.Int) || value.TypeId == TypeId.Decimal && DecimalNumber.IsFinite(value))
                writer.WriteRawValue(value.ToString());
            else
                throw new RunException($"{value} cannot be written in JSON.");
        }
    }
}
