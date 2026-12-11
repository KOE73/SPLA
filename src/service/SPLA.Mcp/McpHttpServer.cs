using System.Buffers;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SPLA.Domain.Interfaces;
using SPLA.Domain.Models;
using SPLA.Domain.Tools;

namespace SPLA.Mcp;

/// <summary>Configuration for the pure-BCL loopback <see cref="McpHttpServer"/>.</summary>
public sealed record McpHttpServerOptions
{
    /// <summary>Address to bind. Defaults to <see cref="IPAddress.Loopback"/> (<c>127.0.0.1</c>).</summary>
    public IPAddress BindAddress { get; init; } = IPAddress.Loopback;

    /// <summary>TCP port to bind. <c>0</c> (default) lets the OS assign an ephemeral free port.</summary>
    public int Port { get; init; } = 0;

    /// <summary>HTTP route path serving MCP <c>POST</c> requests. Defaults to <c>"/mcp"</c>.</summary>
    public string Path { get; init; } = "/mcp";

    /// <summary>Optional bearer token required in <c>Authorization: Bearer &lt;token&gt;</c>. Null = open on loopback.</summary>
    public string? BearerToken { get; init; }

    /// <summary>Maximum accepted HTTP request body size in bytes. Defaults to 16 MiB.</summary>
    public int MaxRequestBodyBytes { get; init; } = 16 * 1024 * 1024;

    /// <summary>Maximum allowed HTTP request header block in bytes. Defaults to 64 KiB.</summary>
    public int MaxHeaderBytes { get; init; } = 64 * 1024;

    /// <summary>Agent mode ceiling applied to tool executions.</summary>
    public AgentMode Mode { get; init; } = AgentMode.Agent;

    /// <summary>Optional call context template passed to each <see cref="McpStdioServer"/>.</summary>
    public ToolCallContext? Context { get; init; }

    /// <summary>Diagnostics sink passed to each <see cref="McpStdioServer"/>. Defaults to <see cref="TextWriter.Null"/>.</summary>
    public TextWriter? Log { get; init; }

    /// <summary>Optional project identity surfaced in <c>initialize</c>.</summary>
    public (string? Name, string? Workspace)? Project { get; init; }

    /// <summary>Optional <c>serverInfo.name</c> override; defaults to <c>"spla"</c>.</summary>
    public string? ServerName { get; init; }

    /// <summary>Optional <c>serverInfo.version</c> override.</summary>
    public string? ServerVersion { get; init; }
}

/// <summary>
/// Minimalist, pure-BCL Streamable HTTP (<c>POST /mcp</c>) loopback server over an <see cref="IToolHost"/>.
/// <para>
/// Uses <see cref="TcpListener"/> directly without <c>Microsoft.AspNetCore.App</c> or <c>http.sys</c>,
/// avoiding URL ACL permissions on Windows and supporting ephemeral port <c>0</c>, HTTP/1.1 keep-alive,
/// chunked request/SSE streaming, and <see cref="SocketsHttpHandler"/> out of the box.
/// </para>
/// </summary>
public sealed class McpHttpServer : IAsyncDisposable
{
    private readonly IToolHost _host;
    private readonly Func<IEnumerable<ToolDefinition>> _listTools;
    private readonly McpHttpServerOptions _options;
    private readonly string _normalizedPath;
    private readonly bool _enforceLoopbackHeaders;
    private readonly ConcurrentDictionary<Task, byte> _connections = new();
    private readonly object _lifecycleGate = new();

    private TcpListener? _listener;
    private CancellationTokenSource? _stopping;
    private Task? _acceptLoop;
    private int _boundPort = -1;
    private bool _disposed;

