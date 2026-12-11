using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SPLA.Mcp;

/// <summary>Outcome of executing one HTTP <c>POST /mcp</c> JSON-RPC exchange.</summary>
public enum McpHttpResultKind
{
    /// <summary>Empty, non-JSON, or non-object request payload (HTTP 400).</summary>
    BadRequest,

    /// <summary>Notification or cancelled call with no JSON-RPC response body (HTTP 202 Accepted).</summary>
    Accepted,

    /// <summary>Single JSON-RPC response line ready to write as <c>application/json</c> (HTTP 200).</summary>
    Json,

    /// <summary>Streamable HTTP SSE response already written frame-by-frame to the output stream (HTTP 200).</summary>
    EventStream
}

/// <summary>Result of handling one MCP HTTP POST request.</summary>
public readonly record struct McpHttpResult(
    McpHttpResultKind Kind,
    string? JsonBody = null,
    string? Error = null)
{
    /// <summary>Standard HTTP status code matching <see cref="Kind"/>.</summary>
    public int StatusCode => Kind switch
    {
        McpHttpResultKind.BadRequest => 400,
        McpHttpResultKind.Accepted => 202,
        _ => 200
    };
}

/// <summary>
/// Transport-agnostic Streamable HTTP adapter for <see cref="McpStdioServer"/>.
/// <para>
/// Bridges a single HTTP <c>POST /mcp</c> payload onto <see cref="McpStdioServer.RunAsync"/> without
/// triggering premature EOF before a slow <c>tools/call</c> completes or finishes emitting progress
/// notifications. Shared by ASP.NET hosts (<c>SPLA.Service</c>) and embedded BCL hosts alike.
/// </para>
/// </summary>
public static class McpHttpHandler
{
    private const string EventStreamMediaType = "text/event-stream";

    /// <summary>Returns true when any <c>Accept</c> header value offers <c>text/event-stream</c>.</summary>
    public static bool AcceptsEventStreamAny(IEnumerable<string?>? acceptHeaders)
        => acceptHeaders is not null && acceptHeaders.Any(AcceptsEventStream);

    /// <summary>Returns true when an <c>Accept</c> header string offers <c>text/event-stream</c> (with non-zero quality).</summary>
    public static bool AcceptsEventStream(string? acceptHeader)
    {
        if (string.IsNullOrWhiteSpace(acceptHeader)) return false;

        foreach (var segment in acceptHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var semicolon = segment.IndexOf(';');
            var mediaType = (semicolon >= 0 ? segment[..semicolon] : segment).Trim();
            if (!string.Equals(mediaType, EventStreamMediaType, StringComparison.OrdinalIgnoreCase)) continue;

            if (semicolon < 0 || !IsZeroQuality(segment[(semicolon + 1)..]))
                return true;
        }

        return false;
    }

    private static bool IsZeroQuality(string parameters)
    {
        foreach (var param in parameters.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = param.IndexOf('=');
            if (eq <= 0) continue;
            var name = param[..eq].Trim();
            if (!string.Equals(name, "q", StringComparison.OrdinalIgnoreCase)) continue;
            if (double.TryParse(param[(eq + 1)..].Trim(), System.Globalization.CultureInfo.InvariantCulture, out var q) && q <= 0)
                return true;
        }

        return false;
    }

