using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using SPLA.Domain.Interfaces;
using SPLA.Domain.Models;
using SPLA.Domain.Project;
using SPLA.Domain.Tools;
using SPLA.Instances;
using SPLA.Mcp;
using SPLA.Mcp.Client;
using SPLA.Runtime;
using SPLA.Service;

namespace SPLA.Tests;

public sealed class McpHttpServerTests
{
    private sealed class FakeHost : IToolHost
    {
        public required IEnumerable<ToolDefinition> Tools { get; init; }
        public Func<string, string, CancellationToken, Task<ToolResult>>? Execute { get; init; }

        public IEnumerable<ToolDefinition> GetToolDefinitions() => Tools;

        public Task<ToolResult> ExecuteToolAsync(
            AgentMode mode,
            string name,
            string argumentsJson,
            CancellationToken cancellationToken = default,
            ToolCallContext? context = null)
            => Execute is not null
                ? Execute(name, argumentsJson, cancellationToken)
                : Task.FromResult(ToolResult.Text($"ran {name}"));
    }

    private static ToolDefinition Tool(string name) => new()
    {
        Function = new ToolFunctionDefinition
        {
            Name = name,
            Description = $"{name} description",
            Parameters = new
            {
                type = "object",
                properties = new { text = new { type = "string" } }
            }
        }
    };

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    [Fact]
    public async Task McpServerSession_over_HttpTransport_connects_lists_and_streams_progress_against_McpHttpServer()
    {
        var host = new FakeHost
        {
            Tools = [Tool("echo_big"), Tool("progress_job")],
            Execute = async (name, args, ct) =>
            {
                if (name == "progress_job")
                {
                    using var node = ProgressScope.BeginNode("progress_job");
                    ProgressScope.Report(1, 2, "halfway");
                    await Task.Delay(160, ct);
                    ProgressScope.Report(2, 2, "almost");
                    await Task.Delay(50, ct);
                    return ToolResult.Text("completed");
                }

                var parsed = JsonNode.Parse(args)?["text"]?.GetValue<string>() ?? string.Empty;
                return ToolResult.Text(parsed);
            }
        };

        await using var server = McpHttpServer.Start(
            host,
            new McpHttpServerOptions { ServerName = "designer-test", ServerVersion = "1.2.3" });

        Assert.True(server.IsListening);
        Assert.InRange(server.Port, 1, 65535);
        Assert.Equal($"http://127.0.0.1:{server.Port}/mcp", server.Url);

        var spec = new McpServerSpec("designer", McpTransportKind.Http)
        {
            Url = server.Url,
            Timeout = TimeSpan.FromSeconds(15)
        };
        await using var session = new McpServerSession(spec);
        await session.ConnectAsync();

        Assert.Equal(McpSessionState.Ready, session.State);
        Assert.Equal("designer-test", session.ServerName);
        Assert.Equal(["echo_big", "progress_job"], session.Tools.Select(t => t.Name).OrderBy(n => n));

        var ticks = new List<McpProgress>();
        var progressReply = await session.CallToolAsync("progress_job", "{}", ticks.Add);
        Assert.Equal("completed", progressReply["content"]?[0]?["text"]?.GetValue<string>());
        Assert.NotEmpty(ticks);
        Assert.Contains(ticks, t => t.Message?.Contains("halfway") == true);

        // Verify payloads larger than 64 KiB round-trip cleanly with no fixed-buffer truncation.
        var bigPayload = new string('X', 150_000);
        var bigArgs = new JsonObject { ["text"] = bigPayload }.ToJsonString();
        var bigReply = await session.CallToolAsync("echo_big", bigArgs);
        Assert.Equal(bigPayload, bigReply["content"]?[0]?["text"]?.GetValue<string>());
    }

