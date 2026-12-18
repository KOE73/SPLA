using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SPLA.Instances;

namespace SPLA.Service;

/// <summary>
/// A process that is only a hub: it holds no project, runs no agent, and answers nothing but the
/// registry routes.
///
/// <para>Separate from <see cref="SplaServiceHost"/> rather than a flag on it, because that host
/// exists to serve one project's agent and builds a runtime before it opens a socket. A hub that had
/// to open a project first would be a hub with a project — which is exactly the coupling the
/// instance design is trying to remove. A <c>serve</c> that also wants to be a hub maps the same
/// routes onto its own app instead; there is one implementation either way.</para>
/// </summary>
public sealed class RegistryHubHost
{
    private static readonly HttpClient AssetProxyHttp = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly WebApplication _app;

    private RegistryHubHost(WebApplication app, RegistryHub hub)
    {
        _app = app;
        Hub = hub;
    }

    public RegistryHub Hub { get; }

    /// <summary>Where it ended up listening. Only meaningful after <see cref="StartAsync"/>, because
    /// port 0 — the sensible default for something started beside a window — is not resolved until
    /// Kestrel binds.</summary>
    public string Url { get; private set; } = "";

    /// <param name="spawner">How this hub starts agents, or null when it may not — see
    /// <see cref="RegistryEndpoints.MapRegistry"/>. Built by the caller rather than here because it
    /// needs the hub's own address, which is not known until the port is chosen.</param>
    public static RegistryHubHost Build(
        string bind, int port, string? token, ILoggerFactory loggers, IInstanceSpawner? spawner = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new SplaServiceHost.ForwardingLoggerProvider(loggers));

        var app = builder.Build();
        app.Urls.Add($"http://{bind}:{port}");
        app.UseWebSockets();

        var hub = new RegistryHub();
        app.MapGet("/health", () => Results.Text("SPLA registry hub running.", "text/plain"));
        app.MapRegistry(hub, token, spawner);

        // The hub serves the same web bundle every other host does, so the project manager is just
        // another surface of the one client rather than a second UI to keep in step. This was briefly
        // thought to need a separate host; it does not — WebAssets lives in this very assembly, and
        // the mapping below is the same two lines SplaServiceHost uses.
        //
        // "/" goes straight to the hub surface: a process whose entire job is the registry has no
        // chat to show, and landing on an empty one would be a worse answer than the right page.
        static IResult ServeAsset(string path)
        {
            var asset = WebAssets.Get(path);
            return asset is { } a ? Results.Bytes(a.Bytes, a.ContentType) : Results.NotFound();
        }

        // Same cache split as SplaServiceHost: hashed /assets/ forever, the index.html that names
        // those hashes never — see the comment there for what serving neither one costs.
        static void SetAssetCaching(HttpContext ctx, string path) =>
            ctx.Response.Headers.CacheControl = path.StartsWith("/assets/", StringComparison.Ordinal)
                ? "public, max-age=31536000, immutable"
                : "no-store";

        static async Task<IResult> ProxyAgentAssetAsync(HttpContext ctx, RegistryHub hub, string relativePath, string? chatId = null)
        {
            var requestedProject = ctx.Request.Query["project"].FirstOrDefault();
            var candidates = new List<RegisteredInstanceDto>();
            if (!string.IsNullOrWhiteSpace(requestedProject) && hub.FindAgent(requestedProject) is { } exact)
            {
                candidates.Add(exact);
            }
            else if (!string.IsNullOrWhiteSpace(chatId))
            {
                foreach (var a in hub.List().Where(e => e.Kind == ParticipantKind.Agent && !string.IsNullOrEmpty(e.Info.Endpoint)))
                {
                    if (a.Chats?.Any(c => string.Equals(c.Id, chatId, StringComparison.Ordinal)) == true)
                        candidates.Add(a);
                }
            }
            if (candidates.Count == 0)
            {
                candidates.AddRange(hub.List().Where(e => e.Kind == ParticipantKind.Agent && !string.IsNullOrEmpty(e.Info.Endpoint)));
            }

            foreach (var agent in candidates)
            {
                var upstreamUrl = agent.Info.Endpoint!.TrimEnd('/') + relativePath + ctx.Request.QueryString.Value;
                try
                {
                    using var resp = await AssetProxyHttp.GetAsync(upstreamUrl, HttpCompletionOption.ResponseHeadersRead, ctx.RequestAborted);
                    if (!resp.IsSuccessStatusCode) continue;
                    var bytes = await resp.Content.ReadAsByteArrayAsync(ctx.RequestAborted);
                    var contentType = resp.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
                    if (resp.Content.Headers.ContentDisposition?.FileNameStar is { Length: > 0 } dlName)
                        return Results.File(bytes, contentType, dlName);
                    return Results.Bytes(bytes, contentType);
                }
                catch { /* try next candidate */ }
            }
            return Results.NotFound();
        }

        app.MapGet("/chat-image/{chatId}/{file}", (HttpContext ctx, string chatId, string file) =>
            ProxyAgentAssetAsync(ctx, hub, $"/chat-image/{Uri.EscapeDataString(chatId)}/{Uri.EscapeDataString(file)}", chatId));

        app.MapGet("/attachment/chat/{chatId}/{file}", (HttpContext ctx, string chatId, string file) =>
            ProxyAgentAssetAsync(ctx, hub, $"/attachment/chat/{Uri.EscapeDataString(chatId)}/{Uri.EscapeDataString(file)}", chatId));

        app.MapGet("/attachment/project/{file}", (HttpContext ctx, string file) =>
            ProxyAgentAssetAsync(ctx, hub, $"/attachment/project/{Uri.EscapeDataString(file)}"));

        app.MapGet("/plugin-assets/{pluginId}/{**path}", (HttpContext ctx, string pluginId, string path) =>
            ProxyAgentAssetAsync(ctx, hub, $"/plugin-assets/{Uri.EscapeDataString(pluginId)}/{path}"));

        app.MapGet("/", (HttpContext ctx) =>
        {
            if (!ctx.Request.Query.ContainsKey("surface")) return Results.Redirect("/?surface=hub");
            SetAssetCaching(ctx, "/index.html");
            return ServeAsset("/index.html");
        });
        app.MapGet("/{**path}", (HttpContext ctx, string path) =>
        {
            SetAssetCaching(ctx, "/" + path);
            return ServeAsset("/" + path);
        });

        return new RegistryHubHost(app, hub);
    }

    public async Task StartAsync()
    {
        await _app.StartAsync();
        Url = _app.Urls.FirstOrDefault()?.Replace("0.0.0.0", "127.0.0.1") ?? "";
    }

    public Task StopAsync() => _app.StopAsync();

    public Task WaitForShutdownAsync() => _app.WaitForShutdownAsync();
}
