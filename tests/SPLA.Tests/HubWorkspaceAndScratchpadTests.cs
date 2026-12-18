using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using SPLA.Domain.Agent;
using SPLA.Domain.Project;
using SPLA.Domain.Settings;
using SPLA.Instances;
using SPLA.Runtime;
using SPLA.Service;
using SPLA.Service.Contracts;
using Xunit;

namespace SPLA.Tests;

public sealed class HubWorkspaceAndScratchpadTests
{
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    [Fact]
    public void EnsurePersonalScratchpad_is_idempotent_and_uses_minimal_quick_chat_defaults()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"spla-scratch-{Guid.NewGuid():N}")).FullName;
        try
        {
            using var scope = MachineLayerScope.Begin(homeDir: root);
            var p1 = ProjectFactory.EnsurePersonalScratchpad();
            var p2 = ProjectFactory.EnsurePersonalScratchpad();

            Assert.Equal(p1, p2);
            Assert.True(File.Exists(p1));
            Assert.True(ProjectFactory.IsPersonalScratchpad(p1));

            var raw = ConfigLoader.LoadProjectRaw(p1);
            Assert.Equal(ProjectFactory.ScratchpadName, raw.Name);
            Assert.Equal("Research", raw.Agent?.Mode);
            Assert.Equal("ignore", raw.Agent?.AgentsMd);
            Assert.NotNull(raw.Agent?.Capabilities);
            Assert.Contains("core.web", raw.Agent!.Capabilities!);
            Assert.False(raw.Plugins!["*"].Enabled);
            Assert.True(raw.Plugins!["documents"].Enabled);
            Assert.True(raw.Plugins!["pdf"].Enabled);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void CreateConfigured_and_SettingsResolver_support_wizard_options_and_agent_model()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"spla-wiz-{Guid.NewGuid():N}")).FullName;
        try
        {
            var home = Path.Combine(root, "home");
            Directory.CreateDirectory(home);
            using var scope = MachineLayerScope.Begin(homeDir: home);

            // Seed two personal models in ~/.spla/connections.yaml.
            ConfigLoader.SaveConnectionLayer(
                ConfigLoader.UserConnectionsPath(home),
                [
                    new SplaConnectionSection
                    {
                        Id = "local",
                        Name = "Local",
                        Provider = "lmstudio",
                        Endpoint = "http://127.0.0.1:1234/v1",
                        Models =
                        [
                            new SplaModelSection { Id = "model-a", Model = "model-a", Default = true },
                            new SplaModelSection { Id = "model-b", Model = "model-b" }
                        ]
                    }
                ]);

            var projDir = Path.Combine(root, "Alpha");
            var manifest = ProjectFactory.CreateConfigured(
                projDir,
                "Alpha",
                explicitCapabilities: ["core.memory", "core.resources"],
                enabledPlugins: ["documents"],
                defaultModelId: "model-b");

            var raw = ConfigLoader.LoadProjectRaw(manifest);
            Assert.Null(raw.Connections); // Credentials/connections are not copied into project manifest.
            Assert.Equal("model-b", raw.Agent?.Model);
            Assert.False(raw.Plugins!["*"].Enabled);
            Assert.True(raw.Plugins!["documents"].Enabled);

            var resolved = ConfigLoader.LoadAndResolve(manifest);
            Assert.Equal("model-b", resolved.DefaultModelId);
            Assert.Equal("model-b", resolved.DefaultModel?.Id);

            // Second creation into same non-empty project folder refuses deterministically.
            Assert.Throws<InvalidOperationException>(() =>
                ProjectFactory.CreateConfigured(projDir, "Beta", null, null, null));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void AgentRuntime_over_MemoryProjectBackend_uses_MemoryTokenUsageStore_without_writing_workspace()
    {
        var workspace = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"spla-memtok-{Guid.NewGuid():N}")).FullName;
        var home = Directory.CreateDirectory(Path.Combine(workspace, "home")).FullName;
        try
        {
            using var scope = MachineLayerScope.Begin(homeDir: home);
            var settings = ConfigLoader.LoadAndResolve(null);
            settings.WorkspacePath = workspace;

            using var runtime = new AgentRuntime(settings, NullLoggerFactory.Instance);
            Assert.IsType<MemoryTokenUsageStore>(runtime.TokenUsageProject);
            runtime.TokenUsageProject.Record(10, 5);
            Assert.Equal(10, runtime.TokenUsageProject.Total.PromptTokens);
            Assert.Equal(5, runtime.TokenUsageProject.Total.CompletionTokens);
            Assert.False(Directory.Exists(Path.Combine(workspace, ".spla")));
        }
        finally
        {
            try { Directory.Delete(workspace, recursive: true); } catch { }
        }
    }

    [Fact]
    public async Task RegistryEndpoints_lists_scratchpad_sleeping_chats_wizard_routes_and_proxies_client_ws()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"spla-hubws-{Guid.NewGuid():N}")).FullName;
        try
        {
            var home = Directory.CreateDirectory(Path.Combine(root, "home")).FullName;
            using var scope = MachineLayerScope.Begin(homeDir: home);

            // 1) Create a sleeping project with one saved chat on disk (no running agent yet).
            var sleepDir = Path.Combine(root, "SleepingProj");
            var sleepManifest = ProjectFactory.CreateConfigured(sleepDir, "SleepingProj", null, ["documents"], null);
            var sleepSettings = ConfigLoader.LoadAndResolve(sleepManifest);
            var sleepChatMgr = new ChatManager(sleepSettings);
            var sleepChat = sleepChatMgr.CreateNewChat("Sleeping topic");
            sleepChatMgr.SaveChat(sleepChat);
            ConfigLoader.AddRecentProject(sleepManifest);

            // 2) Create a live project hosted by SplaServiceHost and registered into Hub.
            var liveDir = Path.Combine(root, "LiveProj");
            var liveManifest = ProjectFactory.CreateConfigured(liveDir, "LiveProj", null, null, null);
            ConfigLoader.AddRecentProject(liveManifest);

            var hubHost = RegistryHubHost.Build("127.0.0.1", FreePort(), token: null, NullLoggerFactory.Instance);
            using var registry = new AgentRuntimeRegistry(NullLoggerFactory.Instance)
            {
                DefaultProjectId = liveManifest
            };
            var serviceHost = SplaServiceHost.Build(registry, new ServiceOptions
            {
                Port = FreePort(),
                EnableLocalStats = false
            });

            await hubHost.StartAsync();
            await serviceHost.StartAsync();
            try
            {
                // Register the live agent into Hub (simulating ServeCommand registration).
                using var regCts = new CancellationTokenSource();
                var registrar = new InstanceRegistrar(
                    hubHost.Url,
                    token: null,
                    new RegisterFrame
                    {
                        ProjectId = liveManifest,
                        ProjectName = "LiveProj",
                        Info = new InstanceInfo { InstanceId = "live-1", Endpoint = serviceHost.Url }
                    },
                    () => new StatusFrame
                    {
                        State = "idle",
                        Clients = 0,
                        Chats = [new HubChatSummaryDto { Id = "c1", Title = "Live chat", State = "working" }]
                    },
                    _ => Task.CompletedTask,
                    NullLogger.Instance);
                registrar.Start();

                // Wait until Hub sees the live agent via HTTP /registry/instances.
                using var http = new HttpClient();
                RegistryListResponse? instances = null;
                for (var i = 0; i < 30; i++)
                {
                    instances = JsonSerializer.Deserialize<RegistryListResponse>(
                        await http.GetStringAsync(hubHost.Url.TrimEnd('/') + RegistryRoutes.Instances),
                        RegistryJson.Options);
                    if (instances?.Instances.Exists(p => p.ProjectId == liveManifest) == true)
                        break;
                    await Task.Delay(100);
                }

                // KnownProjects runs inside the test's MachineLayerScope so Scratchpad & recent list stay isolated from real ~/.spla.
                var known = RegistryEndpoints.KnownProjects(hubHost.Hub);
                Assert.True(known.Count >= 3);
                Assert.True(known[0].IsScratchpad); // Scratchpad pinned first.

                var sleepProjDto = Assert.Single(known, p => p.ProjectId == sleepManifest);
                Assert.Null(sleepProjDto.State);
                Assert.NotNull(sleepProjDto.Chats);
                Assert.Contains(sleepProjDto.Chats!, c => c.Id == sleepChat.Id && c.Title == "Sleeping topic" && c.State == "idle");

                var liveProjDto = Assert.Single(known, p => p.ProjectId == liveManifest);
                Assert.Equal("idle", liveProjDto.State);
                Assert.Contains(liveProjDto.Chats!, c => c.Id == "c1" && c.State == "working");

                // Wizard HTTP GET endpoints.
                var catalog = JsonSerializer.Deserialize<ProjectWizardCatalogResponse>(
                    await http.GetStringAsync(hubHost.Url.TrimEnd('/') + RegistryRoutes.WizardCatalog),
                    RegistryJson.Options);
                Assert.NotNull(catalog);
                Assert.NotEmpty(catalog!.Capabilities);

                var browseSleep = JsonSerializer.Deserialize<BrowseDirsResponse>(
                    await http.GetStringAsync($"{hubHost.Url.TrimEnd('/')}{RegistryRoutes.BrowseDirs}?path={Uri.EscapeDataString(sleepDir)}"),
                    RegistryJson.Options);
                Assert.NotNull(browseSleep);
                Assert.Contains("SleepingProj.spla", browseSleep!.ExistingManifests);

                // Client WS proxy over Hub -> LiveProj /ws.
                var hubWsUri = new UriBuilder(hubHost.Url)
                {
                    Scheme = "ws",
                    Path = RegistryRoutes.ClientWs,
                    Query = "project=" + Uri.EscapeDataString(liveManifest)
                }.Uri;

                using var ws = new ClientWebSocket();
                await ws.ConnectAsync(hubWsUri, CancellationToken.None);

                var helloJson = JsonSerializer.Serialize(new { type = "hello", payload = new { clientName = "test", protocolVersion = "1" } });
                await ws.SendAsync(Encoding.UTF8.GetBytes(helloJson), WebSocketMessageType.Text, true, CancellationToken.None);

                var buf = new byte[16 * 1024];
                var recv = await ws.ReceiveAsync(buf, CancellationToken.None);
                var frame = JsonNode.Parse(Encoding.UTF8.GetString(buf, 0, recv.Count))!;
                Assert.Equal("welcome", frame["type"]!.GetValue<string>());

                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
                await registrar.DisposeAsync();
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
