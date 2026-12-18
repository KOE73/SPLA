using System.Text.Json;

namespace SPLA.Service.Contracts;

/// <summary>
/// Version of the wire protocol. Bumped when the envelope or a payload shape changes in a way
/// older clients cannot tolerate. A client compares this against what the server reports in
/// <see cref="WelcomePayload.ProtocolVersion"/> and may refuse to proceed on a mismatch.
/// </summary>
public static class ProtocolVersion
{
    public const string Current = "1";
}

/// <summary>
/// Every message — both directions — is one of these on the wire. <see cref="Type"/> selects the
/// payload shape; <see cref="Payload"/> carries it as raw JSON so a client only deserializes the
/// shapes it knows. <see cref="Auth"/> rides on every message (not just the handshake) so identity
/// and, later, capability checks can be enforced per-message without a protocol change. For now the
/// server ignores it beyond an optional connect token.
/// </summary>
public sealed class ProtocolEnvelope
{
    /// <summary>One of the <see cref="MessageTypes"/> constants.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Identity/authorization envelope. Reserved: the server is allow-all at this stage.</summary>
    public AuthInfo? Auth { get; set; }

    /// <summary>Which chat this message concerns, when applicable.</summary>
    public string? ChatId { get; set; }

    // A ProjectId used to live here, on every single message, and it is gone on purpose. A project
    // is a property of the CONNECTION: fixed when the socket is established, changed only by
    // project.open. Per-message meant every sender had to remember it, and forgetting it silently
    // wrote into whichever project the connection defaulted to — which the web client had to defend
    // against in forty places. One place to be right beats forty places to be careful. It also makes
    // the local invariant true rather than aspirational: one window, one project, one cwd.

    /// <summary>
    /// Correlation id for request/response pairs that need one — permission and clarify round-trips
    /// carry the same RequestId on the outgoing request and the incoming answer.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>The typed body for <see cref="Type"/>, as raw JSON.</summary>
    public JsonElement? Payload { get; set; }
}

/// <summary>
/// JSON settings for the wire, next to the types that ride it. Lived inside the service host until a
/// second first-party client appeared (the CLI, when it connects to an instance that already holds a
/// project) — and a wire format only one assembly can spell is not a contract.
/// </summary>
public static class ServiceJson
{
    public static readonly System.Text.Json.JsonSerializerOptions Options =
        new(System.Text.Json.JsonSerializerDefaults.Web);
}

/// <summary>
/// Identity/authorization carried on every message. At this stage only <see cref="Token"/> may be
/// checked, and only when the server is bound to a non-loopback address. <see cref="ActorId"/> and
/// capability negotiation are reserved for later stages — the fields exist now so the protocol does
/// not have to change when auth grows from "allow-all on localhost" to shared-secret to per-actor.
/// </summary>
public sealed class AuthInfo
{
    /// <summary>Shared connect secret. Ignored on loopback; required when bound to a network address (future).</summary>
    public string? Token { get; set; }

    /// <summary>Who the client claims to be. Server-assigned in <see cref="WelcomePayload"/>; reserved.</summary>
    public string? ActorId { get; set; }
}