    [Fact]
    public async Task Loopback_http_enforces_status_codes_keepalive_chunked_requests_auth_and_loopback_headers()
    {
        var host = new FakeHost { Tools = [Tool("ping_tool")] };
        await using var server = McpHttpServer.Start(
            host,
            port: 0,
            bearerToken: "secret-token");

        using var http = new HttpClient();

        // Missing or wrong Bearer token -> 401
        using var unauth = await http.PostAsync(server.Url, new StringContent("""{"jsonrpc":"2.0","id":1,"method":"ping"}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "secret-token");

        // Wrong path -> 404
        using var notFound = await http.PostAsync(server.BaseUrl + "/wrong", new StringContent("{}"));
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        // Non-POST on /mcp -> 405 with Allow: POST
        using var getReq = await http.GetAsync(server.Url);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, getReq.StatusCode);
        Assert.Contains("POST", getReq.Content.Headers.Allow);

        // Empty / invalid JSON -> 400
        using var empty = await http.PostAsync(server.Url, new StringContent(string.Empty));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        using var badJson = await http.PostAsync(server.Url, new StringContent("{not json"));
        Assert.Equal(HttpStatusCode.BadRequest, badJson.StatusCode);

        // Notification -> 202 Accepted
        using var notify = await http.PostAsync(
            server.Url,
            new StringContent("""{"jsonrpc":"2.0","method":"notifications/initialized"}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Accepted, notify.StatusCode);

        // Chunked request body + Expect: 100-continue -> 200 OK over keep-alive
        var chunkBytes = Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        using var chunkReq = new HttpRequestMessage(HttpMethod.Post, server.Url)
        {
            Content = new StreamContent(new MemoryStream(chunkBytes))
        };
        chunkReq.Headers.ExpectContinue = true;
        chunkReq.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var chunkResp = await http.SendAsync(chunkReq);
        Assert.Equal(HttpStatusCode.OK, chunkResp.StatusCode);
        Assert.Equal("application/json", chunkResp.Content.Headers.ContentType?.MediaType);
        var listBody = JsonNode.Parse(await chunkResp.Content.ReadAsStringAsync())!;
        Assert.Equal("ping_tool", listBody["result"]!["tools"]![0]!["name"]!.GetValue<string>());

        // Non-loopback Host / Origin -> 403 Forbidden (DNS rebinding / CSRF guard)
        using var evilHostReq = new HttpRequestMessage(HttpMethod.Post, server.Url)
        {
            Content = new StringContent("""{"jsonrpc":"2.0","id":3,"method":"ping"}""", Encoding.UTF8, "application/json")
        };
        evilHostReq.Headers.Host = "evil.example:1234";
        using var evilHostResp = await http.SendAsync(evilHostReq);
        Assert.Equal(HttpStatusCode.Forbidden, evilHostResp.StatusCode);

        using var evilOriginReq = new HttpRequestMessage(HttpMethod.Post, server.Url)
        {
            Content = new StringContent("""{"jsonrpc":"2.0","id":4,"method":"ping"}""", Encoding.UTF8, "application/json")
        };
        evilOriginReq.Headers.Add("Origin", "https://evil.example");
        using var evilOriginResp = await http.SendAsync(evilOriginReq);
        Assert.Equal(HttpStatusCode.Forbidden, evilOriginResp.StatusCode);
    }

    [Fact]
    public async Task Disconnecting_mid_sse_stream_cancels_running_tool()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var host = new FakeHost
        {
            Tools = [Tool("long_stream")],
            Execute = async (_, _, ct) =>
            {
                using var node = ProgressScope.BeginNode("long_stream");
                ProgressScope.Report(1, 10, "running");
                started.TrySetResult();
                try
                {
                    // Emit advancing progress ticks so McpProgressReporter doesn't coalesce them
                    // and the write detects the closed client socket.
                    var step = 2;
                    while (!ct.IsCancellationRequested)
                    {
                        await Task.Delay(150, ct);
                        ProgressScope.Report(step++, 100, $"tick {step}");
                    }
                }
                catch (OperationCanceledException)
                {
                    cancelled.TrySetResult();
                    throw;
                }
                return ToolResult.Text("done");
            }
        };

        await using var server = McpHttpServer.Start(host);
        using var http = new HttpClient();
        using var req = new HttpRequestMessage(HttpMethod.Post, server.Url)
        {
            Content = new StringContent(
                """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"long_stream","arguments":{},"_meta":{"progressToken":"p"}}}""",
                Encoding.UTF8,
                "application/json")
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Disposing the response aborts the TCP socket mid-SSE stream.
        resp.Dispose();

        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task SplaServiceHost_and_RegistryHubHost_mcp_endpoints_work_with_shared_handler()
    {
        var root = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"spla-mcp-svc-{Guid.NewGuid():N}")).FullName;
        try
        {
            var provider = new LocalProjectProvider(Path.Combine(root, "state"));
            var manifest = Path.Combine(root, "demo", "demo.spla");
            using var registry = new AgentRuntimeRegistry(NullLoggerFactory.Instance, provider);
            registry.Create(new ProjectDescriptor
            {
                Id = manifest,
                ManifestPath = manifest,
                Name = "Demo",
                Profile = ProjectProfile.Standard
            });
            registry.DefaultProjectId = manifest;

            var hubHost = RegistryHubHost.Build("127.0.0.1", FreePort(), token: null, NullLoggerFactory.Instance);
            var serviceHost = SplaServiceHost.Build(registry, new ServiceOptions
            {
                Port = FreePort(),
                McpEnabled = true,
                EnableLocalStats = false
            });

            await hubHost.StartAsync();
            await serviceHost.StartAsync();
            try
            {
                // 1) Instance POST /mcp via McpServerSession + HttpTransport
                var spec = new McpServerSpec("spla-svc", McpTransportKind.Http)
                {
                    Url = serviceHost.Url.TrimEnd('/') + "/mcp",
                    Timeout = TimeSpan.FromSeconds(15)
                };
                await using var session = new McpServerSession(spec);
                await session.ConnectAsync();

                Assert.Equal(McpSessionState.Ready, session.State);
                Assert.NotEmpty(session.Tools);

                // 2) Notification returns 202 Accepted, and empty probe returns 400 (as SupportsMcpAsync expects)
                using var http = new HttpClient();
                using var probe = await http.PostAsync(spec.Url, new StringContent(string.Empty));
                Assert.Equal(HttpStatusCode.BadRequest, probe.StatusCode);

                using var svcNotify = await http.PostAsync(
                    spec.Url,
                    new StringContent("""{"jsonrpc":"2.0","method":"notifications/initialized"}""", Encoding.UTF8, "application/json"));
                Assert.Equal(HttpStatusCode.Accepted, svcNotify.StatusCode);

                // 3) Hub POST /hub/mcp returns 202 on notification and lists projects on hub_projects_list
                var hubMcpUrl = hubHost.Url.TrimEnd('/') + "/hub/mcp";
                using var hubNotify = await http.PostAsync(
                    hubMcpUrl,
                    new StringContent("""{"jsonrpc":"2.0","method":"notifications/initialized"}""", Encoding.UTF8, "application/json"));
                Assert.Equal(HttpStatusCode.Accepted, hubNotify.StatusCode);

                using var hubCall = await http.PostAsync(
                    hubMcpUrl,
                    new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"hub_projects_list","arguments":{}}}""", Encoding.UTF8, "application/json"));
                Assert.Equal(HttpStatusCode.OK, hubCall.StatusCode);
                var hubReply = JsonNode.Parse(await hubCall.Content.ReadAsStringAsync())!;
                Assert.False(hubReply["result"]!["isError"]!.GetValue<bool>());
            }
            finally
            {
                await serviceHost.StopAsync();
                await hubHost.StopAsync();
            }
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
