using SPLA.MCP.Core.ToolSets;
using SPLA.Runtime;
using SPLA.Domain.Models;
using SPLA.Domain.Resources;
using SPLA.Domain.Secrets;
using SPLA.Domain.Settings;
using SPLA.Service.Contracts;

namespace SPLA.Service;

/// <summary>
/// Read/write operations for project settings, exposed to clients over the protocol. Kept separate
/// from <see cref="ClientConnection"/> so each settings area (connections today; modes/permissions/
/// plugins later) is a small, self-contained unit rather than swelling the connection dispatch.
/// <para>
/// Edits mutate the live <see cref="ResolvedSettings"/> in place (so running chats pick them up) and,
/// when the service is on a real <c>.spla</c> project, persist into that file's <c>connections:</c>
/// section. With no project file, edits live only for the session.
/// </para>
/// </summary>
public static class SettingsOps
{
    /// <summary>The connection tree for the editor, taken from what the layers <i>declare</i> rather
    /// than from what resolution produced. An id in two layers must appear twice here: the panel
    /// rewrites each layer file wholesale on save, so anything it cannot see is something it would
    /// silently delete. See <see cref="ResolvedSettings.DeclaredConnections"/>.</summary>
    public static ConnectionsPayload GetConnections(AgentRuntime runtime)
    {
        // Which declared entry actually won its id. Resolution keeps the live objects rather than
        // copies, so identity is the exact answer — no need to re-derive the precedence rule here.
        var winners = new HashSet<object>(runtime.Settings.Connections, ReferenceEqualityComparer.Instance);

        return new ConnectionsPayload
    {
        CanPersist = runtime.Settings.ProjectFilePath != null,
        Connections = runtime.Settings.DeclaredConnections.Select(c => new ConnectionEditDto
        {
            Shadowed = !winners.Contains(c),
            Id = c.Id,
            Name = c.Name,
            Provider = c.Provider,
            Endpoint = c.Endpoint,
            // References travel; key material does not. A project that still carries a pasted literal
            // says so through the flag — enough for the editor to prompt for a move into the store,
            // without the value making the trip to a browser to get there.
            ApiKey = Reference(c.ApiKey),
            AdminKey = Reference(c.AdminKey),
            ApiKeyIsLiteral = IsLiteral(c.ApiKey),
            AdminKeyIsLiteral = IsLiteral(c.AdminKey),
            SwapModel = c.SwapModel,
            Retry = new RetryEditDto
            {
                Attempts = c.Retry.Attempts,
                MinDelay = c.Retry.MinDelay,
                Step = c.Retry.Step,
                MaxDelay = c.Retry.MaxDelay,
                Total = c.Retry.Total
            },
            MinRequestInterval = c.MinRequestInterval,
            Scope = ConnectionScopes.Name(c.Scope),
            Models = c.Models.Select(m => new ModelEditDto
            {
                Id = m.Id,
                Name = m.Name,
                Default = m.Default,
                Model = m.Model,
                ContextLength = m.ContextLength,
                PromptCache = m.PromptCache,
                Temperature = m.Temperature
            }).ToList()
        }).ToList()
        };
    }

    /// <summary>Replaces the connection list: persists to the .spla project (when present) and mutates
    /// the live settings so chats see the new set immediately. Returns the canonical list to broadcast.</summary>
    public static ConnectionsPayload SaveConnections(AgentRuntime runtime, IEnumerable<ConnectionEditDto> incoming)
    {
        // What is on disk now, to fall back on per credential: the editor is never handed a literal,
        // so a blank field means "unchanged", not "cleared". Without this, opening the panel and
        // pressing Save on a project with pasted keys would wipe every one of them.
        // Keyed by layer AND id: the same id legitimately exists in two layers (a personal `default`
        // shadowed by a project one), and folding them together would hand one layer's credentials to
        // the other's entry.
        var stored = runtime.Settings.DeclaredConnections
            .GroupBy(c => (c.Scope, c.Id), ScopedId)
            .ToDictionary(g => g.Key, g => g.First(), ScopedId);

        // Fallback for a client that sent no scope: it cannot be placed in a layer yet, so the only
        // question its id can answer is "where did an entry by this name already live".
        var storedAnyLayer = runtime.Settings.DeclaredConnections
            .GroupBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var sections = incoming
            .Select(d => ToSection(d, stored, storedAnyLayer))
            .Where(c => !string.IsNullOrWhiteSpace(c.Id))
            .GroupBy(c => (c.Scope, c.Id), ScopedId)   // last write wins per id WITHIN a layer
            .Select(g => g.Last())
            .ToList();

        // Model ids are referenced by chats without naming a connection, so a duplicate across two
        // connections has no defined meaning. Resolution throws on one — refusing the save here is
        // what keeps a bad edit from writing a project file that no longer loads.
        //
        // Within a layer, though. Two layers declaring the same connection id also carry the same
        // model ids, and only one of those connections survives the merge — so they never meet in the
        // flat list. Checking across layers would refuse the very configuration this save exists to
        // preserve.
        var clash = sections
            .GroupBy(c => c.Scope)
            .SelectMany(layer => layer
                .SelectMany(c => c.Models.Select(m => (Conn: c.Id, m.Id)))
                .GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase))
            .FirstOrDefault(g => g.Count() > 1);
        if (clash != null)
        {
            var result = GetConnections(runtime);
            result.Error = $"Model id '{clash.Key}' is used by more than one connection " +
                           $"({string.Join(", ", clash.Select(x => x.Conn).Distinct())}). Ids must be unique across the project.";
            return result;
        }