/// <summary>The set of <see cref="ProtocolEnvelope.Type"/> values, grouped by direction.</summary>
public static class MessageTypes
{
    // ── Client → Server ──────────────────────────────────────────────────
    public const string Hello = "hello";
    public const string ChatList = "chat.list";
    public const string ChatOpen = "chat.open";
    /// <summary>Registers this connection as a watcher of a chat without the side effects of
    /// <see cref="ChatOpen"/> (no chat.opened echo) — used by solo windows (e.g. a tear-off debug
    /// panel) that follow the main window's focus and need turn/tool events but never "open" a chat.</summary>
    public const string ChatWatch = "chat.watch";
    /// <summary>Drops this connection's watch on a chat: no more turn/tool/usage events for it.
    /// <para>The client decides when — it is the only side that knows whether it still has somewhere
    /// to put the events. Opening another chat is deliberately NOT enough: a chat with a turn in
    /// flight keeps streaming into its own background session, and that is the whole point of being
    /// able to switch away mid-answer. What ends a watch is the client dropping that session.</para></summary>
    public const string ChatUnwatch = "chat.unwatch";
    public const string ChatNew = "chat.new";
    public const string ChatRename = "chat.rename";
    public const string ChatDelete = "chat.delete";
    /// <summary>Moves a chat aside without deleting it. Body is <see cref="ChatArchivePayload"/>.</summary>
    public const string ChatArchive = "chat.archive";
    /// <summary>Moves an archived chat back. Body is <see cref="ChatArchivePayload"/>.</summary>
    public const string ChatUnarchive = "chat.unarchive";
    /// <summary>Lists archived chats. Answered with <see cref="ChatArchivedListResult"/>.</summary>
    public const string ChatArchivedList = "chat.archived.list";
    /// <summary>Reads an archived chat's history without opening it. Body is
    /// <see cref="ChatOpenPayload"/> (an id is all it needs); answered with
    /// <see cref="ChatReadResult"/>.
    /// <para>Deliberately NOT <see cref="ChatOpen"/> with a read-only flag on the answer.
    /// <see cref="ChatOpened"/> means "this session is now watchable and will take a
    /// <see cref="ChatSend"/>", and every handler reacting to it is built on that promise; reusing it
    /// would put the burden of remembering the archived case on each of those handlers, one at a time,
    /// forever. A separate type spares them the case by construction. There is no runtime behind this
    /// answer, so it also registers no watch — see <see cref="ChatWatch"/> — because there is nothing
    /// that could ever emit an event for it.</para></summary>
    public const string ChatRead = "chat.read";
    /// <summary>Answer to <see cref="ChatRead"/>. Body is <see cref="ChatReadResultPayload"/>.</summary>
    public const string ChatReadResult = "chat.read.result";
    public const string ChatSend = "chat.send";
    /// <summary>Discard messages after (optionally including) an anchor message. Body is
    /// <see cref="ChatRewindPayload"/>; the server re-sends <see cref="ChatOpened"/>.</summary>
    public const string ChatRewind = "chat.rewind";
    /// <summary>Fork a chat at a message into a new chat. Body is <see cref="ChatForkPayload"/>.</summary>
    public const string ChatFork = "chat.fork";
    /// <summary>Compact a chat: everything before the tail is hidden behind a fresh summary, never
    /// erased (<c>docs/adr/ADR_20260911-3_agent_compaction.md</c>). Body is
    /// <see cref="ChatCompactPayload"/>; the server re-sends <see cref="ChatOpened"/> on success, or
    /// <see cref="Error"/> when a turn is running or there is nothing to compact.</summary>
    public const string ChatCompact = "chat.compact";
    public const string ChatSettings = "chat.settings";
    /// <summary>Ask what the chat's current model can do with its reasoning channel. Body is
    /// <see cref="ChatReasoningRequest"/>; answered with <see cref="ChatReasoningResult"/>.
    /// <para>A request rather than a field on <see cref="ChatOpened"/> because the answer comes from
    /// the provider over the network, and opening a chat must not wait on a provider being up.</para></summary>
    public const string ChatReasoningGet = "chat.reasoning.get";
    /// <summary>Answer to <see cref="ChatReasoningGet"/>. Body is <see cref="ChatReasoningResult"/>.</summary>
    public const string ChatReasoningResult = "chat.reasoning.result";
    /// <summary>Hand a skill to a chat on the user's say-so — the loan desk. Body is
    /// <see cref="ChatSkillActivatePayload"/>; the server broadcasts <see cref="ChatSkillState"/> to
    /// the chat's watchers.
    /// <para>Costs the prompt nothing but the procedure: the catalog is suppressed while a skill is
    /// active, so a handed-out chat carries none at all. That is what makes this the answer for a
    /// small context window, and why it exists alongside the model's own selection rather than
    /// instead of it.</para></summary>
    public const string ChatSkillActivate = "chat.skill.activate";
    /// <summary>End the skill running in a chat. Body is <see cref="ChatSkillDeactivatePayload"/>;
    /// the server broadcasts <see cref="ChatSkillState"/> to the chat's watchers.</summary>
    public const string ChatSkillDeactivate = "chat.skill.deactivate";

    /// <summary>Clears a chat's doubt flag. A person's decision, taken having seen the causes —
    /// there is deliberately no tool for this, because a mark removable by what it guards against
    /// guards nothing. Body is <see cref="ChatIdPayload"/>.</summary>
    public const string ChatDoubtClear = "chat.doubt.clear";

