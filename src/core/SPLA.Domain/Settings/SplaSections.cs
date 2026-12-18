using YamlDotNet.Serialization;

namespace SPLA.Domain.Settings;

/// <summary>
/// Agent behavior section — mode and instruction files.
/// </summary>
public class SplaAgentSection
{
    [YamlMember(Alias = "mode")]
    public string? Mode { get; set; }

    [YamlMember(Alias = "instructions")]
    public List<string>? Instructions { get; set; }

    [YamlMember(Alias = "compact_tail_messages")]
    public int? CompactTailMessages { get; set; }

    [YamlMember(Alias = "custom_prompt")]
    public string? CustomPrompt { get; set; }

    /// <summary>How the project's AGENTS.md tree reaches the prompt — <c>inject</c> or <c>ignore</c>.
    /// Null inherits from the machine layer; see <see cref="SPLA.Domain.Models.AgentsMdMode"/> and
    /// <c>ADR_20260911-2_agent_agents-md-scopes.md</c>.</summary>
    [YamlMember(Alias = "agents_md")]
    public string? AgentsMd { get; set; }

    /// <summary>Guard against machine-gun tool loops (a small-local-model failure mode). Only
    /// rapid identical calls with identical results and no commentary count; the first trip asks
    /// the model in-band whether it is stuck, a rebuilt streak stops the turn. **On by default** —
    /// deliberate polling (ssh_session_wait etc.) changes the result or takes longer than the ten-second
    /// window, so it does not trip. Set false here for a project where it proves otherwise.</summary>
    [YamlMember(Alias = "loop_guard")]
    public bool? LoopGuard { get; set; }

    /// <summary>How many suspicious consecutive repeats trigger each stage (default 3).</summary>
    [YamlMember(Alias = "loop_guard_repeats")]
    public int? LoopGuardRepeats { get; set; }

    /// <summary>Minutes an unanswered permission/clarify question is kept before it is denied.
    /// Generous on purpose — a person who walked away should be able to come back and answer —
    /// and 0 means no limit at all. See <c>PendingAskStore</c>.</summary>
    [YamlMember(Alias = "ask_timeout_minutes")]
    public int? AskTimeoutMinutes { get; set; }

    /// <summary>Seconds a shell command run via <c>system_run_shell</c> may sit completely silent
    /// before the tool returns control with <c>Status: running</c> instead of continuing to wait
    /// (default 120 — see <c>LocalShell.DefaultSilentIdle</c>). This is not a hard cutoff: the
    /// command itself is untouched and can be resumed with <c>system_resume_shell</c>, but a caller
    /// that never resumes sees it as a stall. 0 disables the check entirely — the tool call waits
    /// until the command exits or asks a question, however long that takes.</summary>
    [YamlMember(Alias = "shell_timeout_seconds")]
    public int? ShellTimeoutSeconds { get; set; }

    /// <summary>How many finished spawned sessions to keep on disk, newest first (default 200).
    /// <c>0</c> keeps none; negative disables trimming entirely. Never touches a session with a run
    /// still in progress — see <c>docs/adr/ADR_20260902_core_session-unification.md</c> §2.3.
    /// Project-level only; not part of <see cref="SplaRoleSection"/> — retention is a disk policy of
    /// the project, not a behaviour a role narrows.</summary>
    [YamlMember(Alias = "spawned_retention")]
    public int? SpawnedRetention { get; set; }

    /// <summary>Enabled built-in agent capabilities (dotted "core.*" feature ids — see
    /// <c>SPLA.MCP.Core.Agent.AgentFeatureCatalog</c>). Null (key absent) = every feature enabled,
    /// the historical behaviour. Empty list = no built-in feature (only the mode preamble,
    /// instructions, custom_prompt, and plugins remain). Unknown ids are ignored with a warning;
    /// a feature's dependencies are auto-enabled.</summary>
    [YamlMember(Alias = "capabilities")]
    public List<string>? Capabilities { get; set; }

    /// <summary>
    /// Domains the operator vouches for. Naming a source is what makes it a named one, so content
    /// fetched from these stops being part of the open web and stops raising the chat's doubt flag —
    /// an internal wiki is not a stranger's page.
    ///
    /// <para>Matched on the host, with subdomains included: <c>corp.local</c> covers
    /// <c>wiki.corp.local</c>. Accumulates across layers rather than being overridden, because a
    /// project vouching for its own wiki must not silently drop what the machine layer vouched
    /// for.</para>
    /// </summary>
    [YamlMember(Alias = "trusted_domains")]
    public List<string>? TrustedDomains { get; set; }

    /// <summary>Persist the full tool-call/tool-result trace (arguments and outputs) alongside the
    /// human-readable chat, not just the final text. Off by default — most of that trace is
    /// diagnostic noise nobody re-reads, and it bloats the chat file. Turn on when you actually need
    /// to reconstruct exactly what an agent did, not just what it said.</summary>
    [YamlMember(Alias = "save_tool_calls")]
    public bool? SaveToolCalls { get; set; }

