using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Append.Web
{
    /// <summary>
    /// Request that is waiting for an answer
    /// </summary>
    /// <param name="Path">Parts of the path, decoded</param>
    /// <param name="Form">Fields of the form that is in the body, or nothing</param>
    internal record WebRequest(HttpListenerContext Context, string Method, string[] Path, (string Key, string Value)[] Query, string Body, (string Key, string Value)[] Form)
    {
        /// <summary>
        /// Text to show when there is a problem
        /// </summary>
        public string Description => $"{Method} /{string.Join('/', Path)}";
    }

    internal record WebResponse(int Status, string ContentType, ReadOnlyMemory<byte> Body, string? Location = null)
    {
        public WebResponse(int status, string contentType, string text, string? location = null)
            : this(status, $"{contentType}; charset=utf-8", Encoding.UTF8.GetBytes(text), location) { }
    }

    /// <summary>
    /// Server that only accepts requests from this computer. They are received and answered in the background, 
    /// but the program takes them one by one.
    /// </summary>
    internal sealed class WebServer : IDisposable
    {
        public const int MaxBodySize = 10_000_000;
        private const int MaxWaitingCount = 1000;
        private static readonly TimeSpan _maxReceivingTime = TimeSpan.FromSeconds(30);
        private static readonly string[] _methods = ["GET", "POST", "PUT", "PATCH", "DELETE"];
        private static readonly UTF8Encoding _encoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        private readonly HttpListener _listener = new() { IgnoreWriteExceptions = true };
        private readonly BlockingCollection<WebRequest> _waiting = new(MaxWaitingCount);
        private volatile bool _isStopped;

        /// <summary>
        /// Writes what happens, separately from what the program writes
        /// </summary>
        internal static Action<string> Log { get; set; } = Console.Error.WriteLine;

        /// <summary>
        /// Called once a server is ready, with its port. It tells where it is, as the program then seems to do nothing.
        /// </summary>
        internal static Action<WebServer, int> OnStarted { get; set; } = (_, port) => Log($"http://localhost:{port}/ (Ctrl+C to stop)");

        /// <exception cref="HttpListenerException">The port cannot be used</exception>
        public WebServer(int port)
        {
            // with this name, a web site cannot reach the server by giving its own name to this computer
            _listener.Prefixes.Add($"http://localhost:{port}/");
            _listener.Start();
            _ = Task.Run(ReceiveAll);
            OnStarted(this, port);
        }

        public bool IsStopped => _isStopped;

        /// <summary>
        /// Stops waiting for requests. It can be called from another thread.
        /// </summary>
        public void Stop() => _isStopped = true;

        /// <summary>
        /// Next request, or null if there is none for the moment
        /// </summary>
        public WebRequest? Take(int milliseconds) => _waiting.TryTake(out var request, milliseconds) ? request : null;

        private async Task ReceiveAll()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    if (!_listener.IsListening)
                        return;
                    continue; // the client has gone
                }
                _ = Task.Run(() => Receive(context));
            }
        }

        private async Task Receive(HttpListenerContext context)
        {
            try
            {
                var (request, refusal) = await Read(context);
                if (request != null && !_waiting.TryAdd(request))
                    refusal = Refuse(503, "There are too many requests.");
                if (refusal != null)
                    await Send(context, refusal);
            }
            catch (Exception e) when (IsDisconnection(e))
            {
                context.Response.Abort();
            }
        }

        private static async Task<(WebRequest?, WebResponse?)> Read(HttpListenerContext context)
        {
            var method = context.Request.HttpMethod;
            if (method == "HEAD")
                method = "GET"; // the same without the content
            if (!_methods.Contains(method))
                return (null, Refuse(501, "This method is not available."));

            var url = context.Request.RawUrl ?? "/";
            var separator = url.IndexOf('?');
            var path = ReadPath(separator < 0 ? url : url[..separator]);
            if (path == null)
                return (null, Refuse(400, "This path is not valid."));

            var content = new MemoryStream();
            using var timeout = new CancellationTokenSource(_maxReceivingTime);
            var buffer = new byte[16384];
            while (await context.Request.InputStream.ReadAsync(buffer, timeout.Token) is > 0 and var count)
            {
                if (content.Length + count > MaxBodySize)
                    return (null, Refuse(413, "The content is too long."));
                content.Write(buffer, 0, count);
            }
            string body;
            try
            {
                body = _encoding.GetString(content.GetBuffer(), 0, (int)content.Length);
            }
            catch (DecoderFallbackException)
            {
                return (null, Refuse(400, "The content is not a text in UTF-8."));
            }
            // a form is written like a query
            var isForm = context.Request.ContentType?.Split(';')[0].Trim().Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) == true;
            return (new WebRequest(context, method, path, ReadQuery(separator < 0 ? "" : url[(separator + 1)..]), body, isForm ? ReadQuery(body) : []), null);
        }

        /// <summary>
        /// Splits the path before decoding it, so that a part can contain "/". A path cannot go to a parent folder,
        /// as the program could use it for a file.
        /// </summary>
        internal static string[]? ReadPath(string path)
        {
            string[] parts = [.. path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString)];
            return parts.Any(p => p.Contains('\0') || p.Split('/', '\\').Any(name => name is "." or "..")) ? null : parts;
        }

        internal static (string Key, string Value)[] ReadQuery(string query)
            => [.. query.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(field =>
            {
                var equal = field.IndexOf('=');
                return equal < 0 ? (Decode(field), "") : (Decode(field[..equal]), Decode(field[(equal + 1)..]));

                static string Decode(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));
            })];

        private static WebResponse Refuse(int status, string message) => new(status, "text/plain", message);

        /// <summary>
        /// Sends the answer in the background, as the client can be slow
        /// </summary>
        public static void Answer(WebRequest request, WebResponse response)
            => Task.Run(async () =>
            {
                try
                {
                    await Send(request.Context, response);
                }
                catch (Exception e) when (IsDisconnection(e))
                {
                    request.Context.Response.Abort();
                }
            });

        private static async Task Send(HttpListenerContext context, WebResponse response)
        {
            var target = context.Response;
            target.StatusCode = response.Status;
            target.ContentType = response.ContentType;
            target.Headers["X-Content-Type-Options"] = "nosniff"; // a text is never run as a page
            if (response.Location != null)
                target.Headers["Location"] = response.Location;
            target.ContentLength64 = response.Body.Length;
            if (context.Request.HttpMethod != "HEAD")
                await target.OutputStream.WriteAsync(response.Body);
            target.Close();
        }

        private static bool IsDisconnection(Exception e)
            => e is HttpListenerException or IOException or ObjectDisposedException or OperationCanceledException or InvalidOperationException;

        public void Dispose()
        {
            _isStopped = true;
            _listener.Close();
        }
    }
}