    /// <summary>Lower a tool set raised in a chat. Body is <see cref="ChatToolSetDeactivatePayload"/>;
    /// the server broadcasts <see cref="ChatToolSetState"/> to the chat's watchers.</summary>
    public const string ChatToolSetDeactivate = "chat.toolset.deactivate";
    /// <summary>A window tells the service which chat it has focused; the service echoes
    /// <see cref="FocusChanged"/> to every connection so auxiliary windows (e.g. a tear-off debug
    /// panel) can follow the active chat across separate sockets.</summary>
    public const string FocusSet = "focus.set";
    public const string Cancel = "cancel";
    public const string PermissionDecision = "permission.decision";
    public const string ClarifyChoice = "clarify.choice";
    public const string DebugRequest = "debug.request";
    /// <summary>Ask for one blob's picture by handle, in the envelope's chat — the debug view's
    /// thumbnail, fetched per row on demand so the snapshot never carries bulk bytes. Body
    /// <see cref="DebugBlobGetPayload"/>; reply <see cref="DebugBlobResult"/>.</summary>
    public const string DebugBlobGet = "debug.blob.get";

    // ── Settings: connections editor (client → server) ───────────────────
    /// <summary>Ask for the editable connection list.</summary>
    public const string ConnectionsGet = "connections.get";
    // ── Connection diagnostics (client → server) ─────────────────────────
    /// <summary>Quick reachability check — GET /models on the endpoint.</summary>
    public const string ConnectionPing = "connection.ping";
    /// <summary>Fetch available model ids from the endpoint's /models API.</summary>
    public const string ConnectionModels = "connection.models";
    /// <summary>Send a short test message and return the reply.</summary>
    public const string ConnectionTest = "connection.test";
    /// <summary>Unload the current model and load a new one via the management API (LM Studio only).</summary>
    public const string ConnectionSwapModel = "connection.swap_model";
    /// <summary>Replace the connection list (persisted to the .spla project when there is one).</summary>
    public const string ConnectionsSave = "connections.save";
    /// <summary>Account and model figures behind one model entry — the "i" popup. Read-only, and
    /// never returns credential material: only what the provider reports about it.</summary>
    public const string ProviderInfo = "provider.info";
    /// <summary>Ask for the editable agent settings (default mode + permission overrides).</summary>
    public const string AgentGet = "agent.get";
    /// <summary>Save agent settings (persisted to the .spla project when there is one).</summary>
    public const string AgentSave = "agent.save";
    /// <summary>Ask for this project's roles — the bodies in <c>roles/</c> plus which of them the
    /// manifest actually names, and the catalogs a role picks from (modes, capabilities, models,
    /// connections, tool sets).</summary>
    public const string RolesGet = "roles.get";
    /// <summary>Save the whole role set: one <c>roles/&lt;name&gt;.yaml</c> per role, and the
    /// manifest's <c>roles:</c> list rewritten from the ones marked active.</summary>
    public const string RolesSave = "roles.save";
    /// <summary>Ask for the discovered plugins and their enable/prompt/settings state.</summary>
    public const string PluginsGet = "plugins.get";
    /// <summary>Save plugin enable flags, custom prompts and opaque settings blobs.</summary>
    public const string PluginsSave = "plugins.save";
    /// <summary>Invoke an ad-hoc action on a plugin's web settings UI (e.g. "Test Connection").
    /// Body is <see cref="PluginActionPayload"/>; answer is <see cref="PluginActionResult"/>.</summary>
    public const string PluginAction = "plugin.action";
    /// <summary>Ask for every known skill with its source and resolved state.</summary>
    public const string SkillsGet = "skills.get";
    /// <summary>Save per-skill enable/preload switches (persisted to <c>skills.items</c>).</summary>
    public const string SkillsSave = "skills.save";
    /// <summary>Ask for the branches this person owns — the editable half of the fond.
    /// Answer is <see cref="SkillSourcesPayload"/>.</summary>
    public const string SkillSourcesGet = "skills.sources.get";
    /// <summary>Replace this person's branch list. Body is <see cref="SkillSourcesPayload"/>; written
    /// to their own store, never to a committed project file, and the sources are rebuilt live.
    /// The server broadcasts <see cref="SkillsResult"/>.</summary>
    public const string SkillSourcesSave = "skills.sources.save";
    /// <summary>Approve or withdraw approval of one branch's contents. Body is
    /// <see cref="SkillSourceTrustPayload"/>; the server broadcasts <see cref="SkillsResult"/>.
    /// <para>Separate from <see cref="SkillSourcesSave"/> because adding a folder and vouching for
    /// its text are different acts with different costs — one dialog answering two questions is a
    /// dialog people stop reading.</para></summary>
    public const string SkillSourceTrust = "skills.source.trust";
    /// <summary>Ask for the built-in agent capabilities (<c>core.*</c>) and their enabled state.</summary>
    public const string FeaturesGet = "features.get";
    /// <summary>Save the enabled built-in capability set (persisted to <c>agent.capabilities</c>).</summary>
    public const string FeaturesSave = "features.save";
    /// <summary>Ask for the MCP-over-HTTP settings (enabled + fixed port).</summary>
    public const string McpGet = "mcp.get";
    /// <summary>Save MCP-over-HTTP settings (persisted to .spla mcp: section). Takes effect on the
    /// next <c>spla serve</c> start.</summary>
    public const string McpSave = "mcp.save";
    /// <summary>Ask for the configured foreign MCP servers merged with their live connect status.
    /// Reply <see cref="McpServersResult"/>.</summary>
    public const string McpServersGet = "mcp.servers.get";
    /// <summary>Save the foreign MCP server list (persisted to .spla mcp: servers section). Body
    /// <see cref="McpServersPayload"/>; connecting/disconnecting takes effect on the next
    /// <c>spla serve</c> start, the same as <see cref="McpSave"/>. Broadcasts <see cref="McpServersResult"/>.</summary>
    public const string McpServersSave = "mcp.servers.save";
    /// <summary>Retry an already-tracked server's connection now — what a person clicking "Reconnect"
    /// on a failed row asks for. Body <see cref="McpServerActionPayload"/>; reply <see cref="McpServersResult"/>.
    /// A server added since the last connect attempt (not yet tracked) answers with its unchanged
    /// status, not an error — see <c>McpClientManager.ReconnectAsync</c>.</summary>
    public const string McpServersReconnect = "mcp.servers.reconnect";
    /// <summary>Persist UI appearance (theme/density). Auto-sent on change — appearance has no Save step.
    /// Body is <see cref="AppearanceChangedPayload"/>; the server persists and broadcasts <see cref="AppearanceChanged"/>.</summary>
    public const string AppearanceSave = "appearance.save";
    /// <summary>Persist the interface language. Separate from <see cref="AppearanceSave"/> because it
    /// is stored in a different place and answers to a different owner: theme and density belong to
    /// the project manifest, the language belongs to the person and is written to the machine layer.
    /// Body is <see cref="LanguagePayload"/>; there is no broadcast — see that type.</summary>
    public const string LanguageSave = "language.save";
    /// <summary>Ask for the current token usage totals (session/project/machine).</summary>
    public const string UsageGet = "usage.get";
    /// <summary>Register the .spla file extension with this app in Windows Explorer (Windows only,
    /// per-user registry, no admin rights needed).</summary>
    public const string SystemRegisterAssociation = "system.register_association";