    /// <summary>Persist abandoned-generation records — the repetition guard's discarded attempts,
    /// captured text included — alongside the chat. Off by default: each one can run to several kB,
    /// and most chats never trip the guard at all. Deliberately a bool, not a set of levels: the
    /// generation that succeeded IS the final message and is always stored regardless of this flag,
    /// so there is no third thing to choose between — this only decides whether the ones that were
    /// thrown away are kept too.</summary>
    [YamlMember(Alias = "save_attempts")]
    public bool? SaveAttempts { get; set; }

    /// <summary>Floor of the <c>Peer</c>-wake debounce (seconds), before it starts doubling with
    /// exchange depth — <c>base · 2^depth</c>, see <see cref="PeerDebounceMaxSeconds"/> for the
    /// ceiling. Default 2. See <c>docs/adr/ADR_20260827-2_core_roles.md</c> §2.4 and
    /// <c>ChatPump.PeerWakePolicy</c>.</summary>
    [YamlMember(Alias = "peer_debounce_base")]
    public int? PeerDebounceBaseSeconds { get; set; }

    /// <summary>Ceiling of the <c>Peer</c>-wake debounce (seconds) — the doubling never waits longer
    /// than this between an incoming reply and the turn it wakes. Default 300 (5 minutes).</summary>
    [YamlMember(Alias = "peer_debounce_max")]
    public int? PeerDebounceMaxSeconds { get; set; }

    /// <summary>How many consecutive <c>Peer</c> replies (since the last <c>Human</c> or
    /// <c>TaskResult</c>) may still raise a turn of their own. Past this depth a reply no longer wakes
    /// one — it stays queued and rides whatever turn happens for some other reason. Default 6.</summary>
    [YamlMember(Alias = "peer_depth_ceiling")]
    public int? PeerDepthCeiling { get; set; }

    /// <summary>Emergency stop on <c>Peer</c> depth — should never be reached in normal operation
    /// (the debounce/ceiling above are what is supposed to slow an exchange down first); reaching it
    /// is a defect in the regulator, not a normal outcome, and refuses the reply with a notice into
    /// the chat rather than silently continuing. Default 24.</summary>
    [YamlMember(Alias = "peer_hard_cap")]
    public int? PeerHardCap { get; set; }

    /// <summary>How many consecutive auto-wakes (turns with no human message since the last one) a
    /// chat may run before <c>ChatPump</c> refuses to wake itself again and posts a notice — see
    /// <c>ChatPump.SelfFeedingCap</c>. Unset or 0 means disabled (no cap, the exchange can run as long
    /// as it keeps re-arming itself): a correspondence between two chats is exactly this kind of
    /// self-feeding loop by design, and the guard used to trip it after three turns regardless of
    /// intent. Set a positive number to bring the old ceiling back for a project that wants one.
    /// </summary>
    [YamlMember(Alias = "self_feeding_cap")]
    public int? SelfFeedingCap { get; set; }

    /// <summary>How long a picture returned by a tool stays in the context sent to the model —
    /// <c>all</c> (default, every picture forever) or <c>last</c> (only the newest one, whichever tool
    /// produced it). Null inherits from the machine layer; see
    /// <see cref="SPLA.Domain.Models.ToolImagesMode"/>. Project-level only, not part of
    /// <see cref="SplaRoleSection"/>: a picture budget is a property of the chat's context, and a role
    /// field the roles editor cannot round-trip would be silently dropped on the next save.</summary>
    [YamlMember(Alias = "tool_images")]
    public string? ToolImages { get; set; }

    /// <summary>Optional default model id (<see cref="SplaModelSection.Id"/> from machine/user/project
    /// connections) for this project when opening new chats without duplicating credentials.</summary>
    [YamlMember(Alias = "model")]
    public string? Model { get; set; }

    /// <summary>A copy no future edit of either side can reach into: every scalar carried over, every
    /// list re-made. Used when a chat is duplicated in memory (<c>ChatSession.Clone</c>) — a shared
    /// list there would make two chats edit one setting.</summary>
    public SplaAgentSection Clone()
    {
        var copy = (SplaAgentSection)MemberwiseClone();
        copy.Instructions = Instructions == null ? null : new List<string>(Instructions);
        copy.Capabilities = Capabilities == null ? null : new List<string>(Capabilities);
        copy.TrustedDomains = TrustedDomains == null ? null : new List<string>(TrustedDomains);
        return copy;
    }
}