    public McpHttpServer(
        IToolHost host,
        Func<IEnumerable<ToolDefinition>>? listTools = null,
        McpHttpServerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
        _listTools = listTools ?? host.GetToolDefinitions;
        _options = options ?? new McpHttpServerOptions();

        if (_options.Port is < 0 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(options), "Port must be between 0 and 65535.");
        if (_options.MaxRequestBodyBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(options), "MaxRequestBodyBytes must be positive.");
        if (_options.MaxHeaderBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(options), "MaxHeaderBytes must be positive.");

        _normalizedPath = NormalizePath(_options.Path);
        _enforceLoopbackHeaders = IPAddress.IsLoopback(_options.BindAddress);
    }

    /// <summary>Starts a loopback MCP HTTP server immediately and returns the listening instance.</summary>
    public static McpHttpServer Start(
        IToolHost host,
        int port = 0,
        Func<IEnumerable<ToolDefinition>>? listTools = null,
        AgentMode mode = AgentMode.Agent,
        string? bearerToken = null,
        TextWriter? log = null)
        => Start(
            host,
            new McpHttpServerOptions
            {
                Port = port,
                BearerToken = bearerToken,
                Mode = mode,
                Log = log
            },
            listTools);

    /// <summary>Starts an MCP HTTP server with explicit <paramref name="options"/>.</summary>
    public static McpHttpServer Start(
        IToolHost host,
        McpHttpServerOptions options,
        Func<IEnumerable<ToolDefinition>>? listTools = null)
    {
        var server = new McpHttpServer(host, listTools, options);
        server.Start();
        return server;
    }

    /// <summary>True while the listener is actively accepting connections.</summary>
    public bool IsListening
    {
        get
        {
            lock (_lifecycleGate)
                return _listener is not null && !_disposed;
        }
    }

    /// <summary>Actual TCP port bound by the OS. Only available after <see cref="Start()"/>.</summary>
    public int Port
    {
        get
        {
            var port = Volatile.Read(ref _boundPort);
            return port >= 0
                ? port
                : throw new InvalidOperationException($"{nameof(McpHttpServer)} is not started.");
        }
    }

    /// <summary>Base HTTP origin URL (e.g. <c>http://127.0.0.1:54321</c>). Only available after <see cref="Start()"/>.</summary>
    public string BaseUrl
    {
        get
        {
            var host = _options.BindAddress.AddressFamily == AddressFamily.InterNetworkV6
                ? $"[{_options.BindAddress}]"
                : _options.BindAddress.ToString();
            return $"http://{host}:{Port}";
        }
    }

    /// <summary>Full MCP endpoint URL (e.g. <c>http://127.0.0.1:54321/mcp</c>).</summary>
    public string Url => BaseUrl + _normalizedPath;