    // ── Secret store (client → server) ───────────────────────────────────
    // Management of the global secret store (machine + project scope) from the Settings UI. Values
    // only ever travel browser→server (the user typing a secret in); the server never sends a value
    // back — listings are keys only. This is the UI half of "secrets go in out-of-band, never via chat".
    /// <summary>List secret keys per scope (never values). Answer is <see cref="SecretResult"/>.</summary>
    public const string SecretList = "secret.list";
    /// <summary>Store (overwrite) a secret value in a scope. Body <see cref="SecretSetPayload"/>.</summary>
    public const string SecretSet = "secret.set";
    /// <summary>Delete a secret from a scope. Body <see cref="SecretDeletePayload"/>.</summary>
    public const string SecretDelete = "secret.delete";

    // ── Schema editor (client → server) ─────────────────────────────────
    /// <summary>Resolve a named JSON schema (data + UI) from the registry — used by the Forms editor.</summary>
    public const string SchemaGet = "schema.get";

    // ── Project browser (client → server) ─────────────────────────────────
    /// <summary>List every known project (registry), most recently opened first.</summary>
    public const string ProjectList = "project.list";
    /// <summary>Same as <see cref="ProjectList"/>, explicitly ordered by recency (convenience for
    /// a "recent projects" picker that wants the same data as <see cref="ProjectList"/>).</summary>
    public const string ProjectRecent = "project.recent";
    /// <summary>Opens (building the runtime on first touch) a known project by id.</summary>
    public const string ProjectOpen = "project.open";
    /// <summary>Creates a new project (writes its manifest) and opens it.</summary>
    public const string ProjectCreate = "project.create";