/// <summary>
/// The body of one role — a named type of actor, declared in <c>roles/&lt;name&gt;.yaml</c> next to
/// the manifest (it travels in git; it is not under <c>.spla/</c>, which is closed as a whole per
/// <c>ADR_20260811_core_security-zones</c>). Same shape as <see cref="SplaAgentSection"/> — a role is
/// the same type of thing a project's own <c>agent:</c> is, per <c>ADR_20260827-2_core_roles</c> §2.1
/// — plus its own model, tool-set levels and island selection.
///
/// <para>
/// A role is not a second permissions axis standing beside modes: it carries <see cref="Mode"/>
/// (it picks one, the same way <c>agent:</c> does) and narrows what runs inside that mode
/// (<see cref="Capabilities"/>, <see cref="ToolSets"/>) — it deliberately has no <c>permissions:</c>
/// block of its own. It is also not a subset of the project's own capabilities: the ceiling on what a
/// role may reach is the directory root and the owner's grants, not the union of what <c>agent:</c>
/// declared, so <see cref="Capabilities"/> here replaces the project's list for this role rather than
/// being intersected with it — see the ADR's "role is not a subset of project permissions" row.
/// </para>
///
/// <para>
/// A file under <c>roles/</c> is inert on its own. Only a name the manifest lists under
/// <c>roles:</c> is an active role — see <see cref="SplaProject.Roles"/> — the same "nothing acts
/// that nobody named" logic as "no walking up the tree". <see cref="SettingsResolver.ResolveForRole"/>
/// is where that check actually happens.
/// </para>
/// </summary>
public class SplaRoleSection
{
    [YamlMember(Alias = "mode")]
    public string? Mode { get; set; }

    [YamlMember(Alias = "instructions")]
    public List<string>? Instructions { get; set; }

    [YamlMember(Alias = "compact_tail_messages")]
    public int? CompactTailMessages { get; set; }

    [YamlMember(Alias = "custom_prompt")]
    public string? CustomPrompt { get; set; }

    /// <summary>How this role's AGENTS.md tree reaches the prompt — <c>inject</c> or <c>ignore</c>.
    /// Null inherits the project's own value. See <see cref="SPLA.Domain.Models.AgentsMdMode"/>.</summary>
    [YamlMember(Alias = "agents_md")]
    public string? AgentsMd { get; set; }

    /// <summary>One line saying what this role is for, written for STRANGERS: it is what the role
    /// catalog shows another chat that is choosing whom to task or whom to write to (see the
    /// <c>role_list</c> tool). Optional — a role without one is still listed, simply undescribed.
    ///
    /// <para>This is the outward half of a role, and <see cref="CustomPrompt"/> is the inward one.
    /// The split is deliberate and is not a matter of verbosity: the body of a role carries its
    /// character together with <see cref="Capabilities"/>, <see cref="Islands"/> and
    /// <see cref="TrustedDomains"/> — the shape of what it is allowed to reach — so handing it to
    /// whoever asks would publish a security decision sideways, past the zone model
    /// (<c>ADR_20260811_core_security-zones</c>). One sentence goes out; the prompt stays in, and
    /// whoever genuinely needs to read it opens <c>roles/&lt;name&gt;.yaml</c> where they have the
    /// right to read files.</para></summary>
    [YamlMember(Alias = "description")]
    public string? Description { get; set; }

    [YamlMember(Alias = "loop_guard")]
    public bool? LoopGuard { get; set; }

    [YamlMember(Alias = "loop_guard_repeats")]
    public int? LoopGuardRepeats { get; set; }

    [YamlMember(Alias = "ask_timeout_minutes")]
    public int? AskTimeoutMinutes { get; set; }

    [YamlMember(Alias = "shell_timeout_seconds")]
    public int? ShellTimeoutSeconds { get; set; }

    /// <summary>Enabled built-in agent capabilities for this role specifically. Replaces the
    /// project's own list wholesale rather than intersecting with it — see the type doc above for
    /// why "role ⊆ project capabilities" was rejected. Null = inherit the project's list unchanged
    /// (a role that says nothing about capabilities is not thereby narrowed to none of them).</summary>
    [YamlMember(Alias = "capabilities")]
    public List<string>? Capabilities { get; set; }

    [YamlMember(Alias = "trusted_domains")]
    public List<string>? TrustedDomains { get; set; }

    [YamlMember(Alias = "save_tool_calls")]
    public bool? SaveToolCalls { get; set; }

    [YamlMember(Alias = "save_attempts")]
    public bool? SaveAttempts { get; set; }

    /// <summary>Per-role override of <see cref="SplaAgentSection.PeerDebounceBaseSeconds"/>.</summary>
    [YamlMember(Alias = "peer_debounce_base")]
    public int? PeerDebounceBaseSeconds { get; set; }

    /// <summary>Per-role override of <see cref="SplaAgentSection.PeerDebounceMaxSeconds"/>.</summary>
    [YamlMember(Alias = "peer_debounce_max")]
    public int? PeerDebounceMaxSeconds { get; set; }

    /// <summary>Per-role override of <see cref="SplaAgentSection.PeerDepthCeiling"/>.</summary>
    [YamlMember(Alias = "peer_depth_ceiling")]
    public int? PeerDepthCeiling { get; set; }

    /// <summary>Per-role override of <see cref="SplaAgentSection.PeerHardCap"/>.</summary>
    [YamlMember(Alias = "peer_hard_cap")]
    public int? PeerHardCap { get; set; }

    /// <summary>Per-role override of <see cref="SplaAgentSection.SelfFeedingCap"/>.</summary>
    [YamlMember(Alias = "self_feeding_cap")]
    public int? SelfFeedingCap { get; set; }

