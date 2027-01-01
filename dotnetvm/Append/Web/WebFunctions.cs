using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Append.AST;
using Append.Types;

namespace Append.Web
{
    /// <summary>
    /// Functions "serve" and "fillHtml" of the language. They are declared in stdlib/web.ap, with their types.
    /// </summary>
    internal static class WebFunctions
    {
        public const string Serve = "serve";
        public const string Fill = "fillHtml";

        /// <summary>
        /// Implementation of the native function
        /// </summary>
        public static Func<ASTNode[], ASTNode> Bind(TypeManager types, TypeId requestType, OutcomeTypeDef result, TypeId resultType)
        {
            var makeRequest = MakeConverter(types, requestType);
            return p => new ASTServe(p, makeRequest, result, resultType);
        }

        /// <summary>
        /// Starts a server, or gives the reason why it is not possible
        /// </summary>
        public static WebServer? Open(Value port, out string error)
        {
            error = "";
            var number = port.Data.Int;
            if (number is not (>= 1 and <= 65535))
            {
                error = $"A port goes from 1 to 65535, but it is {port}.";
                return null;
            }
            try
            {
                return new WebServer((int)number);
            }
            catch (Exception e) when (e is HttpListenerException or SocketException)
            {
                // codes of Windows, of Linux and macOS, and of .NET when it is the same program
                error = e is SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse } or HttpListenerException { ErrorCode: 32 or 183 or 98 or 48 or 400 } ? $"The port {number} is already used." 
                    : $"The port {number} cannot be used: {e.Message}";
                return null;
            }
        }

        private static Func<WebRequest, Value> MakeConverter(TypeManager types, TypeId requestType)
        {
            var methods = (TagTypeDef)types.GetTypeDef(requestType);

            return request =>
            {
                var tag = methods.FindTag(request.Method.ToLowerInvariant())!;
                var record = (RecordTypeDef)types.GetTypeDef(tag.ContentType);
                var content = new RecordValue(record.FieldNames, [.. record.FieldNames.Zip(record.FieldTypes, (name, type) => name switch
                {
                    "path" => Value.FromObject(new ListValue([.. request.Path.Select(Value.FromString)]), type),
                    "query" => ToDictionary(request.Query, type),
                    "body" => Value.FromString(request.Body),
                    "form" => ToDictionary(request.Form, type),
                    _ => throw new NotSupportedException(name)
                })]);
                return Value.FromObject(new TagValue(tag, Value.FromObject(content, tag.ContentType)), requestType);
            };

            static Value ToDictionary((string Key, string Value)[] fields, TypeId type)
            {
                var dictionary = new DictionaryValue();
                foreach (var (key, value) in fields)
                    dictionary.Set(Value.FromString(key), Value.FromString(value));
                return Value.FromObject(dictionary, type);
            }
        }

        /// <summary>
        /// Replaces each name in braces of some HTML, without reading again what is inserted. A text is escaped, unlike HTML.
        /// </summary>
        public static Value FillHtml(Value html, Value values, Tag tag, TypeId type)
        {
            var dictionary = DictionaryValue.Of(values);
            var text = StringTypeDef.GetValue(html);
            if (dictionary.Keys.Select(StringTypeDef.GetValue).Except(FindPlaces(text)).FirstOrDefault() is string unused)
                throw new RunException(DescribeUnused(unused, isReplaced: false));
            var filled = _places.Replace(text, place =>
            {
                var name = place.Groups[1].Value;
                if (!dictionary.TryGet(Value.FromString(name), out var value))
                    throw new RunException(DescribeMissing(name) + $" Write for example: [\"{name}\" -> \"...\"]");
                return value.Object switch
                {
                    string text => EscapeHtml(text),
                    ListValue list => string.Concat(list.Items.Select(ReadHtml)),
                    TagValue => ReadHtml(value),
                    _ => EscapeHtml(value.ToString()) // number
                };
            });
            return Value.FromObject(new TagValue(tag, Value.FromString(filled)), type);

            static string ReadHtml(Value value) => StringTypeDef.GetValue(((TagValue)value.Object!).Content);
        }

        /// <summary>
        /// Names in braces
        /// </summary>
        public static string[] FindPlaces(string html) => [.. _places.Matches(html).Select(m => m.Groups[1].Value).Distinct()];

        public static string DescribeMissing(string name) => $"There is no value for {{{name}}} in the HTML.";

        /// <param name="isReplaced">Whether the name was in the text, but has been replaced before calling the function</param>
        public static string DescribeUnused(string name, bool isReplaced)
            => isReplaced ? $"Between quotes, {{{name}}} is replaced before '{Fill}', without protection. Write the HTML between '<<' and '>>'."
                : $"The value '{name}' is not used, as there is no {{{name}}} in the HTML.";

        private static readonly Regex _places = new(@"\{([\p{L}_]\w*)\}", RegexOptions.CultureInvariant);

        /// <summary>
        /// Text that is shown as it is in HTML, including in an attribute between quotes
        /// </summary>
        internal static string EscapeHtml(string text)
            => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

        /// <param name="value">Value of type "response"</param>
        public static WebResponse ReadResponse(Value value)
        {
            const string Plain = "text/plain";
            var tag = (TagValue)value.Object!;
            return tag.Tag.Name switch
            {
                "text" => new(200, Plain, Text()),
                "html" => new(200, "text/html", Text()),
                "json" => new(200, "application/json", Text()),
                "content" => ReadContent(((TupleValue)tag.Content.Object!).Items),
                "redirect" => new(303, Plain, "", EncodeAddress(Text())),
                "badRequest" => new(400, Plain, Text()),
                "notFound" => new(404, Plain, "Not found."),
                "error" => ReadError(((TupleValue)tag.Content.Object!).Items),
                _ => throw new NotSupportedException(tag.Tag.Name)
            };

            string Text() => StringTypeDef.GetValue(tag.Content);

            static WebResponse ReadContent(Value[] items)
            {
                var type = StringTypeDef.GetValue(items[0]);
                if (!MediaTypeHeaderValue.TryParse(type, out _) || type.Any(c => c is < ' ' or > '~'))
                    throw new RunException($"The type of a content is for example \"image/png\", but it is {StringTypeDef.Escape(type)}.");
                // it is sent while the program continues
                return new(200, type, BytesValue.Of(items[1].Share()).Content);
            }

            static WebResponse ReadError(Value[] items)
                => items[0].Data.Int is >= 400 and <= 599 and var status ? new((int)status, Plain, StringTypeDef.GetValue(items[1]))
                    : throw new RunException($"The number of an error goes from 400 to 599, but it is {items[0]}.");
        }

        /// <summary>
        /// Encodes the characters that are not possible in an address. The ones that are already encoded stay as they are.
        /// </summary>
        internal static string EncodeAddress(string address)
            => string.Concat(address.EnumerateRunes().Select(rune => rune.Value is > ' ' and < 127 ? rune.ToString() 
                : string.Concat(Encoding.UTF8.GetBytes(rune.ToString()).Select(b => $"%{b:X2}"))));
    }
}
