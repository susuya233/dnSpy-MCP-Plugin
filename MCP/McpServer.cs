using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using dnSpy.Contracts.Documents.Tabs;

namespace AICodeAnnotator.MCP
{
    [Export]
    public sealed class McpServer : IDisposable
    {
        private HttpListener? _listener;
        private CancellationTokenSource? _cts;
        private Task? _serverTask;
        private readonly object _lock = new object();

        public const int DefaultPort = 13338;
        public bool IsRunning { get; private set; }
        public int Port { get; private set; } = DefaultPort;

        [Import]
        public IDocumentTabService DocumentTabService { get; set; } = null!;

        private McpHandler? _handler;

        public event Action<string>? OnLog;

        private void Log(string message) => OnLog?.Invoke($"[MCP] {message}");

        public void Start(int port = DefaultPort)
        {
            lock (_lock)
            {
                if (IsRunning) return;

                Port = port;
                _handler = new McpHandler(DocumentTabService);

                try
                {
                    _listener = new HttpListener();
                    _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
                    _listener.Start();

                    _cts = new CancellationTokenSource();
                    _serverTask = Task.Run(() => ServerLoop(_cts.Token));

                    IsRunning = true;
                    Log($"Server started on http://127.0.0.1:{port}/");
                }
                catch (Exception ex)
                {
                    Log($"Failed to start: {ex.Message}");
                    Stop();
                }
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (!IsRunning) return;
                _cts?.Cancel();
                _listener?.Stop();
                _listener?.Close();
                _listener = null;
                IsRunning = false;
                Log("Server stopped");
            }
        }

        private async Task ServerLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context));
                }
                catch (HttpListenerException) when (ct.IsCancellationRequested) { break; }
                catch (ObjectDisposedException) { break; }
                catch { }
            }
        }

        private async Task HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

            try
            {
                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                    response.Close();
                    return;
                }

                var path = request.Url?.AbsolutePath ?? "/";
                string responseText;
                string contentType = "application/json";

                switch (path.ToLowerInvariant())
                {
                    case "/":
                    case "/index.html":
                        responseText = WebPages.GetIndexPage(Port);
                        contentType = "text/html; charset=utf-8";
                        break;

                    case "/config.html":
                        responseText = WebPages.GetConfigPage(Port);
                        contentType = "text/html; charset=utf-8";
                        break;

                    case "/dangerous.html":
                        responseText = WebPages.GetDangerousPage(Port);
                        contentType = "text/html; charset=utf-8";
                        break;

                    case "/types.html":
                        responseText = WebPages.GetTypesPage(Port);
                        contentType = "text/html; charset=utf-8";
                        break;

                    case "/mcp":
                        responseText = await HandleMcp(request);
                        break;

                    case "/status":
                        responseText = JsonSerializer.Serialize(new { status = "running", server = "dnSpy MCP Server", version = "1.0.0" });
                        break;

                    case "/tools":
                        responseText = JsonSerializer.Serialize(_handler?.GetToolsList() ?? new object());
                        break;

                    case "/api/metadata":
                        responseText = _handler?.HandleRequest(new JsonRpcRequest { method = "get_metadata", id = 1 }) ?? "{}";
                        break;

                    case "/api/types":
                        responseText = _handler?.HandleRequest(new JsonRpcRequest { method = "list_types", id = 1 }) ?? "{}";
                        break;

                    case "/api/dangerous":
                        responseText = _handler?.HandleRequest(new JsonRpcRequest { method = "find_dangerous_calls", id = 1 }) ?? "{}";
                        break;

                    case "/api/current":
                        responseText = _handler?.HandleRequest(new JsonRpcRequest { method = "get_current_code", id = 1 }) ?? "{}";
                        break;

                    default:
                        response.StatusCode = 404;
                        responseText = "{\"error\": \"Not found\"}";
                        break;
                }

                response.ContentType = contentType;
                var buffer = Encoding.UTF8.GetBytes(responseText);
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                var error = JsonSerializer.Serialize(new { error = ex.Message });
                var buffer = Encoding.UTF8.GetBytes(error);
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            }
            finally
            {
                response.Close();
            }
        }

        private async Task<string> HandleMcp(HttpListenerRequest request)
        {
            if (request.HttpMethod != "POST")
                return JsonSerializer.Serialize(new { error = "POST required" });

            using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
            var body = await reader.ReadToEndAsync();

            try
            {
                var rpcRequest = JsonSerializer.Deserialize<JsonRpcRequest>(body);
                if (rpcRequest == null)
                    return JsonSerializer.Serialize(new { error = "Invalid request" });
                return _handler?.HandleRequest(rpcRequest) ?? "{\"error\": \"Handler not ready\"}";
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { jsonrpc = "2.0", error = new { code = -32700, message = ex.Message }, id = (object?)null });
            }
        }

        public void Dispose() => Stop();
    }

    public class JsonRpcRequest
    {
        public string jsonrpc { get; set; } = "2.0";
        public string method { get; set; } = "";
        public System.Text.Json.JsonElement? @params { get; set; }
        public object? id { get; set; }
    }
}