        // Persist each layer to its own file. Every scope is rewritten, including the ones with no
        // entries left: an id dragged from project to user has to disappear from the manifest, and
        // that only happens if the manifest is written even when the answer is "none".
        //
        // The project layer needs a manifest to live in; user and shared do not, which is the point —
        // a person's own connections are configured once and are there before any project is opened.
        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            var projectSections = ForScope(sections, ConnectionScope.Project);
            project.Connections = projectSections.Count > 0 ? projectSections : null;
            ConfigLoader.SaveProjectSections(project, path, "connections");
        }

        SaveLayer(ConfigLoader.UserConnectionsPath(runtime.Settings.PersonalDir),
                  ForScope(sections, ConnectionScope.User));
        SaveLayer(ConfigLoader.SharedConnectionsPath(),
                  ForScope(sections, ConnectionScope.Shared));

        // Mutate the live settings in place so running chats resolve against the new list. The flat
        // model projection is rebuilt from the same objects — chats resolve through it, so leaving it
        // stale would keep them pointed at the pre-save tree.
        //
        // The saved list is every layer's declarations; what a chat resolves against is the merge of
        // them. Re-apply it here rather than assigning the flat list, or a shadowed entry would enter
        // the live tree as a second connection of the same id and the flat model list would carry two
        // entries per model — the ambiguity the id-uniqueness rule exists to prevent.
        runtime.Settings.DeclaredConnections = sections;

        var merged = new Dictionary<string, SplaConnectionSection>(StringComparer.OrdinalIgnoreCase);
        foreach (var scope in ConnectionScopes.MergeOrder)
            foreach (var c in ForScope(sections, scope))
                merged[c.Id] = c;

        runtime.Settings.Connections.Clear();
        runtime.Settings.Connections.AddRange(merged.Values);
        runtime.Settings.Models = runtime.Settings.Connections
            .SelectMany(c => c.Models.Select(m => new ResolvedModelEntry { Connection = c, Entry = m }))
            .ToList();

        return GetConnections(runtime);
    }

    // ── Roles ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Every role this project has, for the editor: the bodies found in <c>roles/</c> unioned with
    /// the names the manifest declares, plus the catalogs a role picks from.
    ///
    /// <para>The union is the point. A body nobody named is inert but real (it is sitting in the
    /// directory, usually because a branch added it without touching the manifest); a name with no
    /// body is declared but broken. Listing only one of the two halves would make one of those two
    /// states invisible, and both are exactly what an owner opens this panel to see.</para>
    /// </summary>
    public static RolesPayload GetRoles(AgentRuntime runtime)
    {
        var s = runtime.Settings;
        var dir = ProjectDir(s);
        var declared = s.Manifest?.Roles?.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim())
            ?? Enumerable.Empty<string>();
        var active = new HashSet<string>(declared, StringComparer.OrdinalIgnoreCase);

        var names = new List<string>();
        if (dir != null) names.AddRange(ConfigLoader.ListRoleFiles(dir));
        names.AddRange(active);
        names = names.Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var payload = new RolesPayload
        {
            CanPersist = s.ProjectFilePath != null,
            Modes = Enum.GetNames<AgentMode>().ToList(),
            ProjectMode = s.Mode.ToString(),
            KnownCapabilities = GetFeatures(runtime).Features,
            Models = s.Models
                .Select(m => new ConnectionDto
                {
                    Id = m.Id,
                    Name = m.Entry.DisplayName,
                    Model = m.Model,
                    ConnectionId = m.Connection.Id,
                    ConnectionName = m.Connection.DisplayName,
                    Provider = m.Provider,
                    Default = m.Entry.Default
                })
                .ToList(),
            Connections = s.Connections
                .Select(c => new ConnectionDto { Id = c.Id, Name = c.Name ?? c.Id })
                .ToList(),
            ToolSetIds = runtime.ToolSets.All.Select(d => d.Id).OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList(),
            ToolSetLevels = Enum.GetNames<SPLA.MCP.Core.ToolSets.ToolSetLevel>().Select(ToolSetWord).ToList()
        };

        foreach (var name in names)
        {
            // A body that will not load is reported as an empty role rather than dropped: the name is
            // the half the owner needs to see to fix it, and hiding it would look like the role was
            // never there.
            SplaRoleSection? body = null;
            if (dir != null) { try { body = ConfigLoader.LoadRole(dir, name); } catch { } }
            payload.Roles.Add(ToRoleDto(name, active.Contains(name), body ?? new SplaRoleSection()));
        }

        return payload;
    }

    /// <summary>
    /// Rewrites the whole role set: one file per role, and the manifest's <c>roles:</c> list rebuilt
    /// from the ones marked active.
    ///
    /// <para>The incoming list is authoritative, the same way the connection list is: a role that was
    /// there on the last read and is not in this save had its card deleted, so its file goes with it.
    /// Nothing outside <c>roles/</c> is ever touched, and a body that was never read (no project, no
    /// directory) cannot be deleted by a save that could not have seen it.</para>
    /// </summary>
    public static RolesPayload SaveRoles(AgentRuntime runtime, IReadOnlyList<RoleEditDto> incoming)
    {
        var s = runtime.Settings;
        var path = s.ProjectFilePath;
        var dir = ProjectDir(s);
        if (path == null || dir == null)
        {
            var refused = GetRoles(runtime);
            refused.Error = "No .spla project is open — a role has nowhere to live. Roles are files next to the manifest.";
            return refused;
        }

        var roles = incoming
            .Select(r => new { Dto = r, Name = (r.Name ?? "").Trim() })
            .Where(x => x.Name.Length > 0)
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Last())
            .ToList();

        // The name is a file stem and a word an agent types into agent_spawn — a path separator or a
        // dot-dot in it is a write outside roles/, so it is refused here rather than sanitized into
        // some other role's file.
        var bad = roles.FirstOrDefault(x => x.Name.Any(c => Path.GetInvalidFileNameChars().Contains(c)) || x.Name is "." or "..");
        if (bad != null)
        {
            var refused = GetRoles(runtime);
            refused.Error = $"'{bad.Name}' is not a usable role name — a role name is also its file name (roles/<name>.yaml).";
            return refused;
        }

        var keep = new HashSet<string>(roles.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
        foreach (var gone in ConfigLoader.ListRoleFiles(dir).Where(n => !keep.Contains(n)))
            ConfigLoader.DeleteRole(dir, gone);

        foreach (var r in roles)
            ConfigLoader.SaveRole(dir, r.Name, ToRoleSection(r.Dto));

        // The manifest names who acts. Written even when the answer is "nobody" is not true here — an
        // empty list is written as an absent key, which is what "this project declares no roles" has
        // always looked like in a .spla file.
        var activeNames = roles.Where(x => x.Dto.Active).Select(x => x.Name).ToList();
        var project = ConfigLoader.LoadProjectRaw(path);
        project.Roles = activeNames.Count > 0 ? activeNames : null;
        ConfigLoader.SaveProjectSections(project, path, "roles");

        // The live manifest is what role_list and ResolveForRole consult (bodies are re-read from disk
        // each time, the list is not) — leaving it stale would keep a freshly declared role refusing
        // to resolve until the next start.
        if (s.Manifest != null) s.Manifest.Roles = activeNames.Count > 0 ? activeNames : null;

        return GetRoles(runtime);
    }

    /// <summary>The directory a role file would live in, or null when there is no manifest to be next
    /// to — <c>ConfigLoader.LoadRole</c>'s rule, in one place.</summary>
    private static string? ProjectDir(ResolvedSettings s)
        => s.ProjectFilePath is { } p ? Path.GetDirectoryName(p) : null;

    /// <summary>Wire word for a tool-set level — the spelling <c>ToolSetRegistry.TryParseLevel</c>
    /// reads back, so a level chosen in the panel is the level the file means.</summary>
    private static string ToolSetWord(string enumName) => enumName switch
    {
        "SkillDemand" => "skill_demand",
        "AgentDemand" => "agent_demand",
        _ => enumName.ToLowerInvariant()
    };

    private static RoleEditDto ToRoleDto(string name, bool active, SplaRoleSection r) => new()
    {
        Name = name,
        Active = active,
        Description = r.Description,
        Mode = r.Mode,
        ModelId = r.Model,
        CustomPrompt = r.CustomPrompt,
        LoopGuard = r.LoopGuard,
        LoopGuardRepeats = r.LoopGuardRepeats,
        ShellTimeoutSeconds = r.ShellTimeoutSeconds,
        AskTimeoutMinutes = r.AskTimeoutMinutes,
        SaveToolCalls = r.SaveToolCalls,
        SaveAttempts = r.SaveAttempts,
        PeerDebounceBaseSeconds = r.PeerDebounceBaseSeconds,
        PeerDebounceMaxSeconds = r.PeerDebounceMaxSeconds,
        PeerDepthCeiling = r.PeerDepthCeiling,
        PeerHardCap = r.PeerHardCap,
        SelfFeedingCap = r.SelfFeedingCap,
        Temperature = r.Temperature,
        ReasoningLevel = r.ReasoningLevel,
        Capabilities = r.Capabilities,
        Connections = r.Connections,
        Islands = r.Islands,
        ToolSets = r.ToolSets,
        TrustedDomains = r.TrustedDomains,
        AgentsMd = r.AgentsMd
    };

    private static SplaRoleSection ToRoleSection(RoleEditDto d) => new()
    {
        Description = Blank(d.Description),
        Mode = Blank(d.Mode),
        Model = Blank(d.ModelId),
        CustomPrompt = Blank(d.CustomPrompt),
        LoopGuard = d.LoopGuard,
        LoopGuardRepeats = d.LoopGuardRepeats,
        ShellTimeoutSeconds = d.ShellTimeoutSeconds,
        AskTimeoutMinutes = d.AskTimeoutMinutes,
        SaveToolCalls = d.SaveToolCalls,
        SaveAttempts = d.SaveAttempts,
        PeerDebounceBaseSeconds = d.PeerDebounceBaseSeconds,
        PeerDebounceMaxSeconds = d.PeerDebounceMaxSeconds,
        PeerDepthCeiling = d.PeerDepthCeiling,
        PeerHardCap = d.PeerHardCap,
        SelfFeedingCap = d.SelfFeedingCap,
        Temperature = d.Temperature,
        ReasoningLevel = Blank(d.ReasoningLevel),
        // Null and empty are different answers here, and only null means "inherit": an empty
        // capabilities list is a role that deliberately runs with none. The editor sends null for the
        // untouched case, so nothing collapses one into the other on the way through.
        Capabilities = Clean(d.Capabilities),
        Connections = Clean(d.Connections),
        Islands = Clean(d.Islands),
        TrustedDomains = Clean(d.TrustedDomains),
        ToolSets = d.ToolSets is { Count: > 0 } ? new Dictionary<string, string>(d.ToolSets) : null,
        AgentsMd = Blank(d.AgentsMd)
    };

    /// <summary>Trims a list's entries and drops the blanks, preserving the null/empty distinction:
    /// null stays null (inherit), a list that had only blanks in it becomes empty (declared none).</summary>
    private static List<string>? Clean(List<string>? list)
        => list?.Select(x => (x ?? "").Trim()).Where(x => x.Length > 0).ToList();

    // ── Token usage: session/project/machine totals ───────────────────────────

    public static UsageResultPayload GetUsage(AgentRuntime runtime) => new()
    {
        Session = ToScope(runtime.TokenUsageProject.Session),
        Project = ToScope(runtime.TokenUsageProject.Total),
        Machine = ToScope(runtime.TokenUsageGlobal.Total)
    };

    private static TokenUsageScopePayload ToScope(SPLA.Domain.Models.TokenUsageTotals t) => new()
    {
        PromptTokens = t.PromptTokens,
        CompletionTokens = t.CompletionTokens,
        Turns = t.Turns,
        TotalTokens = t.TotalTokens
    };

    // ── Agent settings: default mode + permission overrides ──────────────────

    private static readonly List<string> KnownThemes = ["dark", "emerald", "cream", "light"];
    private static readonly List<string> KnownDensities = ["nano", "mini", "norm", "max"];

    public static AgentSettingsPayload GetAgent(AgentRuntime runtime) => new()
    {
        CanPersist = runtime.Settings.ProjectFilePath != null,
        Mode = runtime.Settings.Mode.ToString(),
        Modes = Enum.GetNames<AgentMode>().ToList(),
        PermRead = runtime.Settings.PermRead,
        PermWrite = runtime.Settings.PermWrite,
        PermShell = runtime.Settings.PermShell,
        PermInternet = runtime.Settings.PermInternet,
        CustomPrompt = runtime.Settings.CustomPrompt,
        LoopGuard = runtime.Settings.LoopGuard,
        LoopGuardRepeats = runtime.Settings.LoopGuardRepeats,
        ShellTimeoutSeconds = runtime.Settings.ShellTimeoutSeconds,
        SaveToolCalls = runtime.Settings.SaveToolCalls,
        SaveAttempts = runtime.Settings.SaveAttempts,
        AgentsMd = runtime.Settings.AgentsMd.ToString().ToLowerInvariant(),
        ResourceSchemes = ResourceRegistry.For(runtime.Settings).Cards().Select(c => new ResourceSchemeDto
        {
            Scheme = c.Scheme,
            Summary = c.Summary,
            Verbs = c.Verbs.Select(VerbWord).ToList(),
            Enabled = c.Enabled
        }).ToList(),
        Theme = runtime.Settings.Theme,
        Density = runtime.Settings.Density,
        Themes = KnownThemes,
        Densities = KnownDensities,
        AutoOpenSubagents = runtime.Settings.AutoOpenSubagents
    };

    /// <summary>Lower-case wire word for a verb — kept identical to
    /// <c>SPLA.Agent.Composition.ResourceSchemesContributor.VerbWord</c> so the settings panel and the
    /// system prompt never disagree on what to call the same thing.</summary>
    private static string VerbWord(ResourceVerb verb) => verb switch
    {
        ResourceVerb.Read => "read",
        ResourceVerb.Exists => "exists",
        ResourceVerb.List => "list",
        ResourceVerb.Write => "write",
        ResourceVerb.Delete => "delete",
        ResourceVerb.MakeDir => "mkdir",
        _ => verb.ToString().ToLowerInvariant()
    };

    /// <summary>Persists agent mode + permission overrides to the .spla project (when present) and
    /// updates the live settings. Note: the system prompt is built once at startup, so a default-mode
    /// change takes effect for new chats/turns, not retroactively — per-chat mode still governs each chat.</summary>
    public static AgentSettingsPayload SaveAgent(AgentRuntime runtime, AgentSettingsPayload dto)
    {
        var read = Blank(dto.PermRead); var write = Blank(dto.PermWrite);
        var shell = Blank(dto.PermShell); var net = Blank(dto.PermInternet);

        if (Enum.TryParse<AgentMode>(dto.Mode, true, out var mode)) runtime.Settings.Mode = mode;
        runtime.Settings.PermRead = read; runtime.Settings.PermWrite = write;
        runtime.Settings.PermShell = shell; runtime.Settings.PermInternet = net;
        runtime.Settings.CustomPrompt = Blank(dto.CustomPrompt);
        var loopGuard = dto.LoopGuard ?? false;
        var loopRepeats = Math.Clamp(dto.LoopGuardRepeats ?? runtime.Settings.LoopGuardRepeats, 2, 20);
        runtime.Settings.LoopGuard = loopGuard;
        runtime.Settings.LoopGuardRepeats = loopRepeats;
        // 0 = disabled, same convention as AskTimeoutMinutes; anything else is clamped to a sane
        // floor so a typo can't turn every command effectively synchronous.
        var shellTimeout = Math.Max(0, dto.ShellTimeoutSeconds);
        if (shellTimeout is 0 or >= 5) runtime.Settings.ShellTimeoutSeconds = shellTimeout;
        shellTimeout = runtime.Settings.ShellTimeoutSeconds;
        if (runtime.Sandbox is SPLA.Domain.Host.PassthroughSandbox sandbox)
        {
            sandbox.SetShellSilentIdle(
                shellTimeout > 0 ? TimeSpan.FromSeconds(shellTimeout) : Timeout.InfiniteTimeSpan);
        }
        var saveToolCalls = dto.SaveToolCalls ?? false;
        runtime.Settings.SaveToolCalls = saveToolCalls;
        var saveAttempts = dto.SaveAttempts ?? false;
        runtime.Settings.SaveAttempts = saveAttempts;
        var agentsMd = Enum.TryParse<AgentsMdMode>(dto.AgentsMd, true, out var parsedAgentsMd)
            ? parsedAgentsMd
            : AgentsMdMode.Inject;
        runtime.Settings.AgentsMd = agentsMd;

        // Per-scheme switches. Only what the panel actually sent is touched — a scheme this project
        // never mentioned stays absent (enabled), rather than every known scheme getting written the
        // instant anyone saves the Agent tab.
        var registry = ResourceRegistry.For(runtime.Settings);
        if (dto.ResourceSchemeSwitches != null)
            foreach (var s in dto.ResourceSchemeSwitches)
            {
                if (string.IsNullOrWhiteSpace(s.Scheme)) continue;
                if (s.Enabled) runtime.Settings.ResourceSchemes.Remove(s.Scheme);
                else runtime.Settings.ResourceSchemes[s.Scheme] = false;
            }
        // Live: takes effect immediately, the same way a plugin's enable/disable does, without
        // waiting for the next turn to re-read settings.
        registry.ApplySwitches(runtime.Settings.ResourceSchemes);

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            (project.Agent ??= new SplaAgentSection()).Mode = Blank(dto.Mode);
            project.Agent.CustomPrompt = Blank(dto.CustomPrompt);
            // Write only non-default values so untouched projects keep a clean file.
            project.Agent.LoopGuard = loopGuard ? true : null;
            project.Agent.LoopGuardRepeats = loopRepeats != 3 ? loopRepeats : null;
            project.Agent.ShellTimeoutSeconds = shellTimeout != 120 ? shellTimeout : null;
            project.Agent.SaveToolCalls = saveToolCalls ? true : null;
            project.Agent.SaveAttempts = saveAttempts ? true : null;
            project.Agent.AgentsMd = agentsMd != AgentsMdMode.Inject ? "ignore" : null;
            var anyPerm = read != null || write != null || shell != null || net != null;
            project.Permissions = anyPerm
                ? new SplaPermissionsSection { Read = read, Write = write, Shell = shell, Internet = net }
                : null;
            project.Resources = runtime.Settings.ResourceSchemes.Count > 0
                ? new Dictionary<string, bool>(runtime.Settings.ResourceSchemes, StringComparer.OrdinalIgnoreCase)
                : null;
            ConfigLoader.SaveProjectSections(project, path, "agent", "permissions", "resources");
        }

        return GetAgent(runtime);
    }

    /// <summary>Persists the UI appearance (theme/density) plus <c>ui.auto_open_subagents</c> to the
    /// .spla project and mutates the live settings, then publishes <see cref="AppearanceChanged"/> so
    /// every window applies it. Kept separate from agent settings: these are low-stakes, instantly-
    /// reversible preferences that auto-apply on change with no Save step — unlike the transactional
    /// mode/permission edits (see root <c>AGENTS.md</c>, "Auto-apply vs Save"). <paramref
    /// name="autoOpenSubagents"/> defaults to the current value when the caller omits it, the same
    /// convention <paramref name="theme"/>/<paramref name="density"/> already use — a plain theme
    /// change must not silently reset it.</summary>
    public static void SaveAppearance(AgentRuntime runtime, string? theme, string? density, bool? autoOpenSubagents = null)
    {
        theme = Blank(theme) ?? runtime.Settings.Theme;
        density = Blank(density) ?? runtime.Settings.Density;
        var autoOpen = autoOpenSubagents ?? runtime.Settings.AutoOpenSubagents;
        runtime.Settings.Theme = theme;
        runtime.Settings.Density = density;
        runtime.Settings.AutoOpenSubagents = autoOpen;

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            (project.Ui ??= new()).Theme = theme;
            project.Ui.Density = density;
            // Only when true — an untouched project keeps a clean file, same convention agent: uses
            // for every other off-by-default flag (loop_guard, save_tool_calls, ...).
            project.Ui.AutoOpenSubagents = autoOpen ? true : null;
            ConfigLoader.SaveProjectSections(project, path, "ui");
        }

        runtime.Events.Publish(new AppearanceChanged(theme, density, autoOpen));
    }

    /// <summary>Persists the interface language to the machine layer (<c>~/.spla/defaults.yaml</c>,
    /// <c>ui.language</c>) and mutates the live settings so the next <c>welcome</c> carries it.
    /// <para>Not written to the project manifest, and not broadcast: see
    /// <see cref="Contracts.LanguagePayload"/> for both reasons. The machine layer is also the only
    /// storage that survives here at all — the web client is served from an ephemeral loopback port,
    /// so its localStorage is wiped by a changed origin on every launch, which is exactly the bug
    /// this method exists to fix.</para></summary>
    public static void SaveLanguage(AgentRuntime runtime, string? language)
    {
        var lang = Blank(language);
        if (lang is null) return;

        runtime.Settings.Language = lang;
        var defaults = ConfigLoader.LoadDefaults();
        (defaults.Ui ??= new SplaUiSection()).Language = lang;
        ConfigLoader.SaveDefaults(defaults);
    }

    // ── MCP over HTTP: whether POST /mcp is offered, and a fixed port for it ─

    public static McpSettingsPayload GetMcp(AgentRuntime runtime) => new()
    {
        CanPersist = runtime.Settings.ProjectFilePath != null,
        Enabled = runtime.Settings.McpEnabled,
        Port = runtime.Settings.McpPort
    };

    /// <summary>Persists to the .spla project (when present) and mutates the live
    /// <see cref="ResolvedSettings"/> so the next read (and the next <c>spla serve</c> start) sees it.
    /// Does NOT touch a currently running listener — Kestrel binds its port once, at startup, the same
    /// way a plugin enable flag needs a restart to load an assembly.</summary>
    public static McpSettingsPayload SaveMcp(AgentRuntime runtime, McpSettingsPayload dto)
    {
        runtime.Settings.McpEnabled = dto.Enabled;
        runtime.Settings.McpPort = dto.Port is > 0 ? dto.Port : null;

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            // Both halves of mcp: (outward Enabled/Port, inward Servers) are written together here —
            // this save touched only the outward half, so the inward half carries through unchanged
            // from the live ResolvedSettings rather than being dropped. See BuildMcpSection.
            project.Mcp = BuildMcpSection(runtime.Settings.McpEnabled, runtime.Settings.McpPort, runtime.Settings.McpServers);
            ConfigLoader.SaveProjectSections(project, path, "mcp");
        }

        return GetMcp(runtime);
    }

    // ── MCP servers: foreign servers this project consumes, and their live status ─

    /// <summary>Builds the configured server list merged with live status from
    /// <see cref="McpClientManager.Servers"/> by id. A configured server with no matching live entry
    /// yet (still connecting, or added to config after this process started) gets
    /// <see cref="McpServerDto.State"/> = null rather than a thrown exception — it is a perfectly
    /// ordinary state, not an error.</summary>
    public static McpServersPayload GetMcpServers(AgentRuntime runtime)
    {
        var live = runtime.McpClients.Servers.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);

        return new McpServersPayload
        {
            CanPersist = runtime.Settings.ProjectFilePath != null,
            Servers = runtime.Settings.McpServers.Select(s =>
            {
                live.TryGetValue(s.Id ?? "", out var status);
                return new McpServerDto
                {
                    Id = s.Id ?? "",
                    Name = s.Name,
                    Enabled = s.Enabled != false,
                    Transport = s.Transport ?? "stdio",
                    Command = s.Command,
                    Args = s.Args,
                    Cwd = s.Cwd,
                    // References only, never resolved values — agents/secrets.md. Nothing here calls
                    // SecretResolver; resolution happens once, at connect time, in McpClientManager.
                    Env = s.Env,
                    Url = s.Url,
                    Headers = s.Headers,
                    Description = s.Description,
                    Origin = string.Equals(s.Origin, "named", StringComparison.OrdinalIgnoreCase) ? "named" : "unnamed",
                    Level = s.Level,
                    State = status?.State.ToString(),
                    LastError = status?.LastError,
                    ToolCount = status?.ToolCount ?? 0
                };
            }).ToList()
        };
    }

    /// <summary>Replaces the configured server list and persists it. Does no naming/collision
    /// validation — <c>McpToolNaming</c>/<c>McpHost</c> already do that at connect time, and duplicating
    /// it here would be a second, possibly disagreeing, answer to the same question. Returns
    /// <see cref="GetMcpServers"/> so the reply carries live status immediately, not just what was
    /// just written (a server this process already connected keeps showing its real state).</summary>
    public static McpServersPayload SaveMcpServers(AgentRuntime runtime, McpServersPayload dto)
    {
        var sections = dto.Servers
            .Where(d => !string.IsNullOrWhiteSpace(d.Id))
            .Select(d => new SplaMcpServerSection
            {
                Id = d.Id,
                Name = d.Name,
                Enabled = d.Enabled ? null : false,
                Transport = d.Transport,
                Command = d.Command,
                Args = d.Args,
                Cwd = d.Cwd,
                Env = d.Env,
                Url = d.Url,
                Headers = d.Headers,
                Description = d.Description,
                Origin = string.Equals(d.Origin, "named", StringComparison.OrdinalIgnoreCase) ? "named" : null,
                Level = d.Level
            })
            .ToList();

        runtime.Settings.McpServers = sections;

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            // Symmetric to SaveMcp: this save touched only the server list, so the outward
            // Enabled/Port half carries through unchanged from the live ResolvedSettings.
            project.Mcp = BuildMcpSection(runtime.Settings.McpEnabled, runtime.Settings.McpPort, sections);
            ConfigLoader.SaveProjectSections(project, path, "mcp");
        }

        return GetMcpServers(runtime);
    }

    /// <summary>Retries one already-tracked server's connection (<see cref="McpClientManager.ReconnectAsync"/>)
    /// and returns the refreshed status regardless of whether the retry succeeded — the status list
    /// itself is what shows the outcome, there is nothing else worth returning.</summary>
    public static async Task<McpServersPayload> ReconnectMcpServer(AgentRuntime runtime, string serverId, CancellationToken ct = default)
    {
        await runtime.McpClients.ReconnectAsync(serverId, ct);
        return GetMcpServers(runtime);
    }

    /// <summary>The single place that builds <c>project.Mcp</c> from both halves of the section —
    /// outward (Enabled/Port) and inward (Servers) — so neither <see cref="SaveMcp"/> nor
    /// <see cref="SaveMcpServers"/> can construct a section that silently drops the half it did not
    /// touch. Null only when every field is at its default, so an untouched project stays free of an
    /// "mcp:" section, same convention as <see cref="SaveAgent"/>.</summary>
    private static SplaMcpSection? BuildMcpSection(bool enabled, int? port, List<SplaMcpServerSection> servers)
    {
        if (!enabled && port is not > 0 && servers.Count == 0) return null;
        return new SplaMcpSection
        {
            Enabled = enabled ? true : null,
            Port = port,
            Servers = servers.Count > 0 ? servers : null
        };
    }

    // ── Plugins: enable/disable + custom prompt + opaque settings blob ───────

    public static PluginsPayload GetPlugins(AgentRuntime runtime)
    {
        var payload = new PluginsPayload
        {
            CanPersist = runtime.Settings.ProjectFilePath != null,
            // Enable/disable applies LIVE: disable gates exposure (tools/prompt vanish next turn),
            // enable lazily loads a plugin that was skipped at startup (see SavePlugins).
            RestartToApply = false
        };

        foreach (var d in runtime.PluginManager.GetPlugins())
        {
            runtime.Settings.Plugins.TryGetValue(d.Meta.Id, out var section);
            payload.Plugins.Add(new PluginEditDto
            {
                Id = d.Meta.Id,
                Name = d.Meta.Metadata.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n) ? n : d.Meta.Id,
                Description = Blank(d.Meta.Description),
                Type = d.Meta.Type,
                Version = d.Meta.Version,
                // Prefer the live settings section (reflects edits made this session); the descriptor's
                // UserEnabled is fixed at startup and would otherwise mask an unsaved/just-saved toggle.
                Enabled = section?.Enabled ?? d.UserEnabled,
                // The level as written, not as resolved: a set with no entry must show as "follows the
                // enable flag", otherwise saving the panel back would freeze a derived level into the file.
                Level = runtime.Settings.ToolSets.GetValueOrDefault(d.Meta.Id),
                State = d.EffectiveState.ToString(),
                StateReason = string.IsNullOrWhiteSpace(d.EffectiveStateReason) ? null : d.EffectiveStateReason,
                CustomPrompt = section?.CustomPrompt,
                SettingsJson = ConfigLoader.BlobToJson(section?.Settings),
                WebSettingsUrl = PluginAssetUrl(d.Meta.Id, d.Meta.WebSettingsEntry),
                WebPanelUrl = PluginAssetUrl(d.Meta.Id, d.Meta.WebPanelEntry),
                PanelTitle = Blank(d.Meta.PanelTitle),
                PanelIcon = Blank(d.Meta.PanelIcon)
            });
        }
        return payload;
    }

    /// <summary>The client-visible URL of one of a plugin's prebuilt web assets (settings module,
    /// panel module), or null when the manifest declares none. Served by the generic
    /// <c>/plugin-assets/</c> route — the host never opens or interprets the file.</summary>
    private static string? PluginAssetUrl(string pluginId, string? entry)
        => string.IsNullOrWhiteSpace(entry)
            ? null
            : $"/plugin-assets/{Uri.EscapeDataString(pluginId)}/{entry.Replace('\\', '/')}";

    /// <summary>Persists plugin enable flags, custom prompts and opaque settings blobs to the .spla
    /// project and mutates the live settings. Per-tool toggles (<c>tools:</c>) are preserved untouched.
    /// Enable/disable only takes effect on the next service start (plugins are loaded once).</summary>
    public static PluginsPayload SavePlugins(AgentRuntime runtime, IEnumerable<PluginEditDto> incoming)
    {
        var path = runtime.Settings.ProjectFilePath;
        SplaProject? project = path != null ? ConfigLoader.LoadProjectRaw(path) : null;

        foreach (var dto in incoming)
        {
            if (string.IsNullOrWhiteSpace(dto.Id)) continue;

            // Preserve anything the web editor doesn't touch (per-tool toggles) from the existing section.
            var existing = (project?.Plugins?.GetValueOrDefault(dto.Id))
                           ?? (runtime.Settings.Plugins.TryGetValue(dto.Id, out var s) ? s : null);

            Dictionary<string, object>? blob;
            try { blob = ConfigLoader.BlobFromJson(dto.SettingsJson); }
            catch { blob = existing?.Settings; }   // bad JSON → keep what was there

            var merged = new SplaPluginSection
            {
                Enabled = dto.Enabled,
                CustomPrompt = Blank(dto.CustomPrompt),
                Settings = blob,
                Tools = existing?.Tools
            };

            if (project != null) { (project.Plugins ??= new())[dto.Id] = merged; }
            runtime.Settings.Plugins[dto.Id] = merged;

            // The level lives in its own section: it is a property of the SET, and the plugin section
            // is about the supplier. An empty level clears the entry so the set goes back to following
            // the enable flag rather than being pinned to whatever it happened to resolve to.
            if (string.IsNullOrWhiteSpace(dto.Level))
            {
                runtime.Settings.ToolSets.Remove(dto.Id);
                project?.ToolSets?.Remove(dto.Id);
            }
            else if (ToolSetRegistry.TryParseLevel(dto.Level, out var level))
            {
                var written = ToolSetRegistry.Format(level);
                runtime.Settings.ToolSets[dto.Id] = written;
                if (project != null) (project.ToolSets ??= new())[dto.Id] = written;
            }
        }

        if (project != null && path != null) ConfigLoader.SaveProjectSections(project, path, "plugins", "toolsets");

        // Live ENABLE: a plugin that was disabled at startup never got its assembly loaded — load it
        // now and expose its tools immediately (disable needs nothing: exposure is gated per call).
        foreach (var dto in incoming)
            if (dto.Enabled != false && !string.IsNullOrWhiteSpace(dto.Id))
                foreach (var tool in runtime.PluginManager.EnsureLoaded(dto.Id))
                    runtime.McpHost.RegisterTool(tool);

        // A plugin toggle moves skills too: the plugin's own bundled skills appear or vanish, and a
        // skill elsewhere that required one of its tools becomes available or blocked. Rebuild here
        // rather than leaving the skill list resolved against the tool surface as it was at startup.
        runtime.RefreshSkillCapabilities();

        return GetPlugins(runtime);
    }

    // ── Skills: per-skill switches over the source registry ──────────────────

    public static SkillsPayload GetSkills(AgentRuntime runtime)
    {
        var payload = new SkillsPayload { CanPersist = runtime.Settings.ProjectFilePath != null };

        // Both halves of the fond as one list. A person needs to see everything they have, not the
        // half they happen to own — the prescribed rows are simply marked as not editable in place.
        var declared = runtime.Settings.EffectiveSkillSources()
            .GroupBy(s => s.Id ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);
        var grants = runtime.Settings.SkillTrustStore;

        foreach (var source in runtime.SkillLibrary.Sources)
        {
            var path = (source as SPLA.Library.Sources.DirectorySkillSource)?.RootPath;
            declared.TryGetValue(source.Id, out var entry);

            payload.Sources.Add(new SkillSourceDto
            {
                Id = source.Id,
                Label = source.Label,
                Trust = source.Trust.ToString(),
                Level = source.Level.ToString(),
                Path = path,
                Origin = (entry?.Origin ?? SourceOrigin.Machine).ToString(),
                Enabled = true,   // a switched-off branch never becomes a source; see below
                Editable = entry?.Origin == SourceOrigin.Granted,
                TrustGranted = path is not null && grants?.IsGranted(path) == true
            });
        }

        // Switched-off branches are not sources, so the loop above cannot show them — and a branch
        // that vanishes from the panel the moment it is turned off is one nobody can turn back on.
        foreach (var (id, entry) in declared)
        {
            if (entry.Enabled != false || payload.Sources.Any(s => s.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                continue;

            payload.Sources.Add(new SkillSourceDto
            {
                Id = id,
                Label = entry.Label ?? id,
                Trust = "Untrusted",
                Level = "OnShelf",
                Path = entry.Path,
                Origin = entry.Origin.ToString(),
                Enabled = false,
                Editable = entry.Origin == SourceOrigin.Granted
            });
        }

        // Holdings, not Catalog: an unavailable skill must stay visible WITH its reason, otherwise
        // the panel silently loses the one thing the user needs in order to fix it.
        foreach (var skill in runtime.SkillLibrary.Holdings())
            payload.Skills.Add(new CapabilityDto
            {
                Id = skill.Id,
                Address = skill.Address,
                Kind = "skill",
                // What the model would be shown: bare while the name is unique, qualified once it is
                // not, so the panel and the prompt call the same book the same thing.
                Name = skill.DisplayId,
                Description = skill.Description,
                Enabled = skill.IsEnabled,
                Tags = skill.Tags.ToList(),
                State = skill.State.ToString(),
                StateReason = string.IsNullOrWhiteSpace(skill.StateReason) ? null : skill.StateReason,
                Source = skill.SourceId,
                SourceLabel = skill.SourceLabel,
                MissingTools = skill.MissingTools.ToList(),
                MissingFeatures = skill.MissingFeatures.ToList(),
                MissingPlugins = skill.MissingPlugins.ToList()
            });

        return payload;
    }

    /// <summary>Persists per-skill switches to <c>skills.items</c> and applies them live — skills are
    /// read on demand, so unlike plugin assemblies nothing needs a restart. The <c>sources</c> half of
    /// the section is left untouched: this editor switches skills on and off, it does not repoint
    /// where they come from.
    ///
    /// <para>Written under the full address, never the bare id. A row in this panel is one edition of
    /// one book, and the person clicking it is looking at its branch; a bare key would be a statement
    /// about every branch at once, which is a legitimate thing to write by hand and a terrible thing
    /// to produce by clicking.</para></summary>
    public static SkillsPayload SaveSkills(AgentRuntime runtime, IEnumerable<CapabilityDto> incoming)
    {
        foreach (var dto in incoming)
        {
            var key = !string.IsNullOrWhiteSpace(dto.Address) ? dto.Address : dto.Id;
            if (string.IsNullOrWhiteSpace(key)) continue;
            runtime.Settings.Skills[key] = new SplaSkillSection { Enabled = dto.Enabled };
        }

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            var section = project.Skills ??= new SplaSkillsSection();
            section.Items ??= new Dictionary<string, SplaSkillSection>();
            foreach (var kvp in runtime.Settings.Skills) section.Items[kvp.Key] = kvp.Value;
            ConfigLoader.SaveProjectSections(project, path, "skills");
        }

        runtime.SkillLibrary.ApplySettings(runtime.Settings.Skills);
        return GetSkills(runtime);
    }

    // ── Skill sources: the branches this person owns ─────────────────────────

    /// <summary>The editable half of the fond. Prescribed entries are not returned: they are
    /// read-only by construction and already travel with <see cref="GetSkills"/>, and offering them
    /// here would invite a client to save them somewhere they must not be saved.</summary>
    public static SkillSourcesPayload GetSkillSources(AgentRuntime runtime)
    {
        var payload = new SkillSourcesPayload();
        foreach (var entry in runtime.Settings.SkillSourceStore?.Load() ?? [])
            payload.Sources.Add(new SkillSourceEditDto
            {
                Id = entry.Id ?? string.Empty,
                Path = entry.Path,
                Label = entry.Label,
                Level = entry.Level,
                Enabled = entry.Enabled ?? true
            });

        return payload;
    }

    /// <summary>
    /// Replaces this person's branch list and rebuilds the fond live.
    ///
    /// <para>Written to their own store — never to the project file. That is the whole point of the
    /// second store: "I added a folder from my D: drive" is one person's decision, and committing it
    /// would deliver that decision to everyone who clones the repository.</para>
    ///
    /// <para>Trust is NOT settable here. A new branch arrives untrusted and is vouched for by
    /// <see cref="SetSkillSourceTrust"/>, which is a separate act with a separate confirmation.</para>
    /// </summary>
    public static SkillsPayload SaveSkillSources(AgentRuntime runtime, IEnumerable<SkillSourceEditDto> incoming)
    {
        var entries = new List<SplaSkillSourceSection>();
        foreach (var dto in incoming)
        {
            var id = dto.Id?.Trim();
            if (string.IsNullOrWhiteSpace(id)) continue;

            entries.Add(new SplaSkillSourceSection
            {
                Id = id,
                // A row that only switches an inherited branch off carries no path, and must not
                // invent a type either — the overlay inherits both from the entry underneath.
                Type = string.IsNullOrWhiteSpace(dto.Path) ? null : "directory",
                Path = string.IsNullOrWhiteSpace(dto.Path) ? null : dto.Path.Trim(),
                Label = string.IsNullOrWhiteSpace(dto.Label) ? null : dto.Label.Trim(),
                Level = string.IsNullOrWhiteSpace(dto.Level) ? null : dto.Level.Trim(),
                Enabled = dto.Enabled ? null : false,
                Origin = SourceOrigin.Granted
            });
        }

        runtime.Settings.SkillSourceStore?.Save(entries);
        runtime.RebuildSkillSources();
        return GetSkills(runtime);
    }

    /// <summary>
    /// Records or withdraws approval of a branch's contents.
    ///
    /// <para>Addressed by the branch's id here, because that is what the person clicked, but STORED
    /// against the resolved folder — approval is about contents, and contents live at a location.
    /// Rename the folder and the grant does not follow it.</para>
    /// </summary>
    public static SkillsPayload SetSkillSourceTrust(AgentRuntime runtime, string sourceId, bool trusted)
    {
        var source = runtime.SkillLibrary.Sources
            .FirstOrDefault(s => s.Id.Equals(sourceId, StringComparison.OrdinalIgnoreCase));

        if (source is SPLA.Library.Sources.DirectorySkillSource dir &&
            runtime.Settings.SkillTrustStore is { } grants)
        {
            if (trusted) grants.Grant(dir.RootPath);
            else grants.Revoke(dir.RootPath);

            runtime.RebuildSkillSources();
        }

        return GetSkills(runtime);
    }

    // ── Built-in capabilities: the agent.capabilities set ────────────────────

    public static FeaturesPayload GetFeatures(AgentRuntime runtime)
    {
        var payload = new FeaturesPayload { CanPersist = runtime.Settings.ProjectFilePath != null };

        // Resolved from the LIVE setting rather than runtime.HasFeature, which is frozen at startup:
        // after a save the panel must show what was saved, while RestartToApply explains that the
        // tools themselves follow on the next start.
        var enabledIds = SPLA.MCP.Core.Agent.AgentFeatureCatalog
            .Resolve(runtime.Settings.Capabilities)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var id in SPLA.MCP.Core.Agent.AgentFeatureCatalog.Order)
        {
            // An implied capability is the underside of another one, not a choice: it has no switch
            // here, and it is not named in anyone's "needs …" badge either — a badge pointing at a row
            // that does not exist reads as a broken list, and there is nothing the user could do about
            // it anyway. See AgentFeatureCatalog.Implied.
            if (SPLA.MCP.Core.Agent.AgentFeatureCatalog.IsImplied(id)) continue;

            var enabled = enabledIds.Contains(id);
            payload.Features.Add(new CapabilityDto
            {
                Id = id,
                Kind = "builtin",
                Name = id,
                Description = SPLA.MCP.Core.Agent.AgentFeatureCatalog.DescriptionOf(id),
                Enabled = enabled,
                State = enabled ? "Enabled" : "DisabledByUser",
                Requires = SPLA.MCP.Core.Agent.AgentFeatureCatalog.RequiresOf(id)
                    .Where(dep => !SPLA.MCP.Core.Agent.AgentFeatureCatalog.IsImplied(dep))
                    .ToList()
            });
        }

        return payload;
    }

    /// <summary>Persists the enabled built-in set to <c>agent.capabilities</c>. Dependencies are
    /// resolved through the catalog before writing, so the stored list is always self-consistent —
    /// enabling core.checkpoints without core.memory would otherwise produce a file that silently
    /// means something else than it says. Takes effect on the next start: feature tools register once.</summary>
    public static FeaturesPayload SaveFeatures(AgentRuntime runtime, IEnumerable<CapabilityDto> incoming)
    {
        var selected = incoming.Where(f => f.Enabled && !string.IsNullOrWhiteSpace(f.Id))
                               .Select(f => f.Id).ToList();
        var resolved = SPLA.MCP.Core.Agent.AgentFeatureCatalog.Resolve(selected).ToList();

        // The full catalog means "no restriction" — store null rather than an exhaustive list, so a
        // capability added in a future version is enabled by default instead of silently missing.
        // Implied ids are absent from the panel but not from this count, and they need not be: every
        // implied id is required by some offered one, so ticking the whole panel resolves them back in
        // and the counts still match.
        var isFullSet = resolved.Count == SPLA.MCP.Core.Agent.AgentFeatureCatalog.Order.Count;
        runtime.Settings.Capabilities = isFullSet ? null : resolved;

        var path = runtime.Settings.ProjectFilePath;
        if (path != null)
        {
            var project = ConfigLoader.LoadProjectRaw(path);
            (project.Agent ??= new SplaAgentSection()).Capabilities = isFullSet ? null : resolved;
            ConfigLoader.SaveProjectSections(project, path, "agent");
        }

        return GetFeatures(runtime);
    }

    /// <summary>
    /// Writes one layer — but only when this save has something to say about it: entries to write, or
    /// a file already there whose entries may have just been moved out or deleted.
    /// <para>
    /// A save that mentions no user connection and finds no user file must leave the filesystem
    /// alone. Writing "no connections here" unasked plants a file in the caller's own home — for a
    /// person, a file they never made; for a test using the machine's real home, a fixture every
    /// later test then reads. Absent and empty are different statements, and only the second one is
    /// ours to make.
    /// </para>
    /// </summary>
    private static void SaveLayer(string path, List<SplaConnectionSection> connections)
    {
        if (connections.Count == 0 && !File.Exists(path)) return;
        ConfigLoader.SaveConnectionLayer(path, connections);
    }

    /// <summary>One layer's worth of the saved list, in the order the editor sent it.</summary>
    private static List<SplaConnectionSection> ForScope(
        IEnumerable<SplaConnectionSection> sections, ConnectionScope scope)
        => sections.Where(c => c.Scope == scope).ToList();

    /// <summary>Identity of a connection entry as the editor and the layer files see it: the pair, not
    /// the id alone. Two layers may declare the same id, and each is its own entry.</summary>
    private static readonly IEqualityComparer<(ConnectionScope Scope, string Id)> ScopedId =
        new ScopedIdComparer();

    private sealed class ScopedIdComparer : IEqualityComparer<(ConnectionScope Scope, string Id)>
    {
        public bool Equals((ConnectionScope Scope, string Id) a, (ConnectionScope Scope, string Id) b)
            => a.Scope == b.Scope && string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((ConnectionScope Scope, string Id) x)
            => HashCode.Combine(x.Scope, StringComparer.OrdinalIgnoreCase.GetHashCode(x.Id));
    }

    private static SplaConnectionSection ToSection(
        ConnectionEditDto d,
        IReadOnlyDictionary<(ConnectionScope, string), SplaConnectionSection> stored,
        IReadOnlyDictionary<string, SplaConnectionSection> storedAnyLayer)
    {
        var id = string.IsNullOrWhiteSpace(d.Id) ? Slug(d.Name ?? "") : d.Id.Trim();

        // The entry this row IS, not merely one that shares its name: credentials and unspoken fields
        // fall back to the same layer's stored entry. Only a client that named no scope falls back to
        // whatever layer happens to hold the id.
        var previous = ConnectionScopes.TryParse(d.Scope, out var declaredScope)
            ? stored.GetValueOrDefault((declaredScope, id))
            : storedAnyLayer.GetValueOrDefault(id);

        return new SplaConnectionSection
        {
            Id = id,
            // Where this entry lives. A client that says nothing keeps the entry where it already
            // was — never "project by default", which would let an editor that has not learned about
            // scopes drag a person's own keys into a repository just by pressing Save. Only an entry
            // nobody has stored anywhere is new, and a new one belongs to the project being edited.
            Scope = ConnectionScopes.TryParse(d.Scope, out _)
                ? declaredScope
                : previous?.Scope ?? ConnectionScope.Project,
            Name = string.IsNullOrWhiteSpace(d.Name) ? null : d.Name.Trim(),
            Provider = Blank(d.Provider),
            Endpoint = Blank(d.Endpoint),
            ApiKey = Credential(d.ApiKey, d.ApiKeyIsLiteral, previous?.ApiKey),
            AdminKey = Credential(d.AdminKey, d.AdminKeyIsLiteral, previous?.AdminKey),
            SwapModel = d.SwapModel,
            // A client that says nothing about the schedule keeps the one already configured: the
            // editor is not the only way these get set, and a panel unaware of them must not wipe them.
            Retry = d.Retry is { } r
                ? new SplaRetrySection
                {
                    Attempts = Math.Max(1, r.Attempts),
                    MinDelay = Math.Max(0, r.MinDelay),
                    Step = Math.Max(1, r.Step),
                    MaxDelay = Math.Max(0, r.MaxDelay),
                    Total = Math.Max(0, r.Total)
                }
                : previous?.Retry ?? new SplaRetrySection(),
            MinRequestInterval = Math.Max(0, d.MinRequestInterval),
            Models = DedupeModelIds(d.Models
                .Select(m => ToModelSection(m, id))
                .Where(m => !string.IsNullOrWhiteSpace(m.Id))
                .ToList())
        };
    }

    /// <summary>Maps one model row. The id is derived from the wire model string first, then the
    /// entry's name, prefixed with the owning connection — the readable default for the common case
    /// where two connections carry the same model and a bare "opus" would collide across them.
    /// <para>An id typed (or auto-filled by an older editor) as exactly the bare connection id names
    /// nothing about which model it is — that degenerate default is treated the same as blank so it
    /// gets regenerated from what the row actually points at, instead of being kept forever.</para>
    /// </summary>
    private static SplaModelSection ToModelSection(ModelEditDto d, string connectionId)
    {
        var explicitId = d.Id?.Trim();
        var useExplicit = !string.IsNullOrWhiteSpace(explicitId)
            && !string.Equals(explicitId, connectionId, StringComparison.OrdinalIgnoreCase);
        var raw = useExplicit ? explicitId! : Slug($"{connectionId}-{d.Model ?? d.Name ?? ""}");
        return new SplaModelSection
        {
            Id = raw,
            Name = string.IsNullOrWhiteSpace(d.Name) ? null : d.Name.Trim(),
            Default = d.Default,
            Model = Blank(d.Model),
            ContextLength = d.ContextLength is > 0 ? d.ContextLength : null,
            PromptCache = d.PromptCache is false ? false : null,
            Temperature = d.Temperature
        };
    }

    /// <summary>Makes derived ids unique instead of silently dropping the collision. Two freshly added
    /// rows with nothing typed yet both derive the same blank-based id from <see cref="ToModelSection"/>;
    /// renumbering the later ones keeps every row the user added instead of discarding all but one.</summary>
    private static List<SplaModelSection> DedupeModelIds(List<SplaModelSection> models)
    {
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in models)
        {
            if (!seen.TryGetValue(m.Id, out var count))
            {
                seen[m.Id] = 1;
                continue;
            }
            string candidate;
            do
            {
                count++;
                candidate = $"{m.Id}-{count}";
            } while (seen.ContainsKey(candidate));
            seen[m.Id] = count;
            seen[candidate] = 1;
            m.Id = candidate;
        }
        return models;
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>The reference to publish for a stored credential: the pointer itself, or nothing at
    /// all when the project holds a literal. Sending a literal to a client would defeat the point of
    /// storing references at all — the editor gets a flag instead.</summary>
    private static string? Reference(string? stored)
        => SecretRef.IsReference(stored) ? stored : null;

    /// <summary>True when something is stored and it is key material rather than a pointer.</summary>
    private static bool IsLiteral(string? stored)
        => !string.IsNullOrWhiteSpace(stored) && !SecretRef.IsReference(stored);

    /// <summary>
    /// Decides what one credential field becomes on save, given what the editor sent and what is on
    /// disk. Three cases, and the middle one is the reason this is not a plain assignment:
    /// <list type="bullet">
    ///   <item>a reference (or any non-empty value) — the new value, as sent;</item>
    ///   <item>blank with <paramref name="keepLiteral"/> — the untouched literal the editor was never
    ///   shown; it stays exactly as it was, so merely opening the panel cannot erase a key;</item>
    ///   <item>blank without it — an explicit clear, which is how the user removes a credential.</item>
    /// </list>
    /// </summary>
    private static string? Credential(string? incoming, bool keepLiteral, string? stored)
    {
        var value = Blank(incoming);
        if (value != null) return value;
        return keepLiteral && IsLiteral(stored) ? stored : null;
    }

    private static string Slug(string s)
    {
        var chars = s.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = new string(chars).Trim('-');
        return string.IsNullOrEmpty(slug) ? "conn-" + Guid.NewGuid().ToString("N")[..6] : slug;
    }
}