    // ── Instance lifecycle (client → server) ──────────────────────────────
    /// <summary>Asks this process what it is doing right now — the CLI's <c>spla ps</c> and any status
    /// badge use it instead of trusting a stale lock-file snapshot. Reply <see cref="InstanceStatusResult"/>.</summary>
    public const string InstanceStatus = "instance.status";
    /// <summary>Asks this process to shut down. Body <see cref="InstanceStopPayload"/>; reply
    /// <see cref="InstanceStatusResult"/> — either <c>Stopping = true</c> once shutdown is underway, or
    /// a refusal naming why (a turn running, a question outstanding) when not forced.</summary>
    public const string InstanceStop = "instance.stop";

    // ── Workspace filesystem browser (client → server) ───────────────────
    /// <summary>List children of a directory (null parentRef = workspace root).</summary>
    public const string FsBrowse = "fs.browse";
    /// <summary>Read the text content of a file by its ref (absolute path).</summary>
    public const string FsRead = "fs.read";
    /// <summary>Write (autosave) text content back to a file.</summary>
    public const string FsWrite = "fs.write";

    // ── Live SSH terminal (client → server) ──────────────────────────────
    // Phase B of the "live console": a raw xterm terminal bridged to an SSH pty. Per-connection,
    // bidirectional — the human types freely (no read-only guard: their own supervised session).
    /// <summary>Open a terminal to a configured SSH host. Body <see cref="TerminalOpenPayload"/>.</summary>
    public const string TerminalOpen = "terminal.open";
    /// <summary>Human keystrokes into the pty. Body <see cref="TerminalInputPayload"/>.</summary>
    public const string TerminalInput = "terminal.input";
    /// <summary>Terminal resized in the browser. Body <see cref="TerminalResizePayload"/>.</summary>
    public const string TerminalResize = "terminal.resize";
    /// <summary>Close a terminal. Body <see cref="TerminalClosePayload"/>.</summary>
    public const string TerminalClose = "terminal.close";
    /// <summary>List configured SSH hosts + live sessions (agent + terminals). Reply <see cref="SshSessionsResult"/>.</summary>
    public const string SshSessionsGet = "ssh.sessions.get";
    /// <summary>Close one live SSH session for everyone. Body <see cref="SshSessionClosePayload"/>.</summary>
    public const string SshSessionClose = "ssh.session.close";
    public const string PluginPanelOpen = "plugin.panel.open";
    public const string PluginPanelInput = "plugin.panel.input";
    public const string PluginPanelClose = "plugin.panel.close";

    // ── Attachments (chat & project documents, client → server) ────────────
    /// <summary>List stored chat/project attachments. Body <see cref="AttachmentsListPayload"/>; reply <see cref="AttachmentsResult"/>.</summary>
    public const string AttachmentsList = "attachments.list";
    /// <summary>Store an attachment into chat or project scope. Body <see cref="AttachmentsPutPayload"/>; reply <see cref="AttachmentsResult"/>.</summary>
    public const string AttachmentsPut = "attachments.put";
    /// <summary>Delete a stored attachment. Body <see cref="AttachmentsDeletePayload"/>; reply <see cref="AttachmentsResult"/>.</summary>
    public const string AttachmentsDelete = "attachments.delete";

    /// <summary>Ask for one finished spawned run by id — the transcript a sub-agent used to produce
    /// before it was thrown away. Body <see cref="SubagentGetPayload"/>; reply <see cref="SubagentResult"/>.
    /// A run that fell out of the log's ring answers <c>found: false</c>, not an error — it is a
    /// perfectly normal outcome for anything old enough or for a batch big enough to overflow it.</summary>
    public const string SubagentGet = "subagent.get";

