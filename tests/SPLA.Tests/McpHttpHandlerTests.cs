using System.IO.Pipelines;
using System.Text;
using System.Text.Json.Nodes;
using SPLA.Domain.Interfaces;
using SPLA.Domain.Models;
using SPLA.Domain.Tools;
using SPLA.Mcp;

namespace SPLA.Tests;

public sealed class McpHttpHandlerTests
{
    private sealed class FakeHost : IToolHost
    {
        public required IEnumerable<ToolDefinition> Tools { get; init; }
        public Func<string, string, CancellationToken, Task<ToolResult>>? Execute { get; init; }
        public List<string> Executed { get; } = [];

        public IEnumerable<ToolDefinition> GetToolDefinitions() => Tools;

        public Task<ToolResult> ExecuteToolAsync(
            AgentMode mode,
            string name,
            string argumentsJson,
            CancellationToken cancellationToken = default,
            ToolCallContext? context = null)
        {
            Executed.Add(name);
            return Execute is not null
                ? Execute(name, argumentsJson, cancellationToken)
                : Task.FromResult(ToolResult.Text($"ran {name}"));
        }
    }

    private static ToolDefinition Tool(string name) => new()
    {
        Function = new ToolFunctionDefinition
        {
            Name = name,
            Description = $"{name} description",
            Parameters = new { type = "object", properties = new { } }
        }
    };

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("{ bad json", false)]
    [InlineData("null", false)]
    [InlineData("[1, 2]", false)]
    [InlineData("42", false)]
    [InlineData("""{"jsonrpc":"2.0","method":"notifications/initialized"}""", true)]
    [InlineData("""{"jsonrpc":"2.0","id":0,"method":"ping"}""", true)]
    [InlineData("""{"jsonrpc":"2.0","id":null,"method":"ping"}""", true)]
    public void TryParseRequest_validates_json_rpc_objects(string? body, bool expectedValid)
    {
        var ok = McpHttpHandler.TryParseRequest(body, out var obj, out _, out _);

        Assert.Equal(expectedValid, ok);
        Assert.Equal(expectedValid, obj is not null);
    }

    [Fact]
    public void TryParseRequest_distinguishes_notifications_from_requests_including_id_null()
    {
        Assert.True(McpHttpHandler.TryParseRequest(
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            out _, out var notifyReply, out var notifyId));
        Assert.False(notifyReply);
        Assert.Null(notifyId);

        Assert.True(McpHttpHandler.TryParseRequest(
            """{"jsonrpc":"2.0","id":0,"method":"ping"}""",
            out _, out var zeroReply, out var zeroId));
        Assert.True(zeroReply);
        Assert.Equal(0, zeroId!.GetValue<int>());

        Assert.True(McpHttpHandler.TryParseRequest(
            """{"jsonrpc":"2.0","id":null,"method":"ping"}""",
            out _, out var nullIdReply, out var nullId));
        Assert.True(nullIdReply);
        Assert.Null(nullId);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("application/json", false)]
    [InlineData("text/event-stream", true)]
    [InlineData("application/json, text/event-stream", true)]
    [InlineData("TEXT/EVENT-STREAM; charset=utf-8", true)]
    [InlineData("text/event-stream;q=0", false)]
    [InlineData("application/json, text/event-stream; q=0.0", false)]
    public void AcceptsEventStream_parses_accept_headers(string? header, bool expected)
    {
        Assert.Equal(expected, McpHttpHandler.AcceptsEventStream(header));
    }

    [Fact]
    public async Task Notification_returns_accepted_and_writes_nothing_to_output()
    {
        var host = new FakeHost { Tools = [Tool("ping_tool")] };
        var server = new McpStdioServer(host, host.GetToolDefinitions, log: TextWriter.Null);
        using var output = new MemoryStream();

        var result = await server.HandlePostAsync(
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            acceptEventStream: true,
            output);

        Assert.Equal(McpHttpResultKind.Accepted, result.Kind);
        Assert.Equal(202, result.StatusCode);
        Assert.Null(result.JsonBody);
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public async Task Plain_json_slow_call_completes_without_premature_eof_cancellation()
    {
        var host = new FakeHost
        {
            Tools = [Tool("slow_tool")],
            Execute = async (_, _, ct) =>
            {
                await Task.Delay(120, ct);
                return ToolResult.Text("finished cleanly");
            }
        };
        var server = new McpStdioServer(host, host.GetToolDefinitions, log: TextWriter.Null);
        using var output = new MemoryStream();

        var result = await server.HandlePostAsync(
            """{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"slow_tool","arguments":{},"_meta":{"progressToken":"p1"}}}""",
            acceptEventStream: false,
            output);

        Assert.Equal(McpHttpResultKind.Json, result.Kind);
        Assert.Equal(200, result.StatusCode);

        var written = Encoding.UTF8.GetString(output.ToArray());
        Assert.Equal(result.JsonBody, written);
        var json = JsonNode.Parse(written)!;
        Assert.Equal(7, json["id"]!.GetValue<int>());
        Assert.Equal("finished cleanly", json["result"]!["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public async Task Sse_call_streams_progress_frames_before_tool_completes_and_opens_headers_first()
    {
        var finishTool = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = new FakeHost
        {
            Tools = [Tool("scan")],
            Execute = async (_, _, ct) =>
            {
                using var node = ProgressScope.BeginNode("scan");
                ProgressScope.Report(1, 3, "step one");
                await finishTool.Task.WaitAsync(ct);
                return ToolResult.Text("done");
            }
        };

        var server = new McpStdioServer(host, host.GetToolDefinitions, log: TextWriter.Null);
        var pipe = new Pipe();
        var openedBeforeWrite = false;
        var frameHits = 0;

        var handling = server.HandlePostAsync(
            """
            {
              "jsonrpc": "2.0",
              "id": "req-1",
              "method": "tools/call",
              "params": {
                "name": "scan",
                "arguments": {},
                "_meta": { "progressToken": "tok-1" }
              }
            }
            """,
            acceptEventStream: true,
            openEventStream: _ =>
            {
                openedBeforeWrite = true;
                return ValueTask.FromResult(pipe.Writer.AsStream());
            },
            onFrame: () => Interlocked.Increment(ref frameHits));

        using var reader = new StreamReader(pipe.Reader.AsStream(), Encoding.UTF8);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        // First SSE event MUST arrive before finishTool is signalled.
        var firstData = await reader.ReadLineAsync(deadline.Token);
        var firstBlank = await reader.ReadLineAsync(deadline.Token);

        Assert.True(openedBeforeWrite);
        Assert.NotNull(firstData);
        Assert.StartsWith("data: ", firstData);
        Assert.Equal(string.Empty, firstBlank);

        var progressFrame = JsonNode.Parse(firstData["data: ".Length..])!;
        Assert.Equal("notifications/progress", progressFrame["method"]!.GetValue<string>());
        Assert.Equal("tok-1", progressFrame["params"]!["progressToken"]!.GetValue<string>());

        finishTool.SetResult();

        var result = await handling;
        await pipe.Writer.CompleteAsync();

        Assert.Equal(McpHttpResultKind.EventStream, result.Kind);
        Assert.True(Volatile.Read(ref frameHits) >= 2);

        var remaining = await reader.ReadToEndAsync(deadline.Token);
        var events = remaining
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(block => JsonNode.Parse(block["data: ".Length..])!)
            .ToList();

        var finalReply = Assert.Single(events, e => e["id"]?.GetValue<string>() == "req-1");
        Assert.Equal("done", finalReply["result"]!["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public async Task Request_with_null_id_ignores_progress_and_returns_matching_response()
    {
        var host = new FakeHost
        {
            Tools = [Tool("work")],
            Execute = async (_, _, ct) =>
            {
                using var node = ProgressScope.BeginNode("work");
                ProgressScope.Report(1, 1, "tick");
                await Task.Delay(40, ct);
                return ToolResult.Text("ok");
            }
        };

        var server = new McpStdioServer(host, host.GetToolDefinitions, log: TextWriter.Null);
        var result = await server.HandlePostAsync(
            """{"jsonrpc":"2.0","id":null,"method":"tools/call","params":{"name":"work","arguments":{},"_meta":{"progressToken":"t"}}}""",
            acceptEventStream: false);

        Assert.Equal(McpHttpResultKind.Json, result.Kind);
        var reply = JsonNode.Parse(result.JsonBody!)!;
        Assert.Equal("ok", reply["result"]!["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public async Task Cancellation_stops_running_tool_call()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var host = new FakeHost
        {
            Tools = [Tool("hang")],
            Execute = async (_, _, ct) =>
            {
                started.TrySetResult();
                try { await Task.Delay(Timeout.Infinite, ct); }
                catch (OperationCanceledException)
                {
                    cancelled.TrySetResult();
                    throw;
                }
                return ToolResult.Text("unreachable");
            }
        };

        var server = new McpStdioServer(host, host.GetToolDefinitions, log: TextWriter.Null);
        using var cts = new CancellationTokenSource();

        var task = server.HandlePostAsync(
            """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"hang","arguments":{}}}""",
            acceptEventStream: false,
            ct: cts.Token);

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
