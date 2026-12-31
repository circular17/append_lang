using System.Net;
using System.Net.Sockets;
using System.Text;
using Append.AST;
using Append.Types;

namespace Append.Web
{
    /// <summary>
    /// Function "serve" of the language. It is declared in stdlib/web.ap, with its types.
    /// </summary>
    internal static class WebFunctions
    {
        public const string Serve = "serve";

        /// <summary>
        /// Implementation of the native function
        /// </summary>
        /// <param name="answer">Type of the function that gives the response</param>
        public static Func<ASTNode[], ASTNode> Bind(TypeManager types, FunctionTypeDef answer, OutcomeTypeDef result, TypeId resultType)
        {
            var makeRequest = MakeConverter(types, answer.Parameters[0]);
            return p => new ASTServe(p[0], p[1], makeRequest, result, resultType);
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
            var record = (RecordTypeDef)types.GetTypeDef(requestType);
            var methods = (TagTypeDef)types.GetTypeDef(TypeOf("method"));

            return request => Value.FromObject(new RecordValue(record.FieldNames, [.. record.FieldNames.Select(name => name switch
            {
                "method" => Value.FromObject(new TagValue(methods.FindTag(request.Method.ToLowerInvariant())!, Value.Void), TypeOf(name)),
                "path" => Value.FromObject(new ListValue([.. request.Path.Select(Value.FromString)]), TypeOf(name)),
                "query" => ToDictionary(request.Query),
                "body" => Value.FromString(request.Body),
                _ => throw new NotSupportedException(name)
            })]), requestType);

            TypeId TypeOf(string field) => record.FieldTypes[Array.IndexOf(record.FieldNames, field)];

            Value ToDictionary((string Key, string Value)[] query)
            {
                var dictionary = new DictionaryValue();
                foreach (var (key, value) in query)
                    dictionary.Set(Value.FromString(key), Value.FromString(value));
                return Value.FromObject(dictionary, TypeOf("query"));
            }
        }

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
                "redirect" => new(303, Plain, "", EncodeAddress(Text())),
                "badRequest" => new(400, Plain, Text()),
                "notFound" => new(404, Plain, "Not found."),
                "error" => ReadError(((TupleValue)tag.Content.Object!).Items),
                _ => throw new NotSupportedException(tag.Tag.Name)
            };

            string Text() => StringTypeDef.GetValue(tag.Content);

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