    // ── Background tasks (client → server) ────────────────────────────────
    // See docs/adr/ADR_20260824-2_core_background-tool-calls.md and plan step 0.7: the registry these
    // answer from is empty until wave 1 — the three messages exist first so a client can build and
    // ship an always-empty panel without a second protocol change once tasks are real.
    /// <summary>List a chat's live background tasks. Body <see cref="TaskListPayload"/>; reply
    /// <see cref="TaskListResult"/>.</summary>
    public const string TaskList = "task.list";
    /// <summary>Ask one task's current state — its finished result if done, or the tail of its
    /// progress if still running. Body <see cref="TaskStatePayload"/>; reply <see cref="TaskStateResult"/>.</summary>
    public const string TaskState = "task.state";
    /// <summary>Cancel a live background task. Body <see cref="TaskCancelPayload"/>.</summary>
    public const string TaskCancel = "task.cancel";

    /// <summary>Ask for the project-wide "who talks to whom" graph (PLAN_20260902 wave 7б;
    /// <c>docs/adr/ADR_20260827-2_core_roles.md</c> §2.5's last row). No body — the graph is assembled
    /// fresh from every session on disk on each request, deliberately independent of which chats happen
    /// to be open (decision 3 of the wave). Reply <see cref="CorrespondenceGraphResult"/>.</summary>
    public const string CorrespondenceGraphGet = "correspondence.graph.get";

    // ── Server → Client ──────────────────────────────────────────────────
    public const string Welcome = "welcome";
    public const string ChatListResult = "chat.list.result";
    /// <summary>Answer to <see cref="ChatArchivedList"/>. Body <see cref="ChatArchivedListResult"/>.</summary>
    public const string ChatArchivedListResult = "chat.archived.list.result";
    public const string ChatOpened = "chat.opened";
    public const string LlmTurnStart = "llm.turn.start";
    public const string Delta = "delta";
    public const string Reasoning = "reasoning";
    /// <summary>One generation the repetition guard abandoned mid-stream. Body is
    /// <see cref="AttemptPayload"/>. Never sent for the successful attempt — that is
    /// <see cref="AssistantMessage"/>.</summary>
    public const string Attempt = "llm.attempt";
    public const string AssistantMessage = "assistant.message";
    /// <summary>Ack of the turn's user message with its assigned MsgId (<see cref="UserMessagePayload"/>).</summary>
    public const string UserMessage = "user.message";
    public const string ToolStarted = "tool.started";
    public const string ToolProgress = "tool.progress";

    /// <summary>
    /// One node of the turn's progress tree was added, ticked, or finished. The nested counterpart to
    /// <see cref="ToolProgress"/>, which reports only the top-level call and therefore cannot show a
    /// script's parallel children or a sub-agent's work at all.
    /// <para>Both are sent. A client that wants one bar keeps reading <c>tool.progress</c>; the tree is
    /// strictly more information and strictly more work to render, so which to use is the client's
    /// decision and not one this side should make for it.</para>
    /// </summary>
    public const string ProgressNode = "progress.node";
    public const string ToolResult = "tool.result";
    public const string Notice = "notice";
    public const string TokenUsage = "token.usage";
    public const string TurnComplete = "turn.complete";
    /// <summary>A chat's active skill changed. Body is <see cref="ChatSkillStatePayload"/>.</summary>
    public const string ChatSkillState = "chat.skill.state";

    /// <summary>A chat's raised tool sets changed. Body is <see cref="ChatToolSetStatePayload"/>.</summary>
    public const string ChatToolSetState = "chat.toolset.state";

    /// <summary>A chat's doubt flag changed. Body is <see cref="ChatDoubtStatePayload"/>.</summary>
    public const string ChatDoubtState = "chat.doubt.state";