    /// <summary>Per-role default sampling temperature. Wins over the model's own
    /// <see cref="SplaModelSection.Temperature"/> and the project/machine <c>llm:</c> default, but a
    /// chat that has picked its own value (<c>StatusBar</c>) still wins over this — a role sets what a
    /// chat starts at, not a ceiling it cannot move away from. Null = inherit.</summary>
    [YamlMember(Alias = "temperature")]
    public double? Temperature { get; set; }

    /// <summary>Per-role default reasoning level, in the provider's own words (must be one of the
    /// resolved model's <see cref="SplaModelSection.ReasoningOptions"/> once one is picked). Same
    /// precedence as <see cref="Temperature"/>: overrides <see cref="SplaModelSection.ReasoningDefault"/>,
    /// itself overridden by whatever the chat has already chosen. Null = inherit.</summary>
    [YamlMember(Alias = "reasoning_level")]
    public string? ReasoningLevel { get; set; }

    /// <summary>
    /// Which connections this role may use, by <see cref="SplaConnectionSection.Id"/> or by scope
    /// name (<c>user</c>, <c>project</c>, <c>shared</c> — a whole layer in one word). Null or empty =
    /// every connection resolved for the project, which is what a role that says nothing about
    /// connections has always had.
    ///
    /// <para><b>A selection, not a grant</b> — the same rule as <see cref="Islands"/>. It narrows the
    /// set the role's chats can resolve a model against; it cannot make a connection the project
    /// never declared appear, because there is nothing here to declare one with (no endpoint, no
    /// credential). "The project declares what exists, the role chooses what it uses"
    /// (<c>ADR_20260827-2</c>) still holds — this is the choosing half, now that a connection can
    /// come from three layers and "all of them" is no longer a useful default for every role.</para>
    ///
    /// <para>A name that matches nothing is an error at resolution rather than a silent empty set: a
    /// role narrowed to a connection id that was renamed must say so, not quietly run on whatever is
    /// left.</para>
    /// </summary>
    [YamlMember(Alias = "connections")]
    public List<string>? Connections { get; set; }

    /// <summary>The model id (a <see cref="SplaModelSection.Id"/> already resolved from the project's
    /// own <c>connections:</c>) this role runs on. Null = inherit whatever the chat would otherwise
    /// pick. A role does not declare its own connection — connections are what the project makes
    /// reachable at all (<c>ADR_20260827-2</c>: "project declares what exists; role chooses what it
    /// uses") — it only chooses among what the project already declared.</summary>
    [YamlMember(Alias = "model")]
    public string? Model { get; set; }

    /// <summary>Tool set id → disclosure level, for this role. Merged key by key over the project's
    /// own <c>toolsets:</c> the same way a project layer merges over machine defaults — a role that
    /// mentions one set narrows (or widens, within what the gate still allows) only that set.</summary>
    [YamlMember(Alias = "toolsets")]
    public Dictionary<string, string>? ToolSets { get; set; }

    /// <summary>Which islands (see <see cref="Security.IslandIdentity"/> — a database, host or foreign
    /// tool server the project's connections already reach) this role uses, by island key. This is a
    /// selection, not a grant: it narrows which of the project's already-reachable islands this role's
    /// prompt and tool surface mention, it does not widen what <c>ICapabilityGate</c> allows — the gate
    /// is still the only place a reach is actually decided. Null/empty = every island the project
    /// declares is in scope for this role, same as today.</summary>
    [YamlMember(Alias = "islands")]
    public List<string>? Islands { get; set; }
}

/// <summary>
/// LLM connection section.
/// </summary>
public class SplaLlmSection
{
    [YamlMember(Alias = "provider")]
    public string? Provider { get; set; }

    [YamlMember(Alias = "endpoint")]
    public string? Endpoint { get; set; }

    [YamlMember(Alias = "api_key")]
    public string? ApiKey { get; set; }

    [YamlMember(Alias = "model")]
    public string? Model { get; set; }

    [YamlMember(Alias = "temperature")]
    public double? Temperature { get; set; }

    [YamlMember(Alias = "reasoning_level")]
    public string? ReasoningLevel { get; set; }

    [YamlMember(Alias = "presence_penalty")]
    public double? PresencePenalty { get; set; }

    [YamlMember(Alias = "frequency_penalty")]
    public double? FrequencyPenalty { get; set; }

    [YamlMember(Alias = "repeat_penalty")]
    public double? RepeatPenalty { get; set; }

    [YamlMember(Alias = "max_tokens")]
    public int? MaxTokens { get; set; }

    [YamlMember(Alias = "top_p")]
    public double? TopP { get; set; }

    [YamlMember(Alias = "min_p")]
    public double? MinP { get; set; }

    /// <summary>Independent copy — all members are scalars, so a flat clone is the whole of it.</summary>
    public SplaLlmSection Clone() => (SplaLlmSection)MemberwiseClone();
}