    /// <summary>Parses a single JSON-RPC request object and determines whether the caller expects a reply.</summary>
    public static bool TryParseRequest(
        string? requestBody,
        out JsonObject? request,
        out bool expectsReply,
        out JsonNode? requestId)
    {
        request = null;
        expectsReply = false;
        requestId = null;

        if (string.IsNullOrWhiteSpace(requestBody)) return false;

        try
        {
            if (JsonNode.Parse(requestBody) is not JsonObject obj) return false;
            request = obj;
            expectsReply = obj.TryGetPropertyValue("id", out requestId);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Executes one HTTP <c>POST</c> JSON-RPC payload against <paramref name="server"/>, writing
    /// streamed SSE events via <paramref name="openEventStream"/> when requested or returning a
    /// buffered JSON / 202 Accepted outcome otherwise.
    /// </summary>
    /// <param name="server">Per-request <see cref="McpStdioServer"/> instance.</param>
    /// <param name="requestBody">Raw HTTP POST body text.</param>
    /// <param name="acceptEventStream">True when the caller accepts <c>text/event-stream</c>.</param>
    /// <param name="openEventStream">Invoked once before the first SSE frame is written so callers like
    /// ASP.NET Core can set <c>Content-Type: text/event-stream</c> headers first. When null, falls back
    /// to buffered JSON.</param>
    /// <param name="onFrame">Optional callback invoked on every outgoing frame (progress ticks and final
    /// reply alike).</param>
    /// <param name="ct">Request cancellation token.</param>
    public static Task<McpHttpResult> HandlePostAsync(
        this McpStdioServer server,
        string requestBody,
        bool acceptEventStream,
        Func<CancellationToken, ValueTask<Stream>>? openEventStream = null,
        Action? onFrame = null,
        CancellationToken ct = default)
        => HandlePostInternalAsync(server, requestBody, acceptEventStream, openEventStream, onFrame, onStreamBroken: null, ct);

    /// <summary>
    /// Executes one HTTP <c>POST</c> JSON-RPC payload and writes either SSE events or the UTF-8 JSON
    /// response directly to <paramref name="output"/>.
    /// </summary>
    public static async Task<McpHttpResult> HandlePostAsync(
        this McpStdioServer server,
        string requestBody,
        bool acceptEventStream,
        Stream output,
        Action? onFrame = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(output);

        var result = await HandlePostInternalAsync(
            server,
            requestBody,
            acceptEventStream,
            _ => ValueTask.FromResult(output),
            onFrame,
            onStreamBroken: null,
            ct).ConfigureAwait(false);

        if (result.Kind == McpHttpResultKind.Json && result.JsonBody is { } json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await output.WriteAsync(bytes, ct).ConfigureAwait(false);
            await output.FlushAsync(ct).ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>
    /// Reads one UTF-8 HTTP <c>POST</c> JSON-RPC payload from <paramref name="requestBody"/> and writes
    /// either SSE events or the UTF-8 JSON response directly to <paramref name="output"/>.
    /// </summary>
    public static async Task<McpHttpResult> HandlePostAsync(
        this McpStdioServer server,
        Stream requestBody,
        bool acceptEventStream,
        Stream output,
        Action? onFrame = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requestBody);
        ArgumentNullException.ThrowIfNull(output);

        using var reader = new StreamReader(requestBody, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var bodyText = await reader.ReadToEndAsync(ct).ConfigureAwait(false);
        return await server.HandlePostAsync(bodyText, acceptEventStream, output, onFrame, ct).ConfigureAwait(false);
    }

    internal static async Task<McpHttpResult> HandlePostInternalAsync(
        McpStdioServer server,
        string requestBody,
        bool acceptEventStream,
        Func<CancellationToken, ValueTask<Stream>>? openEventStream,
        Action? onFrame,
        Action? onStreamBroken,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(server);

        if (!TryParseRequest(requestBody, out var request, out var expectsReply, out var requestId))
            return new McpHttpResult(McpHttpResultKind.BadRequest, Error: "Request body must be a JSON-RPC object.");

        // Normalize to one line so multi-line formatted POST bodies never confuse the line-oriented reader.
        var reader = new PendingLineReader(request!.ToJsonString());

        if (expectsReply && acceptEventStream && openEventStream is not null)
        {
            var bodyStream = await openEventStream(ct).ConfigureAwait(false);
            var sse = new SseWriter(bodyStream, requestId, onFrame, onStreamBroken);
            var runningSse = server.RunAsync(reader, sse, ct);

            var finishedSse = await Task.WhenAny(sse.FinalResponseWritten, runningSse).ConfigureAwait(false);
            var finalDelivered = finishedSse != runningSse;
            if (finalDelivered) await sse.FinalResponseWritten.ConfigureAwait(false);

            reader.SignalEof();
            await AwaitServerShutdownAsync(runningSse, finalDelivered).ConfigureAwait(false);

            return new McpHttpResult(McpHttpResultKind.EventStream);
        }

        var writer = new CapturingWriter(requestId, onFrame);
        var running = server.RunAsync(reader, writer, ct);

        string? responseLine = null;
        var delivered = false;
        if (expectsReply)
        {
            var finished = await Task.WhenAny(writer.ResponseWritten, running).ConfigureAwait(false);
            if (finished == running)
            {
                await running.ConfigureAwait(false);
            }
            else
            {
                responseLine = await writer.ResponseWritten.ConfigureAwait(false);
                delivered = true;
            }
        }

        reader.SignalEof();
        await AwaitServerShutdownAsync(running, delivered).ConfigureAwait(false);

        return responseLine is null
            ? new McpHttpResult(McpHttpResultKind.Accepted)
            : new McpHttpResult(McpHttpResultKind.Json, responseLine);
    }

    private static async Task AwaitServerShutdownAsync(Task running, bool responseAlreadyDelivered)
    {
        try
        {
            await running.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (responseAlreadyDelivered)
        {
            // A client closing the stream immediately after receiving the final response can race
            // teardown cancellation; the response has already been handed over.
        }
    }

    internal static bool IsFinalResponse(string? jsonLine, JsonNode? expectedId)
    {
        if (string.IsNullOrEmpty(jsonLine)) return false;

        try
        {
            if (JsonNode.Parse(jsonLine) is not JsonObject obj) return false;
            if (!obj.TryGetPropertyValue("id", out var id)) return false;

            return expectedId is null
                ? id is null
                : JsonNode.DeepEquals(id, expectedId);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Yields one line, then blocks until <see cref="SignalEof"/> so in-flight calls are not
    /// cancelled prematurely when the single request body has been consumed.</summary>
    private sealed class PendingLineReader(string line) : TextReader
    {
        private bool _sent;
        private readonly TaskCompletionSource _eof = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void SignalEof() => _eof.TrySetResult();

        public override async ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            if (!_sent)
            {
                _sent = true;
                return line;
            }

            if (_eof.Task.IsCompleted) return null;

            await _eof.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }
    }

    /// <summary>Captures the JSON-RPC response matching the request's id while ignoring progress frames.</summary>
    private sealed class CapturingWriter(JsonNode? requestId, Action? onFrame) : TextWriter
    {
        private readonly TaskCompletionSource<string?> _written =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override Encoding Encoding => Encoding.UTF8;

        public Task<string?> ResponseWritten => _written.Task;

        public override Task WriteLineAsync(string? value)
        {
            if (!string.IsNullOrEmpty(value)) onFrame?.Invoke();
            if (IsFinalResponse(value, requestId)) _written.TrySetResult(value);
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
            => WriteLineAsync(buffer.ToString());

        public override Task FlushAsync() => Task.CompletedTask;

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>Streams every JSON-RPC frame to the response body as an SSE <c>data:</c> event.</summary>
    private sealed class SseWriter(
        Stream body,
        JsonNode? requestId,
        Action? onFrame,
        Action? onStreamBroken) : TextWriter
    {
        private readonly TaskCompletionSource _finalResponseWritten =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly SemaphoreSlim _writeGate = new(1, 1);

        public override Encoding Encoding => Encoding.UTF8;

        public Task FinalResponseWritten => _finalResponseWritten.Task;

        public override async Task WriteLineAsync(string? value)
        {
            if (string.IsNullOrEmpty(value)) return;

            onFrame?.Invoke();

            var bytes = Encoding.UTF8.GetBytes(FormatSseEvent(value));
            await _writeGate.WaitAsync().ConfigureAwait(false);
            try
            {
                await body.WriteAsync(bytes).ConfigureAwait(false);
                await body.FlushAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                onStreamBroken?.Invoke();
            }
            finally
            {
                _writeGate.Release();
            }

            if (IsFinalResponse(value, requestId)) _finalResponseWritten.TrySetResult();
        }

        public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
            => WriteLineAsync(buffer.ToString());

        public override Task FlushAsync() => Task.CompletedTask;

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        private static string FormatSseEvent(string payload)
        {
            if (!payload.Contains('\n') && !payload.Contains('\r'))
                return $"data: {payload}\n\n";

            var normalized = payload.Replace("\r\n", "\n").Replace('\r', '\n');
            var builder = new StringBuilder(normalized.Length + 16);
            foreach (var segment in normalized.Split('\n'))
                builder.Append("data: ").Append(segment).Append('\n');
            builder.Append('\n');
            return builder.ToString();
        }
    }
}