    /// <summary>Answer to <see cref="TaskList"/>. Body <see cref="TaskListResult"/>.</summary>
    public const string TaskListResult = "task.list.result";
    /// <summary>Answer to <see cref="TaskState"/>. Body <see cref="TaskStateResult"/>.</summary>
    public const string TaskStateResult = "task.state.result";
    /// <summary>Pushed to a chat's watchers whenever a task's state changes — started, or finished
    /// (successfully, with a failure, or cancelled). Body <see cref="TaskStateChangedPayload"/>. Lets a
    /// task panel stay live without polling task.list/task.state.</summary>
    public const string TaskStateChanged = "task.state.changed";
    /// <summary>Answer to <see cref="CorrespondenceGraphGet"/>. Body <see cref="CorrespondenceGraphResult"/>.</summary>
    public const string CorrespondenceGraphResult = "correspondence.graph.result";
    public const string PermissionRequest = "permission.request";
    public const string ClarifyRequest = "clarify.request";

    /// <summary>An outstanding permission/clarify question is no longer outstanding — somebody
    /// answered it, the turn was cancelled, or it timed out. Broadcast to every watcher of the chat
    /// so a dialog another window already dealt with disappears here too.</summary>
    public const string AskResolved = "ask.resolved";
    public const string DebugSnapshot = "debug.snapshot";
    /// <summary>Answer to <see cref="DebugBlobGet"/>. Body <see cref="DebugBlobResultPayload"/>.</summary>
    public const string DebugBlobResult = "debug.blob.result";
    /// <summary>Broadcast to all connections when a window changes the focused chat (see <see cref="FocusSet"/>).</summary>
    public const string FocusChanged = "focus.changed";
    /// <summary>The current connection list — answer to <see cref="ConnectionsGet"/> and broadcast to all
    /// after <see cref="ConnectionsSave"/> so every window's pickers refresh.</summary>
    public const string ConnectionsResult = "connections.result";
    // ── Connection diagnostics (server → client) ─────────────────────────
    public const string ConnectionPingResult      = "connection.ping.result";
    public const string ConnectionModelsResult    = "connection.models.result";
    public const string ConnectionSwapModelResult = "connection.swap_model.result";
    public const string ConnectionTestResult   = "connection.test.result";
    public const string ProviderInfoResult     = "provider.info.result";
    /// <summary>Health snapshot for all configured connections — broadcast on startup and on
    /// <see cref="ConnectionsGet"/> so every window can show live/dead indicators.</summary>
    public const string ConnectionsHealth = "connections.health";
    /// <summary>The current agent settings — answer to <see cref="AgentGet"/> and broadcast after <see cref="AgentSave"/>.</summary>
    public const string AgentResult = "agent.result";
    /// <summary>The current role set — answer to <see cref="RolesGet"/> and broadcast to the project
    /// after <see cref="RolesSave"/>, so every window's role pickers refresh.</summary>
    public const string RolesResult = "roles.result";
    /// <summary>The current MCP-over-HTTP settings — answer to <see cref="McpGet"/> and broadcast
    /// after <see cref="McpSave"/>.</summary>
    public const string McpResult = "mcp.result";
    /// <summary>The configured foreign MCP servers with live status — answer to
    /// <see cref="McpServersGet"/> and <see cref="McpServersReconnect"/>; broadcast after
    /// <see cref="McpServersSave"/> and whenever a server connects, disconnects, or its tool list
    /// changes in the background (<c>McpServersChanged</c>).</summary>
    public const string McpServersResult = "mcp.servers.result";
    /// <summary>The current plugin list/state — answer to <see cref="PluginsGet"/> and broadcast after <see cref="PluginsSave"/>.</summary>
    public const string PluginsResult = "plugins.result";
    /// <summary>Answer to <see cref="PluginAction"/>.</summary>
    public const string PluginActionResult = "plugin.action.result";
    /// <summary>The current skill list/state — answer to <see cref="SkillsGet"/>, broadcast after
    /// <see cref="SkillsSave"/>, and broadcast unprompted whenever the fond is rebuilt for any
    /// reason at all (a file changed, a branch was added, a grant moved).</summary>
    public const string SkillsResult = "skills.result";
    /// <summary>The branches this person owns — answer to <see cref="SkillSourcesGet"/>.</summary>
    public const string SkillSourcesResult = "skills.sources.result";
    /// <summary>The current built-in capability set — answer to <see cref="FeaturesGet"/> and broadcast after <see cref="FeaturesSave"/>.</summary>
    public const string FeaturesResult = "features.result";
    /// <summary>The project's UI appearance (theme/density) changed — broadcast to every window so all
    /// apply it uniformly, independent of which surface they show. A dedicated channel, not piggy-backed
    /// on <see cref="AgentResult"/>, so any view can react without understanding the settings editor.</summary>
    public const string AppearanceChanged = "appearance.changed";
    /// <summary>Token usage totals — answer to <see cref="UsageGet"/>.</summary>
    public const string UsageResult = "usage.result";
    /// <summary>Result of <see cref="SystemRegisterAssociation"/>.</summary>
    public const string SystemRegisterAssociationResult = "system.register_association.result";
    /// <summary>Current secret keys per scope — answer to <see cref="SecretList"/> and to a set/delete.
    /// Keys only, never values. Body <see cref="SecretListResultPayload"/>.</summary>
    public const string SecretResult = "secret.result";