/// <summary>
/// How hard to keep trying after a provider refuses with a rate limit. Shared across every model
/// under the connection, because a rate limit is a property of the credential: were this per model,
/// two individually well-behaved models under one key would together exceed what the key allows.
/// <para>
/// Every value here bounds a GUESS — we do not know when the provider will start answering and pick a
/// schedule on spec. A <c>Retry-After</c> the provider actually stated is not a guess and is obeyed
/// as given, past all of these ceilings.
/// </para>
/// </summary>
public class SplaRetrySection
{
    /// <summary>Attempts allowed for one turn, the first request included (default 4, minimum 1).
    /// 4 means one try and three retries.</summary>
    [YamlMember(Alias = "attempts")]
    public int Attempts { get; set; } = 4;

    /// <summary>The first pause, in seconds (default 1). Later pauses grow from it by
    /// <see cref="Step"/>.</summary>
    [YamlMember(Alias = "min_delay")]
    public double MinDelay { get; set; } = 1.0;

    /// <summary>Multiplier applied per attempt (default 2), so pauses run 1s, 2s, 4s … until
    /// <see cref="MaxDelay"/> flattens them.</summary>
    [YamlMember(Alias = "step")]
    public double Step { get; set; } = 2.0;

    /// <summary>Ceiling on a single computed pause, in seconds (default 30). Without it the geometry
    /// has no end — an aggressive <see cref="Step"/> puts minutes into the tail.</summary>
    [YamlMember(Alias = "max_delay")]
    public double MaxDelay { get; set; } = 30.0;

    /// <summary>Ceiling on the sum of all pauses in one turn, in seconds (default 120). Needed
    /// alongside <see cref="MaxDelay"/> rather than implied by it: four pauses of 30s are each legally
    /// under the per-pause ceiling and still leave the turn silent for two minutes.</summary>
    [YamlMember(Alias = "total")]
    public double Total { get; set; } = 120.0;
}

