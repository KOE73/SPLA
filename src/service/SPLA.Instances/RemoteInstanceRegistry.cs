using System.Net.Http.Headers;
using System.Net.Http.Json;
using SPLA.Domain.Project;

namespace SPLA.Instances;

/// <summary>
/// The registry as seen from outside: one HTTP call to a hub.
///
/// <para>The same interface as <see cref="FileInstanceRegistry"/>, and that is the whole point — a
/// consumer asks "what is running" without knowing whether the answer came off this machine's disk
/// or from a hub two hops away. Which one it gets is a launch-time decision, not a code path every
/// caller has to carry.</para>
///
/// <para>No probing here. The hub already holds live state pushed over each instance's registration
/// channel, so asking every instance again would be slower and no fresher.</para>
/// </summary>
public sealed class RemoteInstanceRegistry : IInstanceRegistry, IDisposable
{
    private readonly HttpClient _http;
    private readonly string _listUrl;
    private readonly bool _ownsClient;

    /// <param name="hubUrl">Base address of the hub, e.g. <c>http://build-server:5077</c>.</param>
    /// <param name="token">Registry token. Absent means the hub is unauthenticated, which is only
    /// reasonable on loopback — see the ADR: an open registration endpoint lets anyone on the network
    /// enumerate and stop somebody's agents.</param>
    public RemoteInstanceRegistry(string hubUrl, string? token = null, HttpClient? http = null)
    {
        _listUrl = hubUrl.TrimEnd('/') + RegistryRoutes.Instances;
        _ownsClient = http is null;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        if (!string.IsNullOrWhiteSpace(token))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<IReadOnlyList<InstanceRecord>> ListAsync(CancellationToken ct = default)
    {
        var response = await _http.GetFromJsonAsync<RegistryListResponse>(_listUrl, RegistryJson.Options, ct);
        return (response?.Instances ?? []).Select(ToRecord).ToList();
    }

    public async Task<InstanceRecord?> FindAsync(string projectId, CancellationToken ct = default)
    {
        var all = await ListAsync(ct);
        return all.FirstOrDefault(r => string.Equals(r.ProjectId, projectId, StringComparison.OrdinalIgnoreCase));
    }

    private static InstanceRecord ToRecord(RegisteredInstanceDto dto) => dto.ToRecord();

    public void Dispose()
    {
        if (_ownsClient) _http.Dispose();
    }
}

/// <summary>Where the hub answers. One place, because a path typed twice is a path that eventually
/// differs between the two ends.</summary>
public static class RegistryRoutes
{
    /// <summary>WebSocket an instance registers on and then pushes its state over.</summary>
    public const string Channel = "/registry/ws";

    /// <summary>Plain GET returning <see cref="RegistryListResponse"/> — what observers read.</summary>
    public const string Instances = "/registry/instances";

    /// <summary>POST asking the hub to relay a stop to one instance, identified by query
    /// <c>?instance=&lt;id&gt;</c> with an optional <c>&amp;force=true</c>.</summary>
    public const string Stop = "/registry/stop";

    /// <summary>POST asking the hub to relay a stop to <b>everything</b> registered against one
    /// project, identified by query <c>?project=&lt;id&gt;</c> with an optional <c>&amp;force=true</c>.
    /// This is "close the project" — the agent and its windows together, which is the only form of it
    /// that does not leave something behind.</summary>
    public const string StopProject = "/registry/stop-project";

    /// <summary>POST asking the hub to relay a focus request to one participant, identified by query
    /// <c>?instance=&lt;id&gt;</c>. What "Open" uses when a window for the project already exists.</summary>
    public const string Focus = "/registry/focus";

    /// <summary>POST asking the hub to start an agent on a project, identified by query
    /// <c>?project=&lt;id&gt;</c>. The one route where the hub acts rather than relays — answers 501
    /// when the deployment was given no spawner.</summary>
    public const string Start = "/registry/start";

    /// <summary>Plain GET returning <see cref="KnownProjectsResponse"/>: the projects this machine
    /// remembers, each with whatever is currently running on it. Distinct from
    /// <see cref="Instances"/>, which can only show what is up — a manager has to be able to start
    /// something that is not.</summary>
    public const string Projects = "/registry/projects";

    /// <summary>POST dropping a project from the remembered list, by query <c>?project=&lt;id&gt;</c>.
    /// Removes the memory of it and never the project itself.</summary>
    public const string Forget = "/registry/forget";

    /// <summary>WebSocket an observer opens to receive the whole listing whenever it changes. The
    /// same JSON as <see cref="Instances"/>, pushed instead of asked for: the state worth watching
    /// is somebody being waited for, and noticing that on a poll interval is not noticing it.</summary>
    public const string Watch = "/registry/watch";

    /// <summary>GET/POST for the Projects window's own color scheme — a hub-scoped preference with
    /// no project to save it into. GET returns <c>{ theme }</c> (null when unset); POST takes
    /// <c>?theme=&lt;name&gt;</c>.</summary>
    public const string Appearance = "/registry/appearance";

    /// <summary>POST relaying one MCP call to whichever instance holds <c>?project=&lt;name-or-path&gt;</c>,
    /// starting it first if nothing is up. Deliberately the same path an instance itself answers
    /// (<c>SplaServiceHost</c> maps <c>POST /mcp</c>) rather than a <c>/registry/...</c> one: a client
    /// pointed at the hub should not have to know it is talking to a hub instead of an instance — the
    /// whole point of routing through here is a client that never has to learn a project's address
    /// changed, or that it went through the hub at all.</summary>
    public const string Mcp = "/mcp";

    /// <summary>POST, JSON-RPC over HTTP exactly like <see cref="Mcp"/>, but answered by the hub
    /// itself rather than relayed to a project: no <c>?project=</c>, and the tools on offer are ones
    /// that describe the machine (which projects it knows, what is running) instead of anything one
    /// project owns. A client that wants to see across every project on the box points here instead
    /// of guessing a project's own MCP address.</summary>
    public const string HubMcp = "/hub/mcp";

    /// <summary>WebSocket proxying the chat protocol (<c>/ws</c>) from a hub UI directly to the
    /// agent instance owning <c>?project=&lt;id&gt;</c> (starting the agent first if stopped).</summary>
    public const string ClientWs = "/registry/client-ws";

    /// <summary>GET catalog for the 4-step New Project Wizard (capabilities, installed plugins, machine models).</summary>
    public const string WizardCatalog = "/registry/wizard-catalog";

    /// <summary>GET subdirectory listing + existing manifest detection for project folder browsing.</summary>
    public const string BrowseDirs = "/registry/browse-dirs";

    /// <summary>POST creating a new <c>.spla</c> project from the 4-step wizard selections.</summary>
    public const string CreateProject = "/registry/create-project";
}