    /// <summary>Answer to <see cref="SchemaGet"/>.</summary>
    public const string SchemaResult = "schema.result";

    /// <summary>Answer to <see cref="ProjectList"/>/<see cref="ProjectRecent"/>.</summary>
    public const string ProjectListResult = "project.list.result";
    /// <summary>Answer to <see cref="ProjectOpen"/>/<see cref="ProjectCreate"/> — the same shape
    /// <see cref="WelcomePayload"/> carries for the connection's default project, but for any
    /// project id, so a client can render a new project window without a second round trip.</summary>
    public const string ProjectContext = "project.context";

    /// <summary>Answer to <see cref="InstanceStatus"/> and <see cref="InstanceStop"/> alike — one shape
    /// for "what is this instance doing" and "did the stop go through", since a refused stop IS a
    /// status answer with a reason attached.</summary>
    public const string InstanceStatusResult = "instance.status.result";

    /// <summary>Answer to <see cref="FsBrowse"/>.</summary>
    public const string FsBrowseResult = "fs.browse.result";
    /// <summary>Answer to <see cref="FsRead"/>.</summary>
    public const string FsReadResult = "fs.read.result";
    /// <summary>Answer to <see cref="FsWrite"/>.</summary>
    public const string FsWriteResult = "fs.write.result";

    // ── Live SSH terminal (server → client) ──────────────────────────────
    /// <summary>Terminal opened OK. Body <see cref="TerminalOpenedPayload"/>.</summary>
    public const string TerminalOpened = "terminal.opened";
    /// <summary>A chunk of raw pty output (ANSI included) for the terminal to render. Body <see cref="TerminalDataPayload"/>.</summary>
    public const string TerminalData = "terminal.data";
    /// <summary>Terminal closed (by request, disconnect, or error). Body <see cref="TerminalClosedPayload"/>.</summary>
    public const string TerminalClosed = "terminal.closed";
    /// <summary>Hosts + live SSH sessions snapshot. Body <see cref="SshSessionsResultPayload"/>.</summary>
    public const string SshSessionsResult = "ssh.sessions.result";
    /// <summary>The set of live SSH sessions changed (opened/closed) — clients re-fetch via <see cref="SshSessionsGet"/>. No body.</summary>
    public const string SshSessionsChanged = "ssh.sessions.changed";
    public const string PluginPanelOpened = "plugin.panel.opened";
    public const string PluginPanelEvent = "plugin.panel.event";

    // ── Attachments (server → client) ────────────────────────────────────
    /// <summary>Answer to <see cref="AttachmentsList"/>, <see cref="AttachmentsPut"/>, or <see cref="AttachmentsDelete"/>. Body <see cref="AttachmentsResultPayload"/>.</summary>
    public const string AttachmentsResult = "attachments.result";

    /// <summary>Answer to <see cref="SubagentGet"/>. Body <see cref="SubagentResultPayload"/>.</summary>
    public const string SubagentResult = "subagent.result";

    public const string Error = "error";
}

/// <summary>
/// Capability tokens the server grants a client in <see cref="WelcomePayload.Capabilities"/>. Today
/// the server grants the full set, but clients are expected to look at what they were granted rather
/// than assume omnipotence — so that when groups/roles arrive, a restricted grant just works.
/// </summary>
public static class Capabilities
{
    public const string Chat = "chat";
    public const string Debug = "debug";
    public const string Manage = "manage";

    public static readonly string[] Full = { Chat, Debug, Manage };
}