/// <summary>
/// A connection to one provider account: transport and credentials, plus the models selected under
/// it. It is a container — a chat never points here, it points at one of the <see cref="Models"/>.
/// <para>
/// The split exists because a key and an endpoint are shared by every model reached through them:
/// five OpenRouter models under one key must not mean five copies of that key. Everything that is a
/// property of the <i>account</i> (credentials, rate limits, balance, reachability) belongs here;
/// everything that is a property of the <i>model</i> belongs on the leaf.
/// </para>
/// </summary>
public class SplaConnectionSection
{
    [YamlMember(Alias = "id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>Display label for the connection. Falls back to <see cref="Id"/> — never to the
    /// provider name, which cannot distinguish two connections to the same provider.</summary>
    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    [YamlMember(Alias = "provider")]
    public string? Provider { get; set; }

    [YamlMember(Alias = "endpoint")]
    public string? Endpoint { get; set; }

    /// <summary>The inference credential. A <c>secret:</c> reference in practice.</summary>
    [YamlMember(Alias = "api_key")]
    public string? ApiKey { get; set; }

    /// <summary>
    /// Optional account-management credential, separate from <see cref="ApiKey"/> because providers
    /// keep them separate: OpenRouter's balance needs a management key, OpenAI's cost endpoints an
    /// admin key, Anthropic's an <c>sk-ant-admin</c>. Null for every local provider and for anyone
    /// who does not need account figures — inference never uses it.
    /// </summary>
    [YamlMember(Alias = "admin_key")]
    public string? AdminKey { get; set; }

    /// <summary>When true picking a different model triggers LM Studio unload+load via the management API.</summary>
    [YamlMember(Alias = "swap_model")]
    public bool SwapModel { get; set; }

    /// <summary>How hard to keep trying when this account is rate-limited. Absent block = the
    /// defaults; a rate limit is a property of the key, so it lives here and not on a model.</summary>
    [YamlMember(Alias = "retry")]
    public SplaRetrySection Retry { get; set; } = new();

    /// <summary>Minimum seconds between consecutive requests on this connection, enforced across every
    /// chat and model that shares the key; 0 (default) = no pacing. Kept out of <see cref="Retry"/>
    /// deliberately: retry reacts to a refusal, pacing exists to prevent one, and a mechanism that only
    /// starts working after the failure is not the same mechanism. Raise it on a provider's demand or a
    /// measurement, never on a hunch — a second per turn costs an agent with fifty tool calls a
    /// minute.</summary>
    [YamlMember(Alias = "min_request_interval")]
    public double MinRequestInterval { get; set; } = 0.0;

    /// <summary>The models selected under this connection. Each is what a chat can point at.</summary>
    [YamlMember(Alias = "models")]
    public List<SplaModelSection> Models { get; set; } = new();

    /// <summary>Display label for the connection tree. Computed, never persisted.</summary>
    [YamlIgnore]
    public string DisplayName => !string.IsNullOrWhiteSpace(Name) ? Name! : Id;

    /// <summary>Which layer this entry was read from. Stamped by the loader, never written to a
    /// file: the scope IS the file it lives in, so persisting it would be a second answer that can
    /// disagree with the first. An editor needs it to know which file a save goes back to, and a
    /// role needs it to say "the user's connections, not this repository's".</summary>
    [YamlIgnore]
    public ConnectionScope Scope { get; set; } = ConnectionScope.Project;
}

/// <summary>
/// One model selected under a connection — the leaf a chat points at by <see cref="Id"/>.
/// <para>
/// <see cref="Id"/> is ours and must be globally unique across the project (chats reference it flat,
/// without the owning connection); <see cref="Model"/> is the provider's own string and goes on the
/// wire verbatim. Two entries may carry the same <see cref="Model"/> under different connections —
/// that is the point: "opus on the work key" and "opus on the personal key" are different choices.
/// </para>
/// </summary>
public class SplaModelSection
{
    [YamlMember(Alias = "id")]
    public string Id { get; set; } = string.Empty;

    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    /// <summary>Marks this entry as the layer's default model. A more specific layer that marks a
    /// model replaces the inherited choice; absent/false leaves it unchanged.</summary>
    [YamlMember(Alias = "default", DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool Default { get; set; } = false;

    /// <summary>The model identifier sent to the provider (<c>anthropic/claude-opus-4</c>, an LM
    /// Studio key, …). "auto" or empty = let the provider decide.</summary>
    [YamlMember(Alias = "model")]
    public string? Model { get; set; }

    /// <summary>
    /// Manual context-window override in tokens. When set it wins over any auto-detected value
    /// (LM Studio native API / vLLM <c>max_model_len</c>) — for providers that report nothing, or
    /// when the user knows better. Null/0 = auto-detect.
    /// </summary>
    [YamlMember(Alias = "context_length")]
    public int? ContextLength { get; set; }

    /// <summary>Enable provider prompt caching for this model. Null uses the default (enabled).
    /// Only providers that support an explicit cache request act on this setting.</summary>
    [YamlMember(Alias = "prompt_cache", DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public bool? PromptCache { get; set; }

    /// <summary>
    /// Manual declaration of the model's reasoning options, in the provider's own words
    /// (<c>["off","low","medium","high"]</c>). Same role as <see cref="ContextLength"/> and the same
    /// precedence: when set it wins over anything the provider advertises, and it is the only way to
    /// get the lever for a server that describes nothing — most OpenAI-compatible endpoints, LocalAI
    /// and plain vLLM among them. Null = take the provider's word, or leave the lever unavailable.
    /// </summary>
    [YamlMember(Alias = "reasoning_options")]
    public List<string>? ReasoningOptions { get; set; }

    /// <summary>The option this model uses when asked for nothing. Only read alongside
    /// <see cref="ReasoningOptions"/>.</summary>
    [YamlMember(Alias = "reasoning_default")]
    public string? ReasoningDefault { get; set; }

    /// <summary>Default sampling temperature for this model, used when nothing more specific (role,
    /// chat) says otherwise. Same precedence family as <see cref="ReasoningDefault"/>: a property of
    /// the model, not the account, so it lives on the leaf rather than on
    /// <see cref="SplaConnectionSection"/>. Null = fall back to the project/machine <c>llm:</c>
    /// default (<see cref="SplaLlmSection.Temperature"/>).</summary>
    [YamlMember(Alias = "temperature")]
    public double? Temperature { get; set; }

    /// <summary>Display label for the picker — falls back to the wire model string, then the id.</summary>
    [YamlIgnore]
    public string DisplayName => !string.IsNullOrWhiteSpace(Name) ? Name!
        : !string.IsNullOrWhiteSpace(Model) ? Model!
        : Id;
}

/// <summary>
/// One declared mount: a folder outside the project root, given a name and addressed under
/// <c>mnt/&lt;name&gt;/...</c>. See <c>agents/spla-file.md</c> and
/// <c>docs/adr/ADR_20260814_core_project-mounts.md</c>.
///
/// <para>Everything here is what the file said. Validation and resolution happen once, at load, in
/// <see cref="MountResolver"/> — never in a tool and never at use.</para>
/// </summary>
public class SplaMountSection
{
    /// <summary>The address segment. Travels in git; it is what instructions and prompts name.</summary>
    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    /// <summary>Mount kind. Only <c>file-system</c> exists; the key is here so a second one would be
    /// an addition rather than a break.</summary>
    [YamlMember(Alias = "type")]
    public string? Type { get; set; }

    /// <summary>Where it points on this machine. Relative paths are relative to the directory holding
    /// the manifest — a property of the machine, which is exactly why it is the half that may differ
    /// between two checkouts.</summary>
    [YamlMember(Alias = "path")]
    public string? Path { get; set; }

    /// <summary><c>read</c> (default) or <c>write</c>. Read-only unless opted in, the same way an SSH
    /// host is.</summary>
    [YamlMember(Alias = "access")]
    public string? Access { get; set; }

    /// <summary><c>trusted</c> (default) or <c>untrusted</c>. A mount is a source the operator named,
    /// so it is trusted like one; <c>untrusted</c> is for a folder other people write into.</summary>
    [YamlMember(Alias = "trust")]
    public string? Trust { get; set; }

    /// <summary>Required. Goes into the system prompt — without a line saying what the folder is for,
    /// the model opens it to find out.</summary>
    [YamlMember(Alias = "description")]
    public string? Description { get; set; }
}

/// <summary>
/// Secret-store backend selection. Machine-level only (<c>~/.spla/defaults.yaml</c>) — the backend
/// is a property of the machine, never of a committable project. To run a second instance on a
/// different backend without editing this file, point it at an isolated home via <c>SPLA_HOME</c>.
/// </summary>
public class SplaSecretsSection
{
    /// <summary><c>dpapi</c> (Windows-encrypted) or <c>file</c> (plaintext). Absent defaults to DPAPI on
    /// Windows and file elsewhere. Unknown/empty or unavailable backends are errors.</summary>
    [YamlMember(Alias = "backend")]
    public string? Backend { get; set; }
}

/// <summary>
/// The <c>mcp:</c> section — deliberately both halves of the wire in one place. <see cref="Enabled"/>
/// and <see cref="Port"/> are the outward half: whether <c>spla serve</c> maps <c>POST /mcp</c> at all
/// and what fixed port to bind, so the address is predictable instead of the usual ephemeral one (see
/// <c>SplaServiceHost.HandleMcpAsync</c>). <see cref="Servers"/> is the inward half: which foreign MCP
/// servers this project consumes. They read as unrelated features, but they are the same wire read in
/// opposite directions — one section that says "who we are as an MCP peer" beats two sections that
/// each have to be found and kept in sync separately.
/// </summary>
public class SplaMcpSection
{
    /// <summary>Null/absent = off (the default) — the project's writer-lease model stays strict, no
    /// second head over HTTP or otherwise. Set true to opt in and offer <c>POST /mcp</c>.</summary>
    [YamlMember(Alias = "enabled")]
    public bool? Enabled { get; set; }

    /// <summary>A fixed port for <c>spla serve</c> to bind, so a client (or a person configuring one)
    /// can hardcode <c>http://127.0.0.1:&lt;port&gt;/mcp</c> instead of reading the ephemeral one out
    /// of the instance lock file each time. Null = ephemeral, as before this section existed. An
    /// explicit <c>--port</c> on the command line still wins over this — a CLI flag typed for this run
    /// is a stronger statement than whatever the project remembers.</summary>
    [YamlMember(Alias = "port")]
    public int? Port { get; set; }

    /// <summary>Foreign MCP servers this project consumes — see <see cref="SplaMcpServerSection"/>.
    /// Null/absent = none declared. Merged across layers by <see cref="SplaMcpServerSection.Id"/> in
    /// <c>SettingsResolver</c>, the same way <c>connections:</c> merges.</summary>
    [YamlMember(Alias = "servers")]
    public List<SplaMcpServerSection>? Servers { get; set; }
}

/// <summary>
/// One foreign MCP server this project consumes, by stdio or HTTP. Connecting, projecting its tools
/// and enforcing anything about them is later work (see
/// <c>docs/plans/PLAN_20260826_service_mcp-client.md</c> steps 2/3/5) — this type is only the
/// declaration: what the operator wrote down about the server, unresolved and unvalidated.
/// </summary>
public class SplaMcpServerSection
{
    /// <summary>
    /// The prefix every tool of this server gets once connected (<c>ghmcp_create_issue</c>). Must
    /// match <c>^[a-z][a-z0-9_]{0,15}$</c> — enforced where the prefix is actually applied
    /// (<c>McpToolNaming</c>, step 3 of the plan above), not here, so there is exactly one place that
    /// decides what a legal id looks like.
    /// <para>
    /// Changing this later breaks stored grants and chat history: a remembered permission and a
    /// logged tool call both name the prefixed tool, and renaming the server renames every tool it
    /// ever offered out from under them. Treat it as load-bearing, not cosmetic, once a server has
    /// been connected even once.
    /// </para>
    /// </summary>
    [YamlMember(Alias = "id")]
    public string? Id { get; set; }

    /// <summary>Display label. Falls back to <see cref="Id"/> in the UI, never persisted as a
    /// fallback — same convention as <see cref="SplaConnectionSection.Name"/>.</summary>
    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    /// <summary>A disabled server is not connected at all — its tools and its tool set do not exist,
    /// the same way a disabled plugin's toolset is absent rather than merely hidden. Null/absent =
    /// enabled, so an operator who writes a server entry sees it come up without also having to say
    /// <c>enabled: true</c>.</summary>
    [YamlMember(Alias = "enabled")]
    public bool? Enabled { get; set; }

    /// <summary><c>stdio</c> or <c>http</c>. Picks which of the fields below apply.</summary>
    [YamlMember(Alias = "transport")]
    public string? Transport { get; set; }

    /// <summary>stdio only: the executable to launch (<c>npx</c>, <c>uvx</c>, a local binary).</summary>
    [YamlMember(Alias = "command")]
    public string? Command { get; set; }

    /// <summary>stdio only: arguments passed to <see cref="Command"/>.</summary>
    [YamlMember(Alias = "args")]
    public List<string>? Args { get; set; }

    /// <summary>stdio only: working directory for the launched process. Null = inherit.</summary>
    [YamlMember(Alias = "cwd")]
    public string? Cwd { get; set; }

    /// <summary>
    /// stdio only: environment variables for the launched process. Values are <c>secret:</c>/<c>env:</c>
    /// references, resolved at connect time — never plaintext in this file and never sent to a client.
    /// See <c>agents/secrets.md</c> (§1 invariants 1–4, §3 reference forms): config holds a pointer,
    /// the store holds the material, and resolution happens host-side, at the point of use, into a
    /// value that is never stored back onto this object.
    /// </summary>
    [YamlMember(Alias = "env")]
    public Dictionary<string, string>? Env { get; set; }

    /// <summary>http only: the server's endpoint URL.</summary>
    [YamlMember(Alias = "url")]
    public string? Url { get; set; }

    /// <summary>
    /// http only: request headers. Values are <c>secret:</c>/<c>env:</c> references, resolved at
    /// connect time — same rule and same citation as <see cref="Env"/>: never plaintext here, never
    /// sent to a client, materialized host-side and dropped.
    /// </summary>
    [YamlMember(Alias = "headers")]
    public Dictionary<string, string>? Headers { get; set; }

    /// <summary>Free-text description, shown in the UI and folded into the tool descriptions this
    /// server's tools get so the model sees the source in the card itself.</summary>
    [YamlMember(Alias = "description")]
    public string? Description { get; set; }

    /// <summary>
    /// <c>unnamed</c> (default) or <c>named</c>. The operator named the *pipe*, not what flows through
    /// it: declaring a server in config is an act of configuration, not an act of vouching for the
    /// content its tools return. Default <c>unnamed</c> means results from this server raise the
    /// chat's doubt flag (<c>ChatDoubt</c>/<c>DataOrigin</c>), the same way an untrusted fetch does.
    /// <c>named</c> is the explicit opt-out — the same deliberate act as adding a host to
    /// <c>trusted_domains</c>, not a side effect of typing a URL or a command.
    /// </summary>
    [YamlMember(Alias = "origin")]
    public string? Origin { get; set; }

    /// <summary>Optional convenience mirroring this server's entry in the <c>toolsets:</c> section
    /// (the tool set id is this server's <see cref="Id"/>). Lets an operator set the disclosure level
    /// for the whole server right next to its declaration instead of in a second section; equivalent
    /// to writing the same value under <c>toolsets: {&lt;id&gt;: ...}</c>.</summary>
    [YamlMember(Alias = "level")]
    public string? Level { get; set; }
}

/// <summary>
/// UI preferences section.
/// </summary>
public class SplaUiSection
{
    [YamlMember(Alias = "theme")]
    public string? Theme { get; set; }

    [YamlMember(Alias = "density")]
    public string? Density { get; set; }

    /// <summary>The interface language, as a BCP-47 tag ("en", "ru"). Read from the machine layer
    /// only (<c>~/.spla/defaults.yaml</c>): which language a person reads in is a property of the
    /// person, not of the project, and a project committed to git must not push its author's
    /// language onto whoever opens it next. See <see cref="SettingsResolver.Language"/>.</summary>
    [YamlMember(Alias = "language")]
    public string? Language { get; set; }

    /// <summary>Whether a client should open a native window on a spawned session by itself, the
    /// moment it appears in the tree. Default off — see <see cref="SettingsResolver.AutoOpenSubagents"/>
    /// for why: "a backend that opens windows by itself is not what anyone expects"
    /// (<c>docs/plans/PLAN_20260902_agent_roles-and-correspondence.md</c>, wave 7).</summary>
    [YamlMember(Alias = "auto_open_subagents")]
    public bool? AutoOpenSubagents { get; set; }
}

/// <summary>
/// Per-effect permission overrides. Values: "allow", "ask", "deny".
/// </summary>
public class SplaPermissionsSection
{
    [YamlMember(Alias = "read")]
    public string? Read { get; set; }

    [YamlMember(Alias = "write")]
    public string? Write { get; set; }

    [YamlMember(Alias = "shell")]
    public string? Shell { get; set; }

    [YamlMember(Alias = "internet")]
    public string? Internet { get; set; }

    /// <summary>Override for foreign MCP-server tools (ToolScope.Foreign).</summary>
    [YamlMember(Alias = "foreign")]
    public string? Foreign { get; set; }

    [YamlMember(Alias = "tools")]
    public List<SplaToolPermissionRule>? Tools { get; set; }
}

public class SplaToolPermissionRule
{
    [YamlMember(Alias = "tool")]
    public string? Tool { get; set; }

    [YamlMember(Alias = "arguments")]
    public string? Arguments { get; set; }

    [YamlMember(Alias = "decision")]
    public string? Decision { get; set; }
}