    /// <summary>Binds the loopback TCP socket and begins accepting HTTP requests.</summary>
    public void Start()
    {
        lock (_lifecycleGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_listener is not null)
                throw new InvalidOperationException($"{nameof(McpHttpServer)} is already started.");

            var listener = new TcpListener(_options.BindAddress, _options.Port);
            listener.ExclusiveAddressUse = true;
            listener.Start();

            _listener = listener;
            Volatile.Write(ref _boundPort, ((IPEndPoint)listener.LocalEndpoint).Port);
            _stopping = new CancellationTokenSource();
            _acceptLoop = Task.Run(() => AcceptLoopAsync(listener, _stopping.Token), CancellationToken.None);
        }
    }

    /// <summary>Stops accepting new connections, cancels active requests, and awaits draining.</summary>
    public async Task StopAsync(CancellationToken ct = default)
    {
        TcpListener? listener;
        CancellationTokenSource? stopping;
        Task? acceptLoop;

        lock (_lifecycleGate)
        {
            listener = _listener;
            stopping = _stopping;
            acceptLoop = _acceptLoop;
            _listener = null;
            _stopping = null;
            _acceptLoop = null;
            Volatile.Write(ref _boundPort, -1);
        }

        if (stopping is not null)
        {
            try { await stopping.CancelAsync().ConfigureAwait(false); } catch (ObjectDisposedException) { }
        }

        listener?.Stop();

        var tasks = new List<Task>(_connections.Keys.Count + 1);
        if (acceptLoop is not null) tasks.Add(acceptLoop);
        tasks.AddRange(_connections.Keys);

        if (tasks.Count > 0)
        {
            try { await Task.WhenAll(tasks).WaitAsync(ct).ConfigureAwait(false); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch { /* connection teardown exceptions are isolated per socket */ }
        }

        stopping?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        lock (_lifecycleGate)
        {
            if (_disposed) return;
            _disposed = true;
        }

        await StopAsync().ConfigureAwait(false);
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { break; }
            catch (SocketException) { break; }
            catch (ObjectDisposedException) { break; }

            Task? connTask = null;
            connTask = Task.Run(async () =>
            {
                try { await ServeConnectionAsync(client, ct).ConfigureAwait(false); }
                finally { if (connTask is not null) _connections.TryRemove(connTask, out _); }
            }, CancellationToken.None);
            _connections[connTask] = 0;
        }
    }

    private async Task ServeConnectionAsync(TcpClient client, CancellationToken serverCt)
    {
        using var _ = client;
        client.NoDelay = true;

        var remoteIp = (client.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "loopback";
        await using var stream = client.GetStream();
        var reader = new BufferedSocketReader(stream);

        try
        {
            while (!serverCt.IsCancellationRequested)
            {
                var headerResult = await ReadHeadersAsync(reader, serverCt).ConfigureAwait(false);
                if (headerResult.IsEof) break;

                if (headerResult.ErrorStatusCode is { } parseError)
                {
                    await WriteSimpleResponseAsync(stream, parseError, closeConnection: true, extraHeaders: null, serverCt).ConfigureAwait(false);
                    break;
                }

                var req = headerResult.Headers!;
                var keepAlive = ShouldKeepAlive(req);

                if (_enforceLoopbackHeaders && !HasValidLoopbackHeaders(req))
                {
                    await WriteSimpleResponseAsync(stream, 403, closeConnection: true, extraHeaders: null, serverCt).ConfigureAwait(false);
                    break;
                }

                if (!IsAuthorized(req, _options.BearerToken))
                {
                    await WriteSimpleResponseAsync(stream, 401, closeConnection: true, extraHeaders: "WWW-Authenticate: Bearer\r\n", serverCt).ConfigureAwait(false);
                    break;
                }

                if (!string.Equals(req.Path, _normalizedPath, StringComparison.Ordinal))
                {
                    await WriteSimpleResponseAsync(stream, 404, closeConnection: true, extraHeaders: null, serverCt).ConfigureAwait(false);
                    break;
                }

                if (!string.Equals(req.Method, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    await WriteSimpleResponseAsync(stream, 405, closeConnection: true, extraHeaders: "Allow: POST\r\n", serverCt).ConfigureAwait(false);
                    break;
                }

                if (req.ExpectContinue)
                {
                    await stream.WriteAsync("HTTP/1.1 100 Continue\r\n\r\n"u8.ToArray(), serverCt).ConfigureAwait(false);
                    await stream.FlushAsync(serverCt).ConfigureAwait(false);
                }

                var bodyResult = await ReadBodyAsync(reader, req, _options.MaxRequestBodyBytes, serverCt).ConfigureAwait(false);
                if (bodyResult.ErrorStatusCode is { } bodyError)
                {
                    await WriteSimpleResponseAsync(stream, bodyError, closeConnection: true, extraHeaders: null, serverCt).ConfigureAwait(false);
                    break;
                }

                var acceptsSse = McpHttpHandler.AcceptsEventStreamAny(req.AcceptValues);
                var mcpServer = new McpStdioServer(
                    _host,
                    _listTools,
                    _options.Mode,
                    _options.Context,
                    _options.Log ?? TextWriter.Null,
                    source: $"mcp-http {remoteIp}",
                    project: _options.Project,
                    serverName: _options.ServerName,
                    serverVersion: _options.ServerVersion);

                using var requestCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
                ChunkedBodyStream? chunkedStream = null;
                var headersWritten = false;

                var result = await McpHttpHandler.HandlePostInternalAsync(
                    mcpServer,
                    bodyResult.BodyText!,
                    acceptsSse,
                    openEventStream: async ct =>
                    {
                        var responseHeaders = keepAlive
                            ? "HTTP/1.1 200 OK\r\nContent-Type: text/event-stream; charset=utf-8\r\nCache-Control: no-cache\r\nTransfer-Encoding: chunked\r\n\r\n"
                            : "HTTP/1.1 200 OK\r\nContent-Type: text/event-stream; charset=utf-8\r\nCache-Control: no-cache\r\nTransfer-Encoding: chunked\r\nConnection: close\r\n\r\n";

                        await stream.WriteAsync(Encoding.ASCII.GetBytes(responseHeaders), ct).ConfigureAwait(false);
                        await stream.FlushAsync(ct).ConfigureAwait(false);
                        headersWritten = true;
                        chunkedStream = new ChunkedBodyStream(stream);
                        return chunkedStream;
                    },
                    onFrame: null,
                    onStreamBroken: () =>
                    {
                        try { requestCts.Cancel(); } catch (ObjectDisposedException) { }
                    },
                    requestCts.Token).ConfigureAwait(false);

                if (result.Kind == McpHttpResultKind.EventStream)
                {
                    if (chunkedStream is not null)
                        await chunkedStream.WriteTerminatorAsync(requestCts.Token).ConfigureAwait(false);
                }
                else if (!headersWritten)
                {
                    switch (result.Kind)
                    {
                        case McpHttpResultKind.BadRequest:
                            await WriteSimpleResponseAsync(stream, 400, !keepAlive, extraHeaders: null, serverCt).ConfigureAwait(false);
                            break;
                        case McpHttpResultKind.Accepted:
                            await WriteSimpleResponseAsync(stream, 202, !keepAlive, extraHeaders: null, serverCt).ConfigureAwait(false);
                            break;
                        case McpHttpResultKind.Json:
                            await WriteJsonResponseAsync(stream, result.JsonBody!, !keepAlive, serverCt).ConfigureAwait(false);
                            break;
                    }
                }

                if (!keepAlive) break;
            }
        }
        catch (OperationCanceledException) { }
        catch (IOException) { }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task<HeaderReadResult> ReadHeadersAsync(BufferedSocketReader reader, CancellationToken ct)
    {
        using var headerBytes = new MemoryStream(512);
        var crlfMatch = 0;
        var lfMatch = 0;

        while (true)
        {
            var b = await reader.ReadByteAsync(ct).ConfigureAwait(false);
            if (b < 0)
                return headerBytes.Length == 0 ? HeaderReadResult.Eof : HeaderReadResult.Error(400);

            if (headerBytes.Length >= _options.MaxHeaderBytes)
                return HeaderReadResult.Error(431);

            headerBytes.WriteByte((byte)b);

            crlfMatch = (b, crlfMatch) switch
            {
                ('\r', 0 or 2) => crlfMatch + 1,
                ('\n', 1 or 3) => crlfMatch + 1,
                ('\r', _) => 1,
                _ => 0
            };

            lfMatch = b == '\n' ? lfMatch + 1 : (b == '\r' ? lfMatch : 0);

            if (crlfMatch == 4 || lfMatch == 2) break;
        }

        var raw = Encoding.Latin1.GetString(headerBytes.GetBuffer(), 0, (int)headerBytes.Length);
        var lines = raw.Split(["\r\n", "\n"], StringSplitOptions.None);
        if (lines.Length == 0) return HeaderReadResult.Error(400);

        var requestLine = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (requestLine.Length != 3 || !requestLine[2].StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
            return HeaderReadResult.Error(400);

        var method = requestLine[0];
        var target = requestLine[1];
        var queryIndex = target.IndexOf('?');
        var path = queryIndex >= 0 ? target[..queryIndex] : target;
        var httpVersion = requestLine[2];

        var acceptValues = new List<string>();
        string? host = null;
        string? origin = null;
        string? authorization = null;
        string? connection = null;
        string? transferEncoding = null;
        long? contentLength = null;
        var expectContinue = false;

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Length == 0) break;

            var colon = line.IndexOf(':');
            if (colon <= 0) return HeaderReadResult.Error(400);

            var name = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();

            if (name.Equals("Accept", StringComparison.OrdinalIgnoreCase))
                acceptValues.Add(value);
            else if (name.Equals("Host", StringComparison.OrdinalIgnoreCase))
                host = value;
            else if (name.Equals("Origin", StringComparison.OrdinalIgnoreCase))
                origin = value;
            else if (name.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                authorization = value;
            else if (name.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                connection = value;
            else if (name.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
                transferEncoding = value;
            else if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var len) || len < 0)
                    return HeaderReadResult.Error(400);
                contentLength = len;
            }
            else if (name.Equals("Expect", StringComparison.OrdinalIgnoreCase))
            {
                if (value.Contains("100-continue", StringComparison.OrdinalIgnoreCase))
                    expectContinue = true;
            }
        }

        return HeaderReadResult.Success(new ParsedHeaders(
            method, path, httpVersion, host, origin, authorization, connection,
            transferEncoding, contentLength, expectContinue, acceptValues));
    }

    private static async Task<BodyReadResult> ReadBodyAsync(
        BufferedSocketReader reader,
        ParsedHeaders headers,
        int maxBytes,
        CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(headers.TransferEncoding))
        {
            if (headers.ContentLength is not null)
                return BodyReadResult.Error(400);

            if (!headers.TransferEncoding.Contains("chunked", StringComparison.OrdinalIgnoreCase))
                return BodyReadResult.Error(400);

            using var decoded = new MemoryStream();
            while (true)
            {
                var sizeLine = await reader.ReadLineAsciiAsync(1024, ct).ConfigureAwait(false);
                if (sizeLine is null) return BodyReadResult.Error(400);

                var semi = sizeLine.IndexOf(';');
                var hexPart = (semi >= 0 ? sizeLine[..semi] : sizeLine).Trim();
                if (!int.TryParse(hexPart, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var chunkSize) || chunkSize < 0)
                    return BodyReadResult.Error(400);

                if (chunkSize == 0)
                {
                    // Drain optional trailing headers until empty line.
                    while (true)
                    {
                        var trailer = await reader.ReadLineAsciiAsync(4096, ct).ConfigureAwait(false);
                        if (trailer is null) return BodyReadResult.Error(400);
                        if (trailer.Length == 0) break;
                    }
                    break;
                }

                if (decoded.Length + chunkSize > maxBytes)
                    return BodyReadResult.Error(413);

                var chunk = ArrayPool<byte>.Shared.Rent(chunkSize);
                try
                {
                    if (!await reader.ReadExactAsync(chunk.AsMemory(0, chunkSize), ct).ConfigureAwait(false))
                        return BodyReadResult.Error(400);

                    decoded.Write(chunk, 0, chunkSize);

                    var terminator = await reader.ReadLineAsciiAsync(16, ct).ConfigureAwait(false);
                    if (terminator is null || terminator.Length != 0)
                        return BodyReadResult.Error(400);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(chunk);
                }
            }

            return BodyReadResult.Success(Encoding.UTF8.GetString(decoded.GetBuffer(), 0, (int)decoded.Length));
        }

        if (headers.ContentLength is { } len)
        {
            if (len > maxBytes) return BodyReadResult.Error(413);
            if (len == 0) return BodyReadResult.Success(string.Empty);

            var payload = new byte[(int)len];
            if (!await reader.ReadExactAsync(payload, ct).ConfigureAwait(false))
                return BodyReadResult.Error(400);

            return BodyReadResult.Success(Encoding.UTF8.GetString(payload));
        }

        return BodyReadResult.Success(string.Empty);
    }

    private static bool ShouldKeepAlive(ParsedHeaders headers)
    {
        if (headers.Connection is { } conn)
        {
            if (conn.Contains("close", StringComparison.OrdinalIgnoreCase)) return false;
            if (conn.Contains("keep-alive", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return string.Equals(headers.HttpVersion, "HTTP/1.1", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasValidLoopbackHeaders(ParsedHeaders headers)
    {
        if (!string.IsNullOrEmpty(headers.Host))
        {
            if (!Uri.TryCreate($"http://{headers.Host}", UriKind.Absolute, out var hostUri))
                return false;

            if (!IsLoopbackHost(hostUri.DnsSafeHost))
                return false;
        }

        if (!string.IsNullOrEmpty(headers.Origin))
        {
            if (!Uri.TryCreate(headers.Origin, UriKind.Absolute, out var originUri) || !originUri.IsLoopback)
                return false;
        }

        return true;
    }

    private static bool IsLoopbackHost(string host)
        => string.Equals(host, "127.0.0.1", StringComparison.Ordinal)
           || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
           || string.Equals(host, "::1", StringComparison.Ordinal);

    private static bool IsAuthorized(ParsedHeaders headers, string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return true;
        if (string.IsNullOrWhiteSpace(headers.Authorization)) return false;

        return headers.Authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
               && string.Equals(headers.Authorization["Bearer ".Length..].Trim(), token, StringComparison.Ordinal);
    }

    private static async Task WriteSimpleResponseAsync(
        Stream stream,
        int statusCode,
        bool closeConnection,
        string? extraHeaders,
        CancellationToken ct)
    {
        var connectionHeader = closeConnection ? "Connection: close\r\n" : string.Empty;
        var head = $"HTTP/1.1 {statusCode} {ReasonPhrase(statusCode)}\r\nContent-Length: 0\r\n{connectionHeader}{extraHeaders}\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    private static async Task WriteJsonResponseAsync(
        Stream stream,
        string jsonBody,
        bool closeConnection,
        CancellationToken ct)
    {
        var bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
        var connectionHeader = closeConnection ? "Connection: close\r\n" : string.Empty;
        var head =
            $"HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {bodyBytes.Length}\r\n{connectionHeader}\r\n";
        var headBytes = Encoding.ASCII.GetBytes(head);

        if (headBytes.Length + bodyBytes.Length <= 64 * 1024)
        {
            var combined = ArrayPool<byte>.Shared.Rent(headBytes.Length + bodyBytes.Length);
            try
            {
                headBytes.CopyTo(combined, 0);
                bodyBytes.CopyTo(combined, headBytes.Length);
                await stream.WriteAsync(combined.AsMemory(0, headBytes.Length + bodyBytes.Length), ct).ConfigureAwait(false);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(combined);
            }
        }
        else
        {
            await stream.WriteAsync(headBytes, ct).ConfigureAwait(false);
            await stream.WriteAsync(bodyBytes, ct).ConfigureAwait(false);
        }

        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    private static string ReasonPhrase(int statusCode) => statusCode switch
    {
        200 => "OK",
        202 => "Accepted",
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        405 => "Method Not Allowed",
        413 => "Content Too Large",
        431 => "Request Header Fields Too Large",
        _ => "Error"
    };

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/mcp";
        var trimmed = path.Trim();
        return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
    }

    private sealed record ParsedHeaders(
        string Method,
        string Path,
        string HttpVersion,
        string? Host,
        string? Origin,
        string? Authorization,
        string? Connection,
        string? TransferEncoding,
        long? ContentLength,
        bool ExpectContinue,
        List<string> AcceptValues);

    private readonly record struct HeaderReadResult(bool IsEof, int? ErrorStatusCode, ParsedHeaders? Headers)
    {
        public static HeaderReadResult Eof => new(true, null, null);
        public static HeaderReadResult Error(int code) => new(false, code, null);
        public static HeaderReadResult Success(ParsedHeaders headers) => new(false, null, headers);
    }

    private readonly record struct BodyReadResult(int? ErrorStatusCode, string? BodyText)
    {
        public static BodyReadResult Error(int code) => new(code, null);
        public static BodyReadResult Success(string text) => new(null, text);
    }

    /// <summary>Buffered byte reader over a socket stream so headers and body boundaries stay aligned across keep-alive requests.</summary>
    private sealed class BufferedSocketReader(Stream inner)
    {
        private readonly byte[] _buffer = new byte[8192];
        private int _pos;
        private int _len;

        public async ValueTask<int> ReadByteAsync(CancellationToken ct)
        {
            if (_pos >= _len)
            {
                _pos = 0;
                _len = await inner.ReadAsync(_buffer, ct).ConfigureAwait(false);
                if (_len == 0) return -1;
            }

            return _buffer[_pos++];
        }

        public async ValueTask<bool> ReadExactAsync(Memory<byte> destination, CancellationToken ct)
        {
            var offset = 0;
            while (offset < destination.Length)
            {
                if (_pos < _len)
                {
                    var available = Math.Min(_len - _pos, destination.Length - offset);
                    _buffer.AsMemory(_pos, available).CopyTo(destination[offset..]);
                    _pos += available;
                    offset += available;
                    continue;
                }

                var read = await inner.ReadAsync(destination[offset..], ct).ConfigureAwait(false);
                if (read == 0) return false;
                offset += read;
            }

            return true;
        }

        public async ValueTask<string?> ReadLineAsciiAsync(int maxLength, CancellationToken ct)
        {
            using var ms = new MemoryStream(64);
            while (true)
            {
                var b = await ReadByteAsync(ct).ConfigureAwait(false);
                if (b < 0) return null;
                if (b == '\n') break;
                if (b == '\r')
                {
                    var next = await ReadByteAsync(ct).ConfigureAwait(false);
                    if (next != '\n') return null;
                    break;
                }

                if (ms.Length >= maxLength) return null;
                ms.WriteByte((byte)b);
            }

            return Encoding.ASCII.GetString(ms.GetBuffer(), 0, (int)ms.Length);
        }
    }

    /// <summary>Emits HTTP/1.1 <c>Transfer-Encoding: chunked</c> frames for streamed SSE output.</summary>
    private sealed class ChunkedBodyStream(Stream inner) : Stream
    {
        private static readonly byte[] Crlf = "\r\n"u8.ToArray();
        private static readonly byte[] Terminator = "0\r\n\r\n"u8.ToArray();

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (buffer.IsEmpty) return;

            var prefix = Encoding.ASCII.GetBytes($"{buffer.Length:x}\r\n");
            var frame = ArrayPool<byte>.Shared.Rent(prefix.Length + buffer.Length + Crlf.Length);
            try
            {
                prefix.CopyTo(frame, 0);
                buffer.CopyTo(frame.AsMemory(prefix.Length));
                Crlf.CopyTo(frame, prefix.Length + buffer.Length);

                await inner.WriteAsync(frame.AsMemory(0, prefix.Length + buffer.Length + Crlf.Length), cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(frame);
            }
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override void Write(byte[] buffer, int offset, int count)
            => WriteAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();

        public async Task WriteTerminatorAsync(CancellationToken ct)
        {
            await inner.WriteAsync(Terminator, ct).ConfigureAwait(false);
            await inner.FlushAsync(ct).ConfigureAwait(false);
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
