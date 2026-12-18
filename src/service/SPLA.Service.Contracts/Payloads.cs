using System.Collections.Generic;
using System.Text.Json;

namespace SPLA.Service.Contracts;

// ──────────────────────────────────────────────────────────────────────────
//  Shared data shapes
// ──────────────────────────────────────────────────────────────────────────

/// <summary>A tool call as seen on the wire — the function name and its raw JSON arguments.</summary>
public sealed class ToolCallDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
}

/// <summary>
/// One rendered chat message. Mirrors the agent's domain message but only the fields a client needs
/// to display it — role, the markdown/plain content, optional reasoning, and tool calls.
/// </summary>
public sealed class ChatMessageDto
{
    public string MsgId { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? Reasoning { get; set; }
    /// <summary>ISO-8601 UTC creation time, or null when unknown (old chat files).</summary>
    public string? CreatedAt { get; set; }
    public List<ToolCallDto>? ToolCalls { get; set; }
    public string? ToolCallId { get; set; }
    public bool IsEphemeral { get; set; }

    /// <summary>The correspondent's role, set only for a reply that arrived across a correspondence
    /// (<c>docs/adr/ADR_20260827-2_core_roles.md</c> §2.5). The client renders such a message as
    /// speech — "← from &lt;PeerFrom&gt;" — instead of an ordinary human bubble; null for every
    /// ordinary message. The wire shape of the message itself does not change: this is the one added
    /// field that tells the two apart.</summary>
    public string? PeerFrom { get; set; }

    /// <summary>Attached images (e.g. /chat-image/&lt;chatId&gt;/&lt;file&gt; on reopen, or data URLs for a
    /// freshly sent message), each with the name it was sent under. Null when the message has none.</summary>
    public List<ImageDto>? Images { get; set; }

    /// <summary>Arbitrary files attached to this message (metadata + <c>attachment://</c> URI + HTTP
    /// download URL). Null when the message has none.</summary>
    public List<FileAttachmentDto>? Files { get; set; }

    /// <summary>Generations the repetition guard threw away before this message was produced. Only
    /// present when the project had <c>agent: save_attempts</c> on at save time — see
    /// <see cref="AgentSettingsPayload.SaveAttempts"/>. Null/empty for the overwhelming majority of
    /// messages, which never had any.</summary>
    public List<AttemptDto>? Attempts { get; set; }

    /// <summary>True when compaction hid this message from the model (its <c>RetentionPolicy</c> is
    /// <c>Never</c> — <c>docs/adr/ADR_20260911-3_agent_compaction.md</c> §2.1). The message still shows
    /// in the log, dimmed, rather than disappearing — the whole point of retaining rather than erasing.
    /// False for every message no compaction has touched.</summary>
    public bool Compacted { get; set; }

    /// <summary>True for the working-summary record a compaction inserted (ADR §2.2). The client
    /// renders it as a "compacted context" plate with expand-to-view rather than an ordinary human
    /// bubble, even though <see cref="Role"/> is <c>user</c> on the wire like any other message.</summary>
    public bool CompactSummary { get; set; }
}

/// <summary>One abandoned generation as stored on a message (<see cref="ChatMessageDto.Attempts"/>).
/// A near-twin of <see cref="AttemptPayload"/> — the live wire event for the same domain record — but
/// without <c>MsgIndex</c>: that field addresses a live streaming bubble by its turn-scoped index, which
/// means nothing once the attempt is sitting on a stored message that already has its own identity.</summary>
public sealed class AttemptDto
{
    public int Index { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? Note { get; set; }
    public int Chars { get; set; }
    public long DurationMs { get; set; }

    /// <summary>The pause before the next attempt, in milliseconds; null when none followed. Sent so a
    /// client can word the wait in the reader's own language instead of parsing it out of
    /// <see cref="Note"/>.</summary>
    public long? WaitMs { get; set; }

    /// <summary>Whether <see cref="WaitMs"/> is the provider's own figure rather than our schedule —
    /// a difference the reader is entitled to see, since one is a fact and the other a guess.</summary>
    public bool WaitStated { get; set; }

    public string? Content { get; set; }
    public string? Reasoning { get; set; }
}

/// <summary>A chat in the list view.</summary>
public sealed class ChatSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;

    /// <summary>Whether a turn is running in this chat right now — so the list can show where work is
    /// happening, including work started by another window or another user.</summary>
    public bool TurnActive { get; set; }

    /// <summary>What this chat is doing, in the instance vocabulary: <c>idle</c>, <c>working</c>,
    /// <c>waiting</c>, <c>stalled</c>. One set of words for the badge beside a chat, the badge on a
    /// project and the rule that keeps an instance alive — a person should not have to learn two.
    /// <para><see cref="TurnActive"/> stays because it answers a narrower question the log view
    /// already asks; it is true for both <c>working</c> and <c>stalled</c>.</para></summary>
    public string State { get; set; } = "idle";

    /// <summary>The role this chat runs as (<c>ChatSession.As</c>), or null for a plain chat with no
    /// role. Human chats can carry one too (wave 5б's role-narrowed standing chat), not only spawned
    /// sessions.</summary>
    public string? As { get; set; }

    /// <summary>"spawned" for a session <c>agent_spawn</c>/<c>agent_correspond</c> created, null for
    /// one a human opened directly (<c>ChatSession.Origin</c>).</summary>
    public string? Origin { get; set; }

    /// <summary>The chat id that spawned this session (<c>ChatSession.Parent</c>), or null. Present on
    /// every node in <see cref="Children"/> — a tree client does not need it to walk down, but a flat
    /// consumer (the side panel, wave 7) needs it without walking the tree at all.</summary>
    public string? Parent { get; set; }

    /// <summary>The chat's own model override (<c>ChatSession.ModelId</c>), or null when it runs the
    /// project's default. The side panel (wave 7, <c>ADR_20260827-2</c> §2.5's "роль, родитель,
    /// статус, модель, токены") is the first reader that needs a model column next to a session it did
    /// not open.</summary>
    public string? ModelId { get; set; }

    /// <summary>Sum of every assistant message's reported prompt/completion tokens
    /// (<c>ChatSessionMessage.PromptTokens</c>/<c>CompletionTokens</c>), or null when nothing in this
    /// chat ever reported usage — absence stays absence rather than becoming a misleading 0, the same
    /// rule <see cref="ChatMessageDto"/>'s own token fields would follow if it had any. Cheap to
    /// compute: the chat's full message list is already in memory for this projection, loaded once off
    /// disk by <c>ChatManager.ListChats</c>/<c>ListSpawnedChats</c>.</summary>
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }

    /// <summary>Spawned sessions parented on this chat, most-recently-updated first, nested to
    /// whatever depth the spawn chain actually reached (the recursion-depth-3 cap already bounds this
    /// in practice). Populated only for a root the human list shows; a node inside <see cref="Children"/>
    /// carries its own children the same way. Null/empty for a chat with no spawned descendants — the
    /// overwhelming majority. See <c>docs/adr/ADR_20260827-2_core_roles.md</c> §2.5: "список чатов
    /// становится деревом роль → чат".</summary>
    public List<ChatSummaryDto>? Children { get; set; }
}

/// <summary>One selectable option in a clarify request.</summary>
public sealed class ClarifyOptionDto
{
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
}

/// <summary>One model entry a chat can be pointed at, flattened out of the connection tree but
/// keeping its owner so a picker can group by connection. <see cref="Id"/> is the model entry's id —
/// what a chat stores — not the provider's model string, which travels in <see cref="Model"/>.</summary>
public sealed class ConnectionDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>The provider's own model string, for display next to the name.</summary>
    public string? Model { get; set; }

    /// <summary>Owning connection — the picker's grouping key and its health key.</summary>
    public string ConnectionId { get; set; } = string.Empty;

    /// <summary>Owning connection's label. Never the provider name: two connections may share one.</summary>
    public string ConnectionName { get; set; } = string.Empty;

    public string? Provider { get; set; }

    /// <summary>The model a new chat opens on, for reference in the picker — the same fact the
    /// connections editor marks with a star. Never narrows the list; it is a label, not a filter.</summary>
    public bool Default { get; set; }
}

// ──────────────────────────────────────────────────────────────────────────
//  Client → Server
// ──────────────────────────────────────────────────────────────────────────

/// <summary>First message a client sends; the server replies with <see cref="WelcomePayload"/>.</summary>
public sealed class HelloPayload
{
    public string? ClientName { get; set; }
    public string? ClientVersion { get; set; }
    public string ProtocolVersion { get; set; } = Contracts.ProtocolVersion.Current;
}

public sealed class ChatOpenPayload
{
    public string ChatId { get; set; } = string.Empty;
}

public sealed class ChatNewPayload
{
    public string? Title { get; set; }

    /// <summary>"cli" for a chat <c>spla chat run</c> is opening over the wire on a live instance
    /// (<c>RemoteChatRun</c>), null for one a window opened directly.</summary>
    public string? Origin { get; set; }

    /// <summary>Role name to stamp as <c>as:</c> on the new chat, matched case-insensitively against
    /// the project manifest's declared <c>roles:</c> — the same list <c>agent_spawn</c> validates
    /// against. Null creates a chat with no role, as before. An unknown name is refused: the chat is
    /// not created and the client gets an <c>error</c> naming the roles that are available.</summary>
    public string? Role { get; set; }
}

/// <summary>Rewind a chat to a message: everything after it is discarded. With
/// <see cref="Before"/> the anchor message itself is removed too (used when a user message is
/// pulled back into the composer). The server answers with a fresh chat.opened snapshot.</summary>
public sealed class ChatRewindPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string MsgId { get; set; } = string.Empty;
    public bool Before { get; set; }
}

/// <summary>Body of <see cref="MessageTypes.ChatCompact"/>.</summary>
public sealed class ChatCompactPayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>Fork a chat into a new one, keeping messages up to and including
/// <see cref="MsgId"/> (or the whole chat when null). The server opens the fork.</summary>
public sealed class ChatForkPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string? MsgId { get; set; }
}

public sealed class ChatRenamePayload
{
    public string ChatId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

public sealed class ChatDeletePayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>Body of both <see cref="MessageTypes.ChatArchive"/> and <see cref="MessageTypes.ChatUnarchive"/> —
/// same shape as <see cref="ChatDeletePayload"/>, kept as its own type since the two are conceptually
/// distinct actions.</summary>
public sealed class ChatArchivePayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>Answer to <see cref="MessageTypes.ChatArchivedList"/>.</summary>
public sealed class ChatArchivedListResultPayload
{
    public List<ChatSummaryDto> Chats { get; set; } = new();
}

/// <summary>Answer to <see cref="MessageTypes.ChatRead"/>: an archived chat's history as something to
/// look at, never as a session to write to.
///
/// <para>Carries far less than <see cref="ChatOpenedPayload"/>, and the absences are the point. No
/// mode, model, temperature, reasoning, skill or tool sets — those describe what a chat would do on
/// its next turn, and this chat has no next turn. No <c>TurnActive</c> or <c>State</c> for the same
/// reason: nothing is running, by definition of being archived.</para></summary>
public sealed class ChatReadResultPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<ChatMessageDto> Messages { get; set; } = new();

    /// <summary>Always <c>true</c> today — archived is the only thing read this way so far. Present
    /// so the client renders "this is a frozen snapshot" from what the server said, rather than from
    /// remembering which button it pressed to get here.</summary>
    public bool ReadOnly { get; set; } = true;
}

public sealed class ChatSendPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    /// <summary>Optional attached images as data URLs (data:image/png;base64,…) for vision models,
    /// each with the name the model should know it by.</summary>
    public List<ImageDto>? Images { get; set; }

    /// <summary>Optional arbitrary file attachments uploaded with the message.</summary>
    public List<FileAttachmentInputDto>? Files { get; set; }
}

/// <summary>Inbound attached file sent with <see cref="ChatSendPayload"/> or <see cref="AttachmentsPutPayload"/>.</summary>
public sealed class FileAttachmentInputDto
{
    public string Name { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    /// <summary>Base64-encoded file bytes (or raw UTF-8 text when <see cref="Encoding"/> is <c>"utf8"</c>).</summary>
    public string ContentBase64 { get; set; } = string.Empty;
    /// <summary><c>"inline"</c> or <c>"reference"</c> (default).</summary>
    public string Mode { get; set; } = "reference";
}

/// <summary>Attached file metadata projected onto wire messages.</summary>
public sealed class FileAttachmentDto
{
    public string Name { get; set; } = string.Empty;
    public string Uri { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    /// <summary><c>"inline"</c> or <c>"reference"</c>.</summary>
    public string Mode { get; set; } = "reference";
    public string? Url { get; set; }
}

/// <summary>One image on the wire: where the picture is, and what it is called. The name is what a
/// prompt refers to — see <see cref="SPLA.Domain.Models.ImageAttachment"/> for why a picture needs
/// one at all — and is null for an image nobody named.</summary>
public sealed class ImageDto
{
    public string Url { get; set; } = string.Empty;
    public string? Label { get; set; }
}

/// <summary>Which chat a window has focused. Sent as <see cref="MessageTypes.FocusSet"/> and echoed
/// back to all connections as <see cref="MessageTypes.FocusChanged"/> so tear-off windows can follow.</summary>
public sealed class FocusPayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>Changes a chat's behaviour: its mode, which model entry it runs on, and the two per-turn
/// knobs. Null fields are left as-is.</summary>
public sealed class ChatSettingsPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string? Mode { get; set; }
    public string? ModelId { get; set; }

    /// <summary>Sampling temperature for this chat. Null = leave whatever the chat had.</summary>
    public double? Temperature { get; set; }

    /// <summary>Reasoning selection in the scalar grammar (<c>""</c> | <c>off</c> | <c>on</c> | an
    /// effort word | <c>budget:N</c>). Empty string is a real value — "drop my override" — and is
    /// distinct from null, which means "not part of this change".</summary>
    public string? Reasoning { get; set; }
}

/// <summary>
/// What a model will let a caller do with its reasoning channel, as the provider describes it.
/// <para>
/// Sent to the client so the status bar can offer the provider's own words rather than a vocabulary
/// this codebase made up. There is no cross-vendor standard: LM Studio reports Qwen3.8 as
/// <c>["off","low","medium","xhigh","on"]</c> — a switch and a scale at once, with no "high" —
/// OpenRouter reports <c>{ efforts: ["high","medium"], supports_max_tokens: true }</c>, and most
/// OpenAI-compatible servers report nothing at all.
/// </para>
/// </summary>
public sealed class ReasoningCapabilityDto
{
    /// <summary>Whether anyone actually described this model. False = the lever is unavailable, and
    /// the UI says so rather than pretending the model cannot think.</summary>
    public bool Known { get; set; }

    public bool Supported { get; set; }

    /// <summary>The model always reasons; "off" is not on offer.</summary>
    public bool Mandatory { get; set; }

    public bool DefaultEnabled { get; set; }

    /// <summary>Graded effort words, in the provider's vocabulary and order.</summary>
    public List<string> Efforts { get; set; } = new();

    public string? DefaultEffort { get; set; }

    public bool SupportsTokenBudget { get; set; }
    public int? MinTokenBudget { get; set; }
    public int? MaxTokenBudget { get; set; }
}

/// <summary>Asks what the given chat's current model can do with its reasoning channel. Chat-scoped
/// rather than model-scoped because the answer depends on the connection the chat runs on.</summary>
public sealed class ChatReasoningRequest
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>Answer to <see cref="ChatReasoningRequest"/>, correlated by chat id.</summary>
public sealed class ChatReasoningResult
{
    public string ChatId { get; set; } = string.Empty;
    public string? ModelId { get; set; }
    public ReasoningCapabilityDto Reasoning { get; set; } = new();
}

/// <summary>Answer to a <see cref="PermissionRequestPayload"/>; correlated by envelope RequestId.</summary>
public sealed class PermissionDecisionPayload
{
    /// <summary>One of "allowOnce", "allowRemember", "deny".</summary>
    public string Decision { get; set; } = "deny";
}

/// <summary>Answer to a <see cref="ClarifyRequestPayload"/>; correlated by envelope RequestId.</summary>
public sealed class ClarifyChoicePayload
{
    /// <summary>The chosen option label, or null to let the agent decide.</summary>
    public string? Choice { get; set; }
}

/// <summary>One editable LLM connection (full shape, unlike the id+name <see cref="ConnectionDto"/>
/// used for pickers). Carried both ways: server→client for the editor, client→server on save.
/// <para>
/// Both credentials are <b>references</b> on this DTO, never key material. Outbound the server sends
/// a <c>secret:</c>/<c>env:</c> pointer or nothing at all; a project that still holds a pasted literal
/// is reported through <see cref="ApiKeyIsLiteral"/> rather than by shipping the literal to a browser.
/// Inbound the same field is what gets persisted, with a blank meaning "leave what is stored alone" —
/// so an editor that was never told the literal cannot erase it by saving.
/// </para></summary>
public sealed class ConnectionEditDto
{
    public string Id { get; set; } = string.Empty;

    /// <summary>A later layer declares this same id, so this entry is not the one a turn will use.
    /// Read-only for the editor — a fact about the merge, not something a client sets. It still has
    /// to be shown and saved: it is what its own file says, and dropping it from the panel would
    /// delete it from that file on the next save.</summary>
    public bool Shadowed { get; set; }

    public string? Name { get; set; }
    public string? Provider { get; set; }
    public string? Endpoint { get; set; }

    /// <summary>The inference credential, as a reference. Blank on save = keep the stored value.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Account-management credential (management / admin key). Never used for inference.</summary>
    public string? AdminKey { get; set; }

    /// <summary>True when the project holds a plaintext api key that was withheld from this DTO. The
    /// editor shows it as a credential still to be moved into the store; it is a fact about the
    /// config, not the value.</summary>
    public bool ApiKeyIsLiteral { get; set; }

    /// <inheritdoc cref="ApiKeyIsLiteral"/>
    public bool AdminKeyIsLiteral { get; set; }

    public bool SwapModel { get; set; }

    /// <summary>How hard to keep trying when this account is rate-limited. Never null outbound; a
    /// client that omits it on save keeps whatever was configured.</summary>
    public RetryEditDto? Retry { get; set; }

    /// <summary>Minimum seconds between requests on this connection; 0 = no pacing. Beside
    /// <see cref="Retry"/> rather than inside it, because it is the other mechanism: retry reacts to a
    /// refusal, pacing prevents one.</summary>
    public double MinRequestInterval { get; set; }

    /// <summary>Which layer this connection lives in: <c>shared</c>, <c>user</c> or <c>project</c>
    /// (see <c>ConnectionScope</c>). It is where the entry is read from and where a save writes it
    /// back; changing it on an existing entry moves the connection between files. Unset/unknown on
    /// save = <c>project</c>, which is where every connection lived before the layers existed.</summary>
    public string? Scope { get; set; }

    /// <summary>The models selected under this connection.</summary>
    public List<ModelEditDto> Models { get; set; } = new();
}

/// <summary>One editable model entry under a connection. <see cref="Id"/> is ours and globally
/// unique; <see cref="Model"/> is the provider's string sent on the wire.</summary>
public sealed class ModelEditDto
{
    public string Id { get; set; } = string.Empty;
    public string? Name { get; set; }
    /// <summary>The model a new chat opens on. At most one per scope: the resolver refuses a layer
    /// that marks two, so a client offering this control owes the clearing of the others.</summary>
    public bool Default { get; set; }
    public string? Model { get; set; }
    public int? ContextLength { get; set; }
    /// <summary>Null means enabled by default.</summary>
    public bool? PromptCache { get; set; }

    /// <summary>Default sampling temperature for this model. Null = fall back to the role's default,
    /// then the project/machine one — see <see cref="SPLA.Domain.Settings.SplaModelSection.Temperature"/>.</summary>
    public double? Temperature { get; set; }
}

// ── Roles ────────────────────────────────────────────────────────────────────

/// <summary>
/// One role, as the editor sees it: the body of <c>roles/&lt;name&gt;.yaml</c> plus the one fact
/// that does not live in that file — <see cref="Active"/>, whether the manifest names it.
///
/// <para>The split is the domain's, not the panel's: a body on disk that nobody named is inert
/// (<c>SplaRoleSection</c>, "nothing acts that nobody named"), so an editor that showed only the
/// files would show roles that do not exist and an editor that showed only the manifest would hide
/// the ones a colleague's branch just added. Both halves travel, and the panel renders the
/// difference.</para>
///
/// <para>Every optional field means <b>inherit from <c>agent:</c></b> when null — that is the same
/// meaning <c>SettingsResolver.ResolveForRole</c> gives it, so a blank in the editor and an absent
/// key in the file are one state, never two. <see cref="Capabilities"/> is the exception worth
/// naming: when set it REPLACES the project's list wholesale rather than intersecting with it.</para>
/// </summary>
public sealed class RoleEditDto
{
    /// <summary>The role's name — also its file stem (<c>roles/&lt;name&gt;.yaml</c>) and the word a
    /// chat uses in <c>agent_spawn(role:)</c>. Renaming writes a new file; the old one is removed by
    /// the same save that no longer lists it.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>True when the manifest's <c>roles:</c> list names this role. False = the body exists
    /// and is editable but the role does not act.</summary>
    public bool Active { get; set; }

    /// <summary>One line for STRANGERS — what the role catalog (<c>role_list</c>) shows another chat
    /// choosing whom to task. The outward half; <see cref="CustomPrompt"/> is the inward one and is
    /// never published sideways.</summary>
    public string? Description { get; set; }

    public string? Mode { get; set; }
    public string? ModelId { get; set; }
    public string? CustomPrompt { get; set; }

    public bool? LoopGuard { get; set; }
    public int? LoopGuardRepeats { get; set; }
    public int? ShellTimeoutSeconds { get; set; }
    public int? AskTimeoutMinutes { get; set; }
    public bool? SaveToolCalls { get; set; }
    public bool? SaveAttempts { get; set; }

    /// <summary>Peer-wake regulator overrides — see <c>SplaAgentSection</c> for what each means.
    /// Null = the project's number.</summary>
    public int? PeerDebounceBaseSeconds { get; set; }
    public int? PeerDebounceMaxSeconds { get; set; }
    public int? PeerDepthCeiling { get; set; }
    public int? PeerHardCap { get; set; }

    /// <summary>Consecutive-auto-wake guard override — see <c>SplaAgentSection.SelfFeedingCap</c>.
    /// Null = the project's number, which itself defaults to disabled.</summary>
    public int? SelfFeedingCap { get; set; }

    /// <summary>Per-role default sampling temperature. Null = inherit the resolved model's own
    /// default, then the project/machine one — see <c>SplaRoleSection.Temperature</c>.</summary>
    public double? Temperature { get; set; }

    /// <summary>Per-role default reasoning level, in the provider's own words. Null = inherit the
    /// project/machine default (empty at that layer falls through to the model's own default) — see
    /// <c>SplaRoleSection.ReasoningLevel</c>.</summary>
    public string? ReasoningLevel { get; set; }

    /// <summary>Built-in capabilities for this role. Null = inherit the project's list; a list
    /// REPLACES it (a role is not a subset of the project — <c>ADR_20260827-2</c>).</summary>
    public List<string>? Capabilities { get; set; }

    /// <summary>Connections this role may use, by connection id or by whole scope word
    /// (<c>shared</c>/<c>user</c>/<c>project</c>). Null/empty = all of the project's. A selection,
    /// never a grant.</summary>
    public List<string>? Connections { get; set; }

    /// <summary>Islands this role uses, by key. Null/empty = all the project reaches. Also a
    /// selection: the gate, not this list, decides what a reach is allowed.</summary>
    public List<string>? Islands { get; set; }

    /// <summary>Tool set id → disclosure level, merged key by key over the project's <c>toolsets:</c>.</summary>
    public Dictionary<string, string>? ToolSets { get; set; }

    public List<string>? TrustedDomains { get; set; }

    /// <summary>How this role's AGENTS.md tree reaches the prompt — "inject" or "ignore". Null =
    /// inherit the project's own <c>agent: agents_md</c>. See <c>SplaRoleSection.AgentsMd</c>.</summary>
    public string? AgentsMd { get; set; }
}

/// <summary>The whole role set plus the catalogs a role picks from. <see cref="MessageTypes.RolesGet"/>
/// answer and <see cref="MessageTypes.RolesSave"/> body; broadcast as
/// <see cref="MessageTypes.RolesResult"/>. Catalogs are server-provided and ignored on save.</summary>
public sealed class RolesPayload
{
    public List<RoleEditDto> Roles { get; set; } = new();

    /// <summary>Available agent modes, for the mode picker.</summary>
    public List<string> Modes { get; set; } = new();

    /// <summary>The project's own mode — what a role that picks nothing runs in, so the editor can
    /// label the empty choice with the answer instead of the word "default".</summary>
    public string ProjectMode { get; set; } = string.Empty;

    /// <summary>Every built-in capability that has a switch, with its description — the same rows the
    /// Built-in tools panel shows. <c>Enabled</c> here means "the project has it", which is what a
    /// role inheriting the list would get.</summary>
    public List<CapabilityDto> KnownCapabilities { get; set; } = new();

    /// <summary>Models a role may run on, with owning connection and display metadata for the
    /// shared model picker.</summary>
    public List<ConnectionDto> Models { get; set; } = new();

    /// <summary>Connections a role may be narrowed to (id + name).</summary>
    public List<ConnectionDto> Connections { get; set; } = new();

    /// <summary>Island keys this project reaches.</summary>
    public List<string> Islands { get; set; } = new();

    /// <summary>Tool set ids that exist, and the levels a set may be set to.</summary>
    public List<string> ToolSetIds { get; set; } = new();
    public List<string> ToolSetLevels { get; set; } = new();

    /// <summary>False when there is no .spla project — roles have nowhere to live, and the panel says
    /// so instead of pretending to save.</summary>
    public bool CanPersist { get; set; }

    /// <summary>Set when a save was refused; the set then echoes back what is still in effect.</summary>
    public string? Error { get; set; }
}

/// <summary>The retry schedule of one connection, as the settings panel edits it. Every figure here
/// bounds a guess about when the provider will answer again; a delay the provider itself states is
/// obeyed as given and answers to none of them.</summary>
public sealed class RetryEditDto
{
    /// <summary>Attempts allowed for one turn, the first request included.</summary>
    public int Attempts { get; set; } = 4;
    /// <summary>Seconds; the first pause.</summary>
    public double MinDelay { get; set; } = 1.0;
    /// <summary>Multiplier applied per attempt.</summary>
    public double Step { get; set; } = 2.0;
    /// <summary>Seconds; ceiling on one pause.</summary>
    public double MaxDelay { get; set; } = 30.0;
    /// <summary>Seconds; ceiling on all pauses in one turn.</summary>
    public double Total { get; set; } = 120.0;
}

/// <summary>Request to hot-swap the loaded model on a connection via the management API (LM Studio).</summary>
public sealed class ConnectionSwapModelRequest
{
    public string Id { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? ApiKey { get; set; }
    public string ModelKey { get; set; } = string.Empty;
}

/// <summary>Result of a model swap — new model name on success, error message on failure.</summary>
public sealed class ConnectionSwapModelResult
{
    public string Id { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? Error { get; set; }
}

/// <summary>The full connection list for the editor. <see cref="ConnectionsGet"/> answer and
/// <see cref="ConnectionsSave"/> body; also broadcast as <see cref="MessageTypes.ConnectionsResult"/>.</summary>
public sealed class ConnectionsPayload
{
    public List<ConnectionEditDto> Connections { get; set; } = new();

    /// <summary>False when there is no .spla project to persist into (edits then live only in-memory).</summary>
    public bool CanPersist { get; set; }

    /// <summary>Set when a save was refused; the list then echoes back what is still in effect.
    /// Null on a successful save and on plain reads.</summary>
    public string? Error { get; set; }
}

/// <summary>Asks for the account/model figures behind one model entry — the "i" popup next to the
/// model picker. Identified by model id because that is what a chat holds; the server walks up to the
/// owning connection for the credential-scoped half.</summary>
public sealed class ProviderInfoRequest
{
    public string ModelId { get; set; } = string.Empty;
}

/// <summary>One provider-reported figure. Mirrors the domain's ProviderFact — the generic middle
/// layer, so a counter this build has never heard of still reaches the UI.</summary>
public sealed class ProviderFactDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    /// <summary>counter | money | percent | duration | timestamp | text — drives formatting.</summary>
    public string Kind { get; set; } = "text";
    /// <summary>normal | warn | critical — drives the dot next to the picker.</summary>
    public string Severity { get; set; } = "normal";
    public DateTimeOffset ObservedAt { get; set; }
    public DateTimeOffset? ResetsAt { get; set; }
}

/// <summary>A titled group of facts, with an optional link to the provider's own dashboard.</summary>
public sealed class ProviderFactSectionDto
{
    public string Title { get; set; } = string.Empty;
    public List<ProviderFactDto> Facts { get; set; } = new();
    public string? DeepLink { get; set; }
}

/// <summary>What the "i" popup shows. Sections are ordered connection-first, then model.</summary>
public sealed class ProviderInfoResult
{
    public string ModelId { get; set; } = string.Empty;
    public string ConnectionId { get; set; } = string.Empty;
    public string ConnectionName { get; set; } = string.Empty;
    public string? Provider { get; set; }
    public List<ProviderFactSectionDto> Sections { get; set; } = new();
    /// <summary>Set when nothing could be read at all (unknown model id, provider offline).</summary>
    public string? Error { get; set; }
}

/// <summary>Health state for one connection. <see cref="Ok"/> is null when not yet checked.</summary>
public sealed class ConnectionHealthDto
{
    public string? Id { get; set; }
    /// <summary>null = unchecked, true = reachable, false = unreachable.</summary>
    public bool? Ok { get; set; }
    public string? Error { get; set; }
}

/// <summary>Snapshot of health for all configured connections.
/// Broadcast as <see cref="MessageTypes.ConnectionsHealth"/>.</summary>
public sealed class ConnectionsHealthPayload
{
    public List<ConnectionHealthDto> Statuses { get; set; } = new();
}

/// <summary>Request body for connection diagnostics (ping / models / test).</summary>
public sealed class ConnectionDiagRequest
{
    /// <summary>Correlation key — echoed back in the result so the UI can match card to response.</summary>
    public string? Id { get; set; }
    public string? Provider { get; set; }
    public string? Endpoint { get; set; }

    /// <summary>The credential as a <c>secret:</c>/<c>env:</c> reference — the server materializes it
    /// just before the probe. A literal still works (a local placeholder like <c>lm-studio</c> is one),
    /// but a client is never required to hold key material to run a diagnostic.</summary>
    public string? ApiKey { get; set; }
    public string? Model { get; set; }
}

public sealed class ConnectionPingResultPayload
{
    public string? Id { get; set; }
    public bool Ok { get; set; }
    public string? Error { get; set; }
}

public sealed class ConnectionModelsResultPayload
{
    public string? Id { get; set; }
    public List<string> Models { get; set; } = new();
    public string? Error { get; set; }
}

public sealed class ConnectionTestResultPayload
{
    public string? Id { get; set; }
    public string? Reply { get; set; }
    public string? Error { get; set; }
}

/// <summary>Editable agent settings: the default mode for new chats and the four permission-effect
/// overrides. <see cref="AgentGet"/> answer / <see cref="AgentSave"/> body / broadcast result.
/// Permission values: "allow" | "ask" | "deny"; null/empty = use the mode's default.</summary>
public sealed class AgentSettingsPayload
{
    public string Mode { get; set; } = string.Empty;
    /// <summary>Available modes (server-provided, for the picker). Ignored on save.</summary>
    public List<string> Modes { get; set; } = new();
    public string? PermRead { get; set; }
    public string? PermWrite { get; set; }
    public string? PermShell { get; set; }
    public string? PermInternet { get; set; }
    /// <summary>Free-text appended to the system prompt — stored in .spla agent: custom_prompt.</summary>
    public string? CustomPrompt { get; set; }
    /// <summary>Anti-repeat guard: stop the turn when the model repeats the same tool call N times.
    /// Stored in .spla agent: loop_guard / loop_guard_repeats. Default off.</summary>
    public bool? LoopGuard { get; set; }
    public int? LoopGuardRepeats { get; set; }
    /// <summary>Seconds a <c>system_run_shell</c> command may sit silent before the tool returns
    /// control instead of continuing to wait. Stored in .spla agent: shell_timeout_seconds.
    /// 0 = disabled (wait indefinitely). Default 120.</summary>
    public int ShellTimeoutSeconds { get; set; } = 120;
    /// <summary>Persist the full tool-call/tool-result trace with the chat history, not just the
    /// final text. Stored in .spla agent: save_tool_calls. Default off.</summary>
    public bool? SaveToolCalls { get; set; }
    /// <summary>Persist abandoned-generation records (the repetition guard's discarded attempts) with
    /// the chat history. Stored in .spla agent: save_attempts. Default off.</summary>
    public bool? SaveAttempts { get; set; }
    /// <summary>How the project's AGENTS.md tree reaches the prompt — "inject" or "ignore". Stored in
    /// .spla agent: agents_md. Default "inject". See <c>ADR_20260911-2_agent_agents-md-scopes.md</c>
    /// and <c>SPLA.Domain.Models.AgentsMdMode</c>.</summary>
    public string AgentsMd { get; set; } = "inject";
    /// <summary>Every registered scheme, on and off alike, so the panel can render the full list with
    /// its switches — not just the ones currently enabled. Ignored on save; per-scheme switches travel
    /// back through <see cref="ResourceSchemeSaveDto.Enabled"/> keyed by <see cref="ResourceSchemeDto.Scheme"/>.</summary>
    public List<ResourceSchemeDto> ResourceSchemes { get; set; } = new();
    /// <summary>Per-scheme enable/disable, as sent by the panel on save. Only read on
    /// <see cref="MessageTypes.AgentSave"/>; a scheme this list omits keeps whatever the project file
    /// already said for it (absent = enabled).</summary>
    public List<ResourceSchemeSaveDto>? ResourceSchemeSwitches { get; set; }
    // UI appearance — stored in .spla ui: section
    public string Theme { get; set; } = "dark";
    public string Density { get; set; } = "norm";
    public List<string> Themes { get; set; } = new();
    public List<string> Densities { get; set; } = new();
    /// <summary>Whether a client should open a native window on a spawned session by itself, the
    /// moment it appears in the tree. Stored in .spla ui: auto_open_subagents. Default false — see
    /// <c>ResolvedSettings.AutoOpenSubagents</c>.</summary>
    public bool AutoOpenSubagents { get; set; }
    /// <summary>False when there is no .spla project to persist into (server-set; ignored on save).</summary>
    public bool CanPersist { get; set; }
}

/// <summary>The <c>mcp:</c> section — whether <c>spla serve</c> maps <c>POST /mcp</c>, and a fixed
/// port for it. Stored in .spla mcp: enabled / port. Takes effect on the next <c>spla serve</c>
/// start, same as a plugin enable flag — the listener is bound once, at startup.</summary>
public sealed class McpSettingsPayload
{
    /// <summary>Whether <c>POST /mcp</c> is offered at all. Default false (off).</summary>
    public bool Enabled { get; set; }
    /// <summary>Fixed port to bind, or null for the usual ephemeral one. An explicit <c>--port</c> on
    /// the <c>spla serve</c> command line still wins over this.</summary>
    public int? Port { get; set; }
    /// <summary>False when there is no .spla project to persist into (server-set; ignored on save).</summary>
    public bool CanPersist { get; set; }
    /// <summary>Server-set; ignored on save. True always — surfaced so the panel can say plainly that
    /// a running <c>spla serve</c> must be restarted for a change here to take effect.</summary>
    public bool RestartToApply { get; set; } = true;
}

/// <summary>One foreign MCP server as the settings panel edits and observes it: the declaration the
/// operator wrote (mirrors <see cref="SPLA.Domain.Settings"/>'s <c>SplaMcpServerSection</c> field for
/// field) plus, once a connect attempt has happened, the live status <c>McpClientManager</c> tracks
/// for it. <see cref="Env"/>/<see cref="Headers"/> carry <c>secret:</c>/<c>env:</c> references only,
/// never resolved values — see <c>agents/secrets.md</c>; nothing on this wire path calls
/// <c>SecretResolver</c>.</summary>
public sealed class McpServerDto
{
    public string Id { get; set; } = string.Empty;
    /// <summary>Display label; falls back to <see cref="Id"/> in the UI, never persisted as a fallback.</summary>
    public string? Name { get; set; }
    public bool Enabled { get; set; } = true;
    /// <summary><c>stdio</c> or <c>http</c>.</summary>
    public string Transport { get; set; } = "stdio";
    public string? Command { get; set; }
    public List<string>? Args { get; set; }
    public string? Cwd { get; set; }
    public Dictionary<string, string>? Env { get; set; }
    public string? Url { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
    public string? Description { get; set; }
    /// <summary><c>unnamed</c> (default) or <c>named</c> — see <c>SplaMcpServerSection.Origin</c>.</summary>
    public string Origin { get; set; } = "unnamed";
    /// <summary>Optional disclosure level, mirroring this server's <c>toolsets:</c> entry.</summary>
    public string? Level { get; set; }

    /// <summary>Server-set, ignored on save. <c>McpSessionState</c> as a string (<c>Connecting</c>,
    /// <c>Ready</c>, <c>Failed</c>, …), or null when this server has never been attempted this
    /// process's lifetime — a configured entry with no matching live status yet, not an error.</summary>
    public string? State { get; set; }
    /// <summary>Server-set, ignored on save. What the last connect attempt failed with, or null.</summary>
    public string? LastError { get; set; }
    /// <summary>Server-set, ignored on save. Tools actually registered — after naming refusals and
    /// collisions, not the server's own raw count.</summary>
    public int ToolCount { get; set; }
}

/// <summary>The configured foreign MCP servers plus their live status — answer to
/// <see cref="MessageTypes.McpServersGet"/>, body/answer of <see cref="MessageTypes.McpServersSave"/>,
/// and broadcast whenever <c>McpServersChanged</c> fires (a background connect/disconnect/tool-list
/// change, not just a save).</summary>
public sealed class McpServersPayload
{
    public List<McpServerDto> Servers { get; set; } = new();
    /// <summary>False when there is no .spla project to persist into (server-set; ignored on save).</summary>
    public bool CanPersist { get; set; }
    /// <summary>Server-set; ignored on save. True always — connecting/disconnecting a server only
    /// happens at startup in this wave, same rule <see cref="McpSettingsPayload"/> already documents.</summary>
    public bool RestartToApply { get; set; } = true;
}

/// <summary>Ask one server to retry its connection now. <see cref="MessageTypes.McpServersReconnect"/>
/// body.</summary>
public sealed class McpServerActionPayload
{
    public string ServerId { get; set; } = string.Empty;
}

/// <summary>One registered resource scheme as the settings panel sees it: what it is, what it
/// supports, and whether it is currently switched on. Mirrors <c>SPLA.Domain.Resources.SchemeCard</c>
/// but as a plain wire DTO — this assembly references nothing from the engine.</summary>
public sealed class ResourceSchemeDto
{
    public string Scheme { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;

    /// <summary>Wire verb words ("read", "write", …), lower-case — the same vocabulary the system
    /// prompt uses, so a person reading the panel and the prompt sees one language.</summary>
    public List<string> Verbs { get; set; } = new();

    public bool Enabled { get; set; } = true;
}

/// <summary>One row of the per-scheme switch the panel sends back on save.</summary>
public sealed class ResourceSchemeSaveDto
{
    public string Scheme { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

/// <summary>Result of registering the .spla file association — answer to <see cref="MessageTypes.SystemRegisterAssociation"/>.</summary>
public sealed class SystemRegisterAssociationResultPayload
{
    public bool Ok { get; set; }
    public string? Message { get; set; }
}

/// <summary>One plugin's editable state. The settings blob is opaque to host and client alike — it
/// travels as a JSON string (<see cref="SettingsJson"/>) and is never interpreted here; the host
/// converts it to/from the YAML-backed mapping in ConfigLoader.</summary>
public sealed class PluginEditDto
{
    public string Id { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public string? Version { get; set; }
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How far this plugin's tool set may reach the model: <c>disabled</c>, <c>skill_demand</c>,
    /// <c>agent_demand</c>, <c>enabled</c>. This is the DISCLOSURE decision, distinct from
    /// <see cref="Enabled"/>, which is delivery — whether the assembly is loaded at all.
    /// <para>Absent (null) means no explicit level: the set follows <see cref="Enabled"/>, which is
    /// how every project written before tool sets keeps behaving as it did.</para>
    /// </summary>
    public string? Level { get; set; }

    /// <summary>Effective state name (Enabled / DisabledByUser / DisabledByDependency / LoadError…). Read-only.</summary>
    public string? State { get; set; }
    public string? StateReason { get; set; }
    public string? CustomPrompt { get; set; }
    /// <summary>The plugin's opaque settings blob serialized to JSON (null when none).</summary>
    public string? SettingsJson { get; set; }
    /// <summary>URL of the plugin's prebuilt web settings module (see <c>web_settings_entry</c> in
    /// meta.yaml), or null when the plugin has none — the client falls back to the generic JSON editor.</summary>
    public string? WebSettingsUrl { get; set; }

    /// <summary>URL of the plugin's prebuilt web PANEL module (see <c>web_panel_entry</c> in
    /// meta.yaml), or null when the plugin contributes no dock panel.</summary>
    public string? WebPanelUrl { get; set; }

    /// <summary>Tab title for that panel, and an emoji for its tool-strip button. They travel beside
    /// the URL, not inside the bundle: the strip draws the button before the bundle is loaded, and
    /// has to keep drawing it if the bundle never loads.</summary>
    public string? PanelTitle { get; set; }
    public string? PanelIcon { get; set; }
}

/// <summary>Invokes an ad-hoc action on a plugin's web settings UI (e.g. "Test Connection").
/// <see cref="MessageTypes.PluginAction"/> request body.</summary>
public sealed class PluginActionPayload
{
    public string PluginId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    /// <summary>Action-specific argument, serialized to JSON by the caller; opaque to the host.</summary>
    public string? ValueJson { get; set; }
}

/// <summary>Answer to <see cref="MessageTypes.PluginAction"/>.</summary>
public sealed class PluginActionResultPayload
{
    public bool Ok { get; set; }
    /// <summary>JSON-serialized result on success, or an error message in <see cref="Error"/> on failure.</summary>
    public string? ResultJson { get; set; }
    public string? Error { get; set; }
}

/// <summary>The discovered plugins. <see cref="PluginsGet"/> answer / <see cref="PluginsSave"/> body /
/// broadcast result.</summary>
public sealed class PluginsPayload
{
    public List<PluginEditDto> Plugins { get; set; } = new();
    public bool CanPersist { get; set; }

    /// <summary>True when enable/disable takes effect only on the next service start (plugins load once).</summary>
    public bool RestartToApply { get; set; }
}

/// <summary>
/// One switchable capability — a built-in <c>core.*</c> feature or a skill. Plugins keep their own
/// richer <see cref="PluginEditDto"/> (settings blob, web settings URL), but all three render through
/// the same row in the Capabilities settings group, so the shared shape lives here.
/// </summary>
public sealed class CapabilityDto
{
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// A skill's full address, <c>branch:id</c> — the thing that actually identifies it, since two
    /// branches may hold the same name. Empty for built-ins, which have no branch.
    ///
    /// <para>This is what a save must key on and what a list must key rows on: two editions of one
    /// name would otherwise collapse into a single row and a single switch.</para>
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>"builtin" or "skill".</summary>
    public string Kind { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool Enabled { get; set; } = true;

    /// <summary>Resolved state name — Available / MissingPrerequisites / DisabledByUser /
    /// DisabledByTrust for skills, Enabled / DisabledByUser for built-ins. Read-only.</summary>
    public string? State { get; set; }
    public string? StateReason { get; set; }

    /// <summary>Provider id for a skill ("project", "machine", "plugin:network"); null for built-ins.</summary>
    public string? Source { get; set; }
    public string? SourceLabel { get; set; }

    /// <summary>Normalised subject words. Skills only — what the panel's facets filter on, and the
    /// only place a person can see the vocabulary drifting.</summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>Unsatisfied requirements, so the panel can name them and offer to enable the owning
    /// plugin instead of just reporting that something is missing.</summary>
    public List<string> MissingTools { get; set; } = new();
    public List<string> MissingFeatures { get; set; } = new();
    public List<string> MissingPlugins { get; set; } = new();

    /// <summary>Ids this capability depends on (built-ins only) — enabling it pulls them in.</summary>
    public List<string> Requires { get; set; } = new();
}

/// <summary>Where the listed skills came from — shown as group headers, and as guidance on where to
/// drop a new skill file.</summary>
public sealed class SkillSourceDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Trust { get; set; } = "Trusted";

    /// <summary>Which layer declared it: Project / Machine / Granted / Deployment. The panel shows
    /// both halves of the fond as one list — a person needs to see the whole thing, not the half they
    /// own — so each row has to say where it came from.</summary>
    public string Origin { get; set; } = "Machine";

    /// <summary>False when this branch is switched off. Off is not gone: an inherited branch can only
    /// be darkened, never deleted, so that nobody is left wondering whether it ever existed.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>True when the row itself lives in this person's own store and can be edited or
    /// removed outright. A prescribed row is not editable in place — switching it off records an
    /// override under the same id instead, which is why every row is still switchable.</summary>
    public bool Editable { get; set; }

    /// <summary>True when this location carries an explicit trust grant. Kept separate from
    /// <see cref="Trust"/> so "trusted because I approved this folder" never looks like "trusted
    /// because nothing said otherwise".</summary>
    public bool TrustGranted { get; set; }

    /// <summary>How much of this source reaches the model unasked — OutOfCatalog / Findable /
    /// InCatalog / OnShelf. Read-only here: the level is a deployment decision in <c>.spla</c>, not a
    /// panel toggle, and showing it is how a person understands why a skill is switched on and still
    /// never chosen.</summary>
    public string Level { get; set; } = "OnShelf";

    /// <summary>Filesystem location for folder-backed sources; null for anything else.</summary>
    public string? Path { get; set; }
}

/// <summary>Every known skill with its source and state. <see cref="MessageTypes.SkillsGet"/> answer /
/// <see cref="MessageTypes.SkillsSave"/> body / broadcast result.</summary>
public sealed class SkillsPayload
{
    public List<CapabilityDto> Skills { get; set; } = new();
    public List<SkillSourceDto> Sources { get; set; } = new();
    public bool CanPersist { get; set; }
}

/// <summary>
/// The branches this person owns — <see cref="MessageTypes.SkillSourcesGet"/> answer and
/// <see cref="MessageTypes.SkillSourcesSave"/> body.
///
/// <para>Only the granted half travels here. Prescribed entries are read-only by construction and
/// already arrive with <see cref="SkillsPayload.Sources"/>; sending them back would invite a client
/// to "save" them, and the only place they could be saved to is a committed project file.</para>
/// </summary>
public sealed class SkillSourcesPayload
{
    public List<SkillSourceEditDto> Sources { get; set; } = new();
}

/// <summary>One editable branch, as the panel holds it.</summary>
public sealed class SkillSourceEditDto
{
    /// <summary>The declared name. Reusing the name of a prescribed branch is how you override it —
    /// that is a feature, and it is the only way to switch an inherited branch off from the UI.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Absent for a pure override (a row that only says <c>enabled: false</c>).</summary>
    public string? Path { get; set; }

    public string? Label { get; set; }

    /// <summary>OutOfCatalog / Findable / InCatalog / OnShelf. How much reaches the model unasked —
    /// context economy, which is the fond owner's call and has nothing to do with trust.</summary>
    public string? Level { get; set; }

    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Approve or withdraw approval of one location's contents —
/// <see cref="MessageTypes.SkillSourceTrust"/>.
///
/// <para>Deliberately not part of the save. Adding a folder and vouching for its text are different
/// acts with different costs: the first is bookkeeping, the second puts somebody else's words into
/// the system prompt. Folding them together would mean one dialog answering two questions, and
/// people answer that dialog once and stop reading it.</para>
/// </summary>
public sealed class SkillSourceTrustPayload
{
    /// <summary>The branch to act on, by its resolved id.</summary>
    public string SourceId { get; set; } = string.Empty;

    /// <summary>True to grant, false to withdraw.</summary>
    public bool Trusted { get; set; }
}

/// <summary>The built-in <c>core.*</c> capabilities. <see cref="MessageTypes.FeaturesGet"/> answer /
/// <see cref="MessageTypes.FeaturesSave"/> body / broadcast result.</summary>
public sealed class FeaturesPayload
{
    public List<CapabilityDto> Features { get; set; } = new();
    public bool CanPersist { get; set; }

    /// <summary>Always true: feature tools are registered once at startup, so a change to the set
    /// takes effect on the next service start. Skills, by contrast, apply immediately.</summary>
    public bool RestartToApply { get; set; } = true;
}

/// <summary>Asks the server for a debug snapshot. <see cref="Kind"/> selects which inspector view.</summary>
public sealed class DebugRequestPayload
{
    /// <summary>One of <see cref="DebugKinds"/>.</summary>
    public string Kind { get; set; } = string.Empty;
}

/// <summary>Asks for one blob of the envelope's chat by handle (<see cref="MessageTypes.DebugBlobGet"/>).</summary>
public sealed class DebugBlobGetPayload
{
    /// <summary>The blob handle, with or without the <c>blob:</c> prefix.</summary>
    public string Handle { get; set; } = string.Empty;
}

/// <summary>
/// One blob's picture (<see cref="MessageTypes.DebugBlobResult"/>). Only image content is served:
/// this exists so a person can look at what a tool stored, not as a general download channel for
/// bulk data — anything else answers with <see cref="Error"/> and no <see cref="Url"/>.
/// </summary>
public sealed class DebugBlobResultPayload
{
    public string Handle { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    /// <summary>The picture as a <c>data:</c> URL; null when refused or not found.</summary>
    public string? Url { get; set; }
    public string? Error { get; set; }
}

public static class DebugKinds
{
    public const string KvSession = "kv.session";
    public const string KvProject = "kv.project";
    public const string Blobs = "blobs";

    /// <summary>What has moved between perimeters in this process, and how often. The visible half
    /// of shadow mode — a mode you cannot see is a log file nobody reads.</summary>
    public const string Edges = "edges";
    public const string LastContext = "context.last";
    public const string Prompt = "prompt";

    /// <summary>Full live state of instance tracking for this process: overall state, lock file info,
    /// outstanding asks, configured ask timeout, and per-chat turn activity.</summary>
    public const string Instances = "instances";
}

/// <summary>One known project as the picker/tree sees it — enough to list and choose, no store opened.</summary>
public sealed class ProjectDescriptorDto
{
    public string Id { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? ManifestPath { get; set; }
    public string? LastOpened { get; set; }
}

/// <summary>Opens a known project by id (<see cref="MessageTypes.ProjectOpen"/>).</summary>
public sealed class ProjectOpenPayload
{
    public string ProjectId { get; set; } = string.Empty;
}

/// <summary>Creates a new project from a manifest path (<see cref="MessageTypes.ProjectCreate"/>).</summary>
public sealed class ProjectCreatePayload
{
    public string ManifestPath { get; set; } = string.Empty;
    public string? Name { get; set; }

    /// <summary>Profile name (see ProjectProfiles.AllNames); absent or unrecognized falls back to
    /// ProjectProfiles.Default. A string on the wire, not the enum, so an old client sending nothing
    /// still parses cleanly and a typo degrades to the default instead of a protocol error.</summary>
    public string? Profile { get; set; }
}

/// <summary>Asks a running instance to shut down (<see cref="MessageTypes.InstanceStop"/>).</summary>
public sealed class InstanceStopPayload
{
    /// <summary>When true, cancel every running turn first rather than refusing because one is in
    /// flight — the caller is choosing to lose in-progress work, not asking the instance to guess
    /// whether that is acceptable.</summary>
    public bool Force { get; set; }
}

// ──────────────────────────────────────────────────────────────────────────
//  Server → Client
// ──────────────────────────────────────────────────────────────────────────

/// <summary>
/// What one instance is doing right now — answer to <see cref="MessageTypes.InstanceStatus"/>, and
/// the shape <see cref="MessageTypes.InstanceStop"/> answers with when it refuses. <see cref="State"/>
/// is the wire name from <c>SPLA.Domain.Project.InstanceStates.Name</c>, not the raw enum, so a CLI
/// and a browser client read the exact same vocabulary a person would see in a badge.
/// </summary>
public sealed class InstanceStatusPayload
{
    public string InstanceId { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string? ProjectName { get; set; }
    public int Clients { get; set; }

    /// <summary>Only meaningful on the answer to <see cref="MessageTypes.InstanceStop"/>: true once the
    /// shutdown was accepted and is underway. Absent (false) on a plain status answer.</summary>
    public bool Stopping { get; set; }

    /// <summary>Why a non-forced stop was refused — naming the state ("a turn is running") rather than
    /// leaving the caller to infer it from <see cref="State"/> alone. Null when not refused.</summary>
    public string? Refusal { get; set; }
}

/// <summary>Answer to <see cref="MessageTypes.ProjectList"/>/<see cref="MessageTypes.ProjectRecent"/>.</summary>
public sealed class ProjectListResultPayload
{
    public List<ProjectDescriptorDto> Projects { get; set; } = new();
}

/// <summary>
/// Full context for one project — the same fields <see cref="WelcomePayload"/> carries for the
/// connection's default project, keyed explicitly by <see cref="ProjectId"/> so a client juggling
/// several open projects over one socket can tell them apart. Answer to
/// <see cref="MessageTypes.ProjectOpen"/>/<see cref="MessageTypes.ProjectCreate"/>.
/// </summary>
public sealed class ProjectContextPayload
{
    public string ProjectId { get; set; } = string.Empty;
    public string? ProjectName { get; set; }
    public string? WorkspacePath { get; set; }
    public List<ConnectionDto> Connections { get; set; } = new();
    public string[] Modes { get; set; } = System.Array.Empty<string>();
    public string DefaultMode { get; set; } = string.Empty;
    public string Theme { get; set; } = "dark";
    public string Density { get; set; } = "norm";

    /// <summary>Same value <see cref="WelcomePayload.Language"/> carries. Machine-level, so switching
    /// projects never switches the language — it is repeated here only so a client that opens a
    /// project without a fresh welcome has every field it needs from one message.</summary>
    public string Language { get; set; } = "en";
}

public sealed class WelcomePayload
{
    public string ProtocolVersion { get; set; } = Contracts.ProtocolVersion.Current;
    public string ActorId { get; set; } = string.Empty;
    public string[] Capabilities { get; set; } = System.Array.Empty<string>();
    public string ServerName { get; set; } = "SPLA";

    /// <summary>The authenticated user (Negotiate/NTLM). Empty when the server runs without auth
    /// (loopback/embedded). UserKey is the stable SID; UserName is the human DOMAIN\user for display.</summary>
    public string UserKey { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;

    /// <summary>The connection's default project id — omit ProjectId on later messages to mean this one.</summary>
    public string ProjectId { get; set; } = string.Empty;
    public string? ProjectName { get; set; }
    public string? WorkspacePath { get; set; }

    /// <summary>Non-null only when this build was published from a branch other than main — the
    /// client shows a warning banner so a non-main build in daily use doesn't pass for main.</summary>
    public string? Branch { get; set; }

    /// <summary>Project connections a chat can point at, and the available agent modes — so a client
    /// can offer per-chat model/mode pickers without hardcoding them.</summary>
    public List<ConnectionDto> Connections { get; set; } = new();
    public string[] Modes { get; set; } = System.Array.Empty<string>();
    public string DefaultMode { get; set; } = string.Empty;

    /// <summary>UI appearance resolved from the project file — the client applies these on first
    /// connect so per-project themes load immediately without a separate get/result round-trip.</summary>
    public string Theme { get; set; } = "dark";
    public string Density { get; set; } = "norm";

    /// <summary>The interface language, resolved from the machine layer (never from the project — see
    /// <see cref="SPLA.Domain.Settings.SettingsResolver.Language"/>). It has to travel on the wire:
    /// the page is served from an ephemeral loopback port, so its origin changes on every launch and
    /// the browser hands it a fresh, empty localStorage each time. This message is what remembers.</summary>
    public string Language { get; set; } = "en";
}

public sealed class ChatListResultPayload
{
    public List<ChatSummaryDto> Chats { get; set; } = new();
}

/// <summary>The project's UI appearance after a change — broadcast as <see cref="MessageTypes.AppearanceChanged"/>.
/// Every window applies these; the native shell picks them up via the webview bridge.</summary>
public sealed class AppearanceChangedPayload
{
    public string Theme { get; set; } = "dark";
    public string Density { get; set; } = "norm";
    /// <summary>See <see cref="AgentSettingsPayload.AutoOpenSubagents"/>. Nullable on the way IN
    /// (<c>appearance.save</c>): a theme/density-only save omits it, and null there means "leave it
    /// as it was" rather than "turn it off" — see <see cref="SPLA.Service.SettingsOps.SaveAppearance"/>.
    /// Always present on the way OUT (<c>appearance.changed</c>): every window needs the actual
    /// current value, not "unspecified".</summary>
    public bool? AutoOpenSubagents { get; set; }
}

/// <summary>The interface language a person picked (<c>language.save</c>), as a BCP-47 tag.
/// <para>Deliberately not broadcast back the way appearance is. <c>appearance.changed</c> goes to
/// every window of a project, which is right for project data; a language is per-person, and on a
/// multi-user server that same fan-out would retitle somebody else's screen. Each window learns the
/// language from its own <see cref="WelcomePayload"/> at connect instead.</para></summary>
public sealed class LanguagePayload
{
    public string Language { get; set; } = "en";
}

/// <summary>Full state of a chat the client just opened (or created): its existing messages + settings.</summary>
public sealed class ChatOpenedPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<ChatMessageDto> Messages { get; set; } = new();
    public string Mode { get; set; } = string.Empty;
    public string? ModelId { get; set; }

    /// <summary>The chat's effective temperature — its own override, else the project default. Sent on
    /// open for the same reason as the mode: the status bar has to show what this chat actually runs
    /// on, not what the project would have given a new one.</summary>
    public double Temperature { get; set; }

    /// <summary>The chat's effective reasoning selection, in the scalar grammar. Empty = the model's
    /// own default. What the model will <i>accept</i> is a separate, provider-described question —
    /// see <see cref="ChatReasoningRequest"/>.</summary>
    public string Reasoning { get; set; } = string.Empty;

    /// <summary>The skill running in this chat, or null. Sent on open so a window attaching to a chat
    /// that was left mid-skill can offer the way out immediately.</summary>
    public string? ActiveSkillId { get; set; }

    /// <summary>Tool sets this chat can see, raised or merely announced. Same reason as the active
    /// skill: a window attaching mid-conversation has to show what the model can currently reach.</summary>
    public List<ToolSetStateDto> ToolSets { get; set; } = new();

    /// <summary>Whether this chat has taken in anything from a source nobody named, and what did it.
    /// Sent on open because the flag survives a reload — a window attaching to a chat that went to
    /// the open web yesterday has to show it.</summary>
    public ChatDoubtDto Doubt { get; set; } = new();

    /// <summary>Whether a turn is running in this chat at the moment it is opened. Without this the
    /// composer had to guess from events it happened to witness, so a window that attached mid-turn
    /// (or a reload) offered Send on a chat that was busy.</summary>
    public bool TurnActive { get; set; }
    /// <summary>What this chat is doing, in the instance vocabulary — same values and same meaning as
    /// <see cref="ChatSummaryDto.State"/>. Sent on open as well as in the list so a window that opens
    /// a chat mid-question shows the badge immediately rather than waiting for the next list.</summary>
    public string State { get; set; } = "idle";

    /// <summary>The sentence the model is streaming right now, or null when nothing is in flight.
    /// <para>The message list is what has been PERSISTED, which by definition cannot contain an
    /// unfinished answer — so a window opening a working chat used to show an empty log until the turn
    /// ended, and a window re-opening one it was already watching threw away the live text it had.
    /// The bubble index is the live stream's own, so a client that gets this and then more chunks for
    /// the same bubble continues it instead of starting a second one.</para></summary>
    public LivePartialDto? Live { get; set; }

    /// <summary>
    /// This chat's progress nodes still running at the moment it was opened — turn tree and
    /// background-task trees alike, same shape and same namespaced ids as the live <c>progress.node</c>
    /// event (ADR_20260910-2 §4.4, wave 1). A window attaching mid-turn merges these into its progress
    /// tree store exactly like a live node, then keeps listening for more; an old client that does not
    /// know this field simply never sees the mid-turn tree until the next tick arrives on the wire the
    /// way it always did.
    /// </summary>
    public List<ProgressNodePayload> OpenProgressNodes { get; set; } = new();

    /// <summary>This chat's background tasks still running at the moment it was opened — same shape
    /// <c>task.list.result</c> uses. Additive, wave 1: an old client ignores it and still learns about
    /// tasks from <c>task.list</c>/<c>task.state.changed</c> as before.</summary>
    public List<TaskSummaryDto> RunningTasks { get; set; } = new();
}

/// <summary>An answer that has been started and not finished. See <see cref="ChatOpenedPayload.Live"/>.</summary>
public sealed class LivePartialDto
{
    public int MsgIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Reasoning { get; set; } = string.Empty;
}

/// <summary>
/// The chat's doubt flag and its causes. Causes travel with it because the person deciding whether
/// to clear it needs to see what they are clearing — a bare red dot with no account of itself gets
/// dismissed on reflex.
/// </summary>
public sealed class ChatDoubtDto
{
    public bool Raised { get; set; }
    public List<ChatDoubtCauseDto> Causes { get; set; } = new();
}

public sealed class ChatDoubtCauseDto
{
    /// <summary>Zone it came from, e.g. <c>web:news.example.com</c>.</summary>
    public string Zone { get; set; } = string.Empty;

    /// <summary>What arrived — a URL, a handle, a memory key.</summary>
    public string What { get; set; } = string.Empty;

    public string At { get; set; } = string.Empty;
}

public sealed class DeltaPayload
{
    public int MsgIndex { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Set only on <c>llm.turn.start</c> (null on plain <c>delta</c> frames, where it means
    /// nothing): the wire-namespaced prefix (see <c>SplaServiceHost.WireChatProgress</c>) of the
    /// progress-tree nodes that belong to the turn that is starting. The client resets its node map
    /// on a new turn boundary, and needs this to know which nodes are the old turn's own — and,
    /// crucially, which are NOT: a background task's tree carries a different prefix and must
    /// survive the reset the way its still-arriving <c>progress.node</c> updates already assume.
    /// </summary>
    public string? ProgressTreeId { get; set; }
}

public sealed class ReasoningPayload
{
    public int MsgIndex { get; set; }
    public string Text { get; set; } = string.Empty;
}

/// <summary>One generation the repetition guard abandoned mid-stream. <see cref="MessageTypes.Attempt"/>
/// body.</summary>
public sealed class AttemptPayload
{
    /// <summary>Which bubble this attempt belongs to — same source as <see cref="DeltaPayload.MsgIndex"/>.</summary>
    public int MsgIndex { get; set; }

    /// <summary>1-based position of this attempt within the call.</summary>
    public int Index { get; set; }

    /// <summary>Why it was abandoned — mirrors the domain's AttemptOutcome as a plain string, the same
    /// reason <see cref="ToolResultPayload.Outcome"/> is a string: this assembly references nothing
    /// from the engine.</summary>
    public string Outcome { get; set; } = string.Empty;

    /// <summary>Human-readable cause, e.g. "repetition in reasoning: period 137 chars, x24".</summary>
    public string? Note { get; set; }

    /// <summary>Characters the abandoned generation produced before it was cut off.</summary>
    public int Chars { get; set; }

    public long DurationMs { get; set; }

    /// <summary>The pause before the next attempt, in milliseconds; null when none followed. This is
    /// the event that tells a waiting chat how long it is waiting — see <see cref="AttemptDto.WaitMs"/>.</summary>
    public long? WaitMs { get; set; }

    /// <summary>Whether <see cref="WaitMs"/> is the provider's own figure — see
    /// <see cref="AttemptDto.WaitStated"/>.</summary>
    public bool WaitStated { get; set; }

    /// <summary>The abandoned answer text. Carried on the live event (not just on the stored message's
    /// <see cref="AttemptDto"/>) so a reader can open it the moment the guard reports it, without
    /// waiting for the chat to be saved and reopened.</summary>
    public string? Content { get; set; }

    /// <summary>The abandoned reasoning text, captured the same way as <see cref="Content"/>.</summary>
    public string? Reasoning { get; set; }
}

/// <summary>Server event for the user message that started the current turn. <see cref="Text"/> lets
/// clients render server-initiated turns; ordinary client-initiated turns use it only as a fallback
/// because their optimistic local echo is already visible.</summary>
public sealed class UserMessagePayload
{
    public string MsgId { get; set; } = string.Empty;
    public string? CreatedAt { get; set; }
    public string? Text { get; set; }

    /// <summary>Mirrors <see cref="ChatMessageDto.PeerFrom"/> — set when this user-turn message is
    /// actually an incoming reply across a correspondence, so the client renders it live as speech
    /// ("← from &lt;PeerFrom&gt;") instead of an ordinary human bubble the instant it lands, rather than
    /// only after the chat is next reopened.</summary>
    public string? PeerFrom { get; set; }

    /// <summary>Arbitrary files attached to this message, if any.</summary>
    public List<FileAttachmentDto>? Files { get; set; }
}

public sealed class AssistantMessagePayload
{
    public int MsgIndex { get; set; }
    public ChatMessageDto Message { get; set; } = new();
}

public sealed class ToolStartedPayload
{
    public ToolCallDto ToolCall { get; set; } = new();
}

public sealed class ToolProgressPayload
{
    public string ToolCallId { get; set; } = string.Empty;
    public string ToolName { get; set; } = string.Empty;
    public long Current { get; set; }
    public long Total { get; set; }
    public double? Fraction { get; set; }
    public string? Message { get; set; }
    public List<ToolProgressDetailDto>? Details { get; set; }
}

public sealed class ToolProgressDetailDto
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

/// <summary>
/// One node of the turn's progress tree, whole, on every change. Sent as a flat stream rather than a
/// snapshot of the tree: a turn's tree is append-only and a node's identity is stable, so a client
/// rebuilds the shape by keeping what it has been told and attaching each node to
/// <see cref="ParentId"/>. Sending the tree each time would carry the same nodes over and over for the
/// sake of one that moved.
/// <para><see cref="ParentId"/> is null for a top-level tool call. A node whose parent the client has
/// not seen should be held, not dropped — nothing guarantees a parent's frame won reaches first when
/// parallel work is reporting.</para>
/// </summary>
public sealed class ProgressNodePayload
{
    /// <summary>Stable within the turn. The key a client updates in place.</summary>
    public string NodeId { get; set; } = string.Empty;

    /// <summary>Enclosing node, or null for a top-level call.</summary>
    public string? ParentId { get; set; }

    /// <summary>The model-facing tool name, or — for a spawned run — the task it was given.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>`running`, `completed` or `failed`.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>The node's latest tick, when it has reported one. Null while it has said nothing.</summary>
    public long? Current { get; set; }
    public long? Total { get; set; }
    public double? Fraction { get; set; }
    public string? Message { get; set; }
    public List<ToolProgressDetailDto>? Details { get; set; }
}

public sealed class ToolResultPayload
{
    public string ToolCallId { get; set; } = string.Empty;
    public string ToolName { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;

    /// <summary>How the call ended: <c>Ok</c>, <c>Failed</c> or <c>Refused</c>. A client that does
    /// not read it renders exactly what it rendered before, which is why this could be added without
    /// a protocol break — but until it existed, no client could tell an answer from a refusal.
    /// <para>A plain string, not the domain enum: this assembly deliberately references nothing, so
    /// that a client can speak the protocol without taking the engine with it.</para></summary>
    public string Outcome { get; set; } = "Ok";

    /// <summary>Why it failed or was refused; null when it succeeded. Short and machine-facing —
    /// the sentence for the model is already in <see cref="Result"/>.</summary>
    public string? Reason { get; set; }

    /// <summary>Pointers the tool attached alongside its text (<c>ToolResource</c> content) — kept
    /// out of <see cref="Result"/> deliberately, since only <c>TextContent</c> ever reaches the model
    /// (<c>ConversationOrchestrator</c>). <c>agent_spawn</c>/<c>agent_spawn_batch</c> use this to hand
    /// the UI a link to the spawned session's chat id without that id ever entering the model's
    /// context (PLAN_20260902 wave 7, item 5: "ссылка на сессию … в итоге вызова"). Null/empty for
    /// the overwhelming majority of tool results, which have nothing to point at.</summary>
    public List<ToolResourceDto>? Resources { get; set; }

    /// <summary>Pictures the tool returned (<c>ToolImage</c> content), as <c>data:</c> URLs named the
    /// way the model is shown them — so a watcher sees the picture under the call that produced it the
    /// moment it arrives, not only after the chat is reopened. Null when the call returned none.</summary>
    public List<ImageDto>? Images { get; set; }
}

/// <summary>One <c>ToolResource</c> content block, projected to the wire.</summary>
public sealed class ToolResourceDto
{
    public string Uri { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public string? Description { get; set; }
}

public sealed class NoticePayload
{
    public string Text { get; set; } = string.Empty;
}

public sealed class TokenUsagePayload
{
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    /// <summary>Provider-reported prompt cache reads and writes for this model call.</summary>
    public long? CachedTokens { get; set; }
    public long? CacheWriteTokens { get; set; }

    /// <summary>The model's operative context window in tokens, when known (connection override or
    /// provider-detected). Lets the client render prompt usage as a fraction of the window and warn
    /// before the provider rejects the request. Null = unknown.</summary>
    public int? ContextLength { get; set; }
}

/// <summary>One usage scope's running totals (session/project/machine), shaped for direct display.</summary>
public sealed class TokenUsageScopePayload
{
    public long PromptTokens { get; set; }
    public long CompletionTokens { get; set; }
    public long Turns { get; set; }
    public long TotalTokens { get; set; }
}

/// <summary>Answer to <see cref="Protocol.MessageTypes.UsageGet"/> — session (this process), project
/// (.spla/token-usage.json) and machine-global (~/.spla/token-usage.json) totals.</summary>
public sealed class UsageResultPayload
{
    public TokenUsageScopePayload Session { get; set; } = new();
    public TokenUsageScopePayload Project { get; set; } = new();
    public TokenUsageScopePayload Machine { get; set; } = new();
}

/// <summary>Sent when a chat's turn finishes (the agent loop returned), so the client can re-enable input.</summary>
public sealed class TurnCompletePayload
{
    public bool Cancelled { get; set; }
    public string? Error { get; set; }

    /// <summary>The skill still running once the turn ended, or null.
    /// <para>End of turn is exactly when a stuck skill becomes visible and actionable: the model was
    /// supposed to call <c>skill_deactivate</c> as its final step, and if it did not, the chat is now
    /// idle with a skill still pinned — index suppressed, a second activation refused. Reporting it
    /// here means the client can offer the unload control at the moment it is needed, with no event
    /// subscription to keep alive.</para></summary>
    public string? ActiveSkillId { get; set; }
}

/// <summary>Request to hand a skill to a chat — the person choosing, rather than the model.
/// Answered with <see cref="ChatSkillStatePayload"/>, or an error naming why not.</summary>
public sealed class ChatSkillActivatePayload
{
    public string ChatId { get; set; } = string.Empty;

    /// <summary>Skill id. May name a skill the model was never told about: an out-of-catalog source
    /// is invisible to the model and fully visible to its owner, and that is the point of it.</summary>
    public string SkillId { get; set; } = string.Empty;
}

/// <summary>Request to end the skill running in a chat — the user's way out when the model never
/// called <c>skill_deactivate</c>. Answered with <see cref="ChatSkillStatePayload"/>.</summary>
public sealed class ChatSkillDeactivatePayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>A chat's active-skill state, broadcast to the chat's watchers after it changes so every
/// window on that chat agrees.</summary>
public sealed class ChatSkillStatePayload
{
    public string ChatId { get; set; } = string.Empty;
    public string? ActiveSkillId { get; set; }
}

/// <summary>A chat's doubt flag, broadcast to every window watching it — two windows on one chat
/// must not disagree about whether it is marked.</summary>
public sealed class ChatDoubtStatePayload
{
    public string ChatId { get; set; } = string.Empty;
    public ChatDoubtDto Doubt { get; set; } = new();
}

/// <summary>Clears a chat's doubt flag.</summary>
public sealed class ChatDoubtClearPayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>
/// One tool set as a chat currently sees it. Sets the user levelled off are never sent — for this
/// chat they do not exist.
/// <para>Both halves travel together on purpose: <see cref="Level"/> is the standing permission and
/// <see cref="By"/> is who raised it here (empty when it is merely announced). The status bar weights
/// them by what they actually cost in context — a fully disclosed set carries all its definitions,
/// an announced one costs a single line.</para>
/// </summary>
public sealed class ToolSetStateDto
{
    public string SetId { get; set; } = string.Empty;

    /// <summary>"skill", "agent", "user" — or empty when the set is announced but not raised.</summary>
    public string By { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string Level { get; set; } = string.Empty;

    /// <summary>True when the set's tools are in this chat's context right now.</summary>
    public bool Disclosed { get; set; }
}

/// <summary>Request to lower a tool set raised in a chat — the person's control, the reason
/// <c>toolset_deactivate</c> can stay a permission for the model rather than a duty.
/// Answered with <see cref="ChatToolSetStatePayload"/>.</summary>
public sealed class ChatToolSetDeactivatePayload
{
    public string ChatId { get; set; } = string.Empty;
    public string SetId { get; set; } = string.Empty;
}

/// <summary>A chat's tool sets, broadcast to its watchers after any change.</summary>
public sealed class ChatToolSetStatePayload
{
    public string ChatId { get; set; } = string.Empty;
    public List<ToolSetStateDto> Sets { get; set; } = new();
}

// ── Background tasks ─────────────────────────────────────────────────────
// See docs/adr/ADR_20260824-2_core_background-tool-calls.md. The shapes below exist ahead of the
// registry that fills them (plan step 0.7) so a client can render an always-empty panel today and
// only wire it up when wave 1 makes tasks real, instead of shipping a second protocol change later.

public sealed class TaskListPayload
{
    public string ChatId { get; set; } = string.Empty;
}

/// <summary>One background task as a client needs it for a panel row: enough to show and to ask
/// <see cref="TaskState"/>/<see cref="TaskCancel"/> about, never the tool's raw arguments in full —
/// those may be long, and a summary is what a row has room for.</summary>
public sealed class TaskSummaryDto
{
    public string TaskId { get; set; } = string.Empty;
    public string ToolName { get; set; } = string.Empty;
    /// <summary>"Running" / "Completed" / "Failed" / "Cancelled" — mirrors the task's own state enum
    /// by name, not by a second vocabulary the client would have to keep in sync with the server's.</summary>
    public string State { get; set; } = string.Empty;
    public string StartedAt { get; set; } = string.Empty;
}

public sealed class TaskListResult
{
    public string ChatId { get; set; } = string.Empty;
    public List<TaskSummaryDto> Tasks { get; set; } = new();
}

public sealed class TaskStatePayload
{
    public string ChatId { get; set; } = string.Empty;
    public string TaskId { get; set; } = string.Empty;
}

/// <summary>A finished task's result rides the same shape a live <see cref="TaskListResult"/> row
/// does, plus the text a completed task produced — null while <see cref="TaskSummaryDto.State"/> is
/// still "Running", where there is nothing finished to show yet.</summary>
public sealed class TaskStateResult
{
    public string ChatId { get; set; } = string.Empty;
    public TaskSummaryDto? Task { get; set; }
    public string? Result { get; set; }
}

public sealed class TaskCancelPayload
{
    public string ChatId { get; set; } = string.Empty;
    public string TaskId { get; set; } = string.Empty;
}

public sealed class TaskStateChangedPayload
{
    public string ChatId { get; set; } = string.Empty;
    public TaskSummaryDto Task { get; set; } = new();
}

// ── Correspondence graph (PLAN_20260902 wave 7б) ───────────────────────
// See docs/adr/ADR_20260827-2_core_roles.md §2.5's last row. One wire DTO per
// SPLA.Domain.Settings.CorrespondenceEdge — the service-side seam (RuntimeProjections' own pattern)
// keeps the runtime/domain layer ignorant of DTOs, so the mapping lives beside the handler, not here.

/// <summary>One edge of the project-wide correspondence graph — an arrow from whoever opened the
/// correspondence to the correspondent they addressed, carrying both directions' reply counts and
/// estimated token volume so a viewer can see imbalance directly: a role that only sends
/// (<see cref="RepliesFromCorrespondent"/> stuck at zero) or a role nobody answers.</summary>
public sealed class CorrespondenceEdgeDto
{
    public string FromChatId { get; set; } = string.Empty;
    public string FromRole { get; set; } = string.Empty;
    public string ToChatId { get; set; } = string.Empty;
    public string ToRole { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public int RepliesFromInitiator { get; set; }
    public int VolumeFromInitiator { get; set; }
    public int RepliesFromCorrespondent { get; set; }
    public int VolumeFromCorrespondent { get; set; }
}

public sealed class CorrespondenceGraphResultPayload
{
    public List<CorrespondenceEdgeDto> Edges { get; set; } = new();
}

public sealed class PermissionRequestPayload
{
    public string ToolName { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
}

public sealed class ClarifyRequestPayload
{
    public string Question { get; set; } = string.Empty;
    public List<ClarifyOptionDto> Options { get; set; } = new();
}

/// <summary>
/// Closes an outstanding permission/clarify question on every client. The envelope carries the
/// <c>requestId</c> and the <c>chatId</c>; this payload says only why it closed, so a client can
/// distinguish "somebody answered" from "nobody did" without guessing.
/// </summary>
public sealed class AskResolvedPayload
{
    /// <summary>One of <c>answered</c>, <c>cancelled</c>, <c>timedOut</c>.</summary>
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// A debug snapshot the server produced in response to <see cref="DebugRequestPayload"/>. The shape
/// of <see cref="Entries"/>/<see cref="Text"/> depends on <see cref="Kind"/> — KV kinds fill Entries,
/// the prompt kind fills Text/Segments. Keeps debug a read-only protocol concern, available to any
/// client, not just the native debug windows.
/// </summary>
public sealed class DebugSnapshotPayload
{
    /// <summary>Traffic between perimeters, busiest first. Filled for <see cref="DebugKinds.Edges"/>.</summary>
    public List<DebugEdgeDto>? Edges { get; set; }

    public string Kind { get; set; } = string.Empty;
    public List<DebugKvEntryDto>? Entries { get; set; }
    public List<DebugSegmentDto>? Segments { get; set; }
    public string? Text { get; set; }
    /// <summary>Structured context lines for the context.last view.</summary>
    public List<ContextLineDto>? ContextLines { get; set; }
    public int ContextCount { get; set; }
    public int TotalCount { get; set; }
    public int ApproxTokens { get; set; }
    /// <summary>True when ContextLines reflect an actual captured LLM request; false when they are a
    /// freshly-computed preview because no turn has run yet in this process.</summary>
    public bool ContextIsLive { get; set; }
}

/// <summary>One row in the context debug view.</summary>
public sealed class ContextLineDto
{
    public int Index { get; set; }
    public string MsgId { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Preview { get; set; } = string.Empty;
    public string Full { get; set; } = string.Empty;
    public int ApproxTokens { get; set; }
    /// <summary>True = included in the context sent to LLM; false = exists in history but was not sent.</summary>
    public bool InContext { get; set; }
}

/// <summary>One movement and how much has gone along it.</summary>
public sealed class DebugEdgeDto
{
    public string Source { get; set; } = string.Empty;
    public string Sink { get; set; } = string.Empty;
    public string Effect { get; set; } = string.Empty;
    public int Calls { get; set; }

    /// <summary>Last tool that took this edge — what makes a surprising row explainable.</summary>
    public string LastTool { get; set; } = string.Empty;

    /// <summary>True when the movement crosses out of the project into somewhere else. Not a verdict:
    /// nothing is being refused yet. It marks the rows a person should look at first.</summary>
    public bool Outward { get; set; }
}

public sealed class DebugKvEntryDto
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;

    /// <summary>Where the value came from, as a zone name — <c>internet</c>, <c>sql:&lt;fingerprint&gt;</c>.
    /// Null when nothing was recorded. Its own column in the debug view rather than part of the
    /// value: a label mixed into the text is a label nobody scans for.</summary>
    public string? Origin { get; set; }

    /// <summary>True when this entry's origin is one nobody named — the same bit that raises the
    /// chat's flag. Carried separately so the view can mark it without re-deriving the rule.</summary>
    public bool Doubtful { get; set; }

    /// <summary>The blob's declared media type (<c>image/png</c>, …), filled only in the
    /// <see cref="DebugKinds.Blobs"/> view and only when the producer declared one. Lets the view
    /// offer a preview for pictures without shipping any bytes in the snapshot.</summary>
    public string? ContentType { get; set; }
}

/// <summary>
/// One contribution in the assembled agent context — a line of the composition manifest plus the
/// text it stands for. <see cref="Contributor"/> answers "who put this here", <see cref="Source"/>
/// answers "which of its pieces", and <see cref="ApproxTokens"/> is a local estimate for attribution
/// only (the authoritative figures come from the provider).
/// </summary>
public sealed class DebugSegmentDto
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Contributor { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    /// <summary>"prompt" (part of the system message) or "turn" (its own per-turn message).</summary>
    public string Placement { get; set; } = string.Empty;
    public int ApproxTokens { get; set; }
    /// <summary>Why this contribution is missing, when a contributor failed. Null when it is present.</summary>
    public string? Problem { get; set; }
}

public sealed class ErrorPayload
{
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }
}

// ──────────────────────────────────────────────────────────────────────────
//  Schema editor  (schema.get / schema.result)
// ──────────────────────────────────────────────────────────────────────────

/// <summary>Client → server: resolve a named schema pair (data + UI) from the registry.</summary>
public sealed class SchemaGetPayload
{
    /// <summary>Data schema name, e.g. "sql-table@1". The server also resolves the matching UI schema.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>Answer to <see cref="MessageTypes.SchemaGet"/>.</summary>
public sealed class SchemaResultPayload
{
    public string Name { get; set; } = string.Empty;
    /// <summary>Raw JSON of the data schema (JSON Schema 2020-12), or null when not found.</summary>
    public string? DataSchema { get; set; }
    /// <summary>Raw JSON of the UI schema (JSON Forms UISchema), or null when none registered.</summary>
    public string? UiSchema { get; set; }
    public string? Error { get; set; }
}

// ──────────────────────────────────────────────────────────────────────────
//  Workspace filesystem browser  (fs.browse / fs.read / fs.write)
// ──────────────────────────────────────────────────────────────────────────

/// <summary>Client → server: list children of a directory.
/// <see cref="ParentRef"/> null means workspace root.</summary>
public sealed class FsBrowsePayload
{
    public string? ParentRef { get; set; }
}

/// <summary>Client → server: read a text file by its <see cref="Ref"/> (absolute path).</summary>
public sealed class FsReadPayload
{
    public string Ref { get; set; } = string.Empty;
}

/// <summary>Client → server: autosave text back to a file.</summary>
public sealed class FsWritePayload
{
    public string Ref { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

/// <summary>One node in the workspace file tree. <see cref="Ref"/> is an opaque handle
/// (currently an absolute FS path) understood by <see cref="FsReadPayload"/> and
/// <see cref="FsWritePayload"/>. Kind is "folder" | "leaf".</summary>
public sealed class FsNodeDto
{
    public string Ref { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    /// <summary>"folder" | "leaf"</summary>
    public string Kind { get; set; } = string.Empty;
    /// <summary>Content type hint for leaves: "md", "json", "jsonl", "yaml", "sql", "cs", "txt"…</summary>
    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    /// <summary>ISO-8601 last-write timestamp, or null when unknown.</summary>
    public string? Modified { get; set; }
}

/// <summary>Answer to <see cref="MessageTypes.FsBrowse"/>.</summary>
public sealed class FsBrowseResultPayload
{
    public List<FsNodeDto> Nodes { get; set; } = new();
}

/// <summary>Answer to <see cref="MessageTypes.FsRead"/>.</summary>
public sealed class FsReadResultPayload
{
    public string Ref { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public string? Error { get; set; }
}

/// <summary>Answer to <see cref="MessageTypes.FsWrite"/>.</summary>
public sealed class FsWriteResultPayload
{
    public string Ref { get; set; } = string.Empty;
    public bool Ok { get; set; }
    public string? Error { get; set; }
}

// ── Live SSH terminal (phase B) ──────────────────────────────────────────────
// A raw xterm terminal bridged to an SSH pty. terminalId scopes every message to one terminal so a
// connection can hold several. Payloads never carry credentials — the host is a configured name; the
// password is resolved server-side from the secret store, exactly as for the SSH tools.

/// <summary><see cref="MessageTypes.TerminalOpen"/> — open a terminal to a configured host.</summary>
public sealed class TerminalOpenPayload
{
    public string TerminalId { get; set; } = string.Empty;
    /// <summary>Configured host name; null uses the SSH plugin's default_host.</summary>
    public string? Host { get; set; }
    /// <summary>Existing session id (host#N) to ATTACH to instead of opening a new session —
    /// the "watch the agent's session / reattach" path. Wins over <see cref="Host"/>.</summary>
    public string? Session { get; set; }
    public int Cols { get; set; } = 120;
    public int Rows { get; set; } = 30;
}

/// <summary><see cref="MessageTypes.TerminalInput"/> — raw human keystrokes into the pty.</summary>
public sealed class TerminalInputPayload
{
    public string TerminalId { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.TerminalResize"/> — terminal geometry changed.</summary>
public sealed class TerminalResizePayload
{
    public string TerminalId { get; set; } = string.Empty;
    public int Cols { get; set; }
    public int Rows { get; set; }
}

/// <summary><see cref="MessageTypes.TerminalClose"/> — close one terminal.</summary>
public sealed class TerminalClosePayload
{
    public string TerminalId { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.TerminalOpened"/> — the terminal is live.</summary>
public sealed class TerminalOpenedPayload
{
    public string TerminalId { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    /// <summary>The live session this terminal is a view of (host#N) — shown in the tab title.</summary>
    public string SessionId { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.TerminalData"/> — a chunk of raw pty output (ANSI included).</summary>
public sealed class TerminalDataPayload
{
    public string TerminalId { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.TerminalClosed"/> — the terminal ended.</summary>
public sealed class TerminalClosedPayload
{
    public string TerminalId { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

/// <summary><see cref="MessageTypes.SshSessionsResult"/> — the SSH picker's snapshot: configured
/// hosts, the agent's live shell sessions (host names), and this connection's open terminals.
/// Names only — never credentials.</summary>
public sealed class SshSessionsResultPayload
{
    public List<SshHostDto> Hosts { get; set; } = [];
    /// <summary>Every live session in the project's hub — agent-opened and human-opened alike.</summary>
    public List<SshSessionDto> Sessions { get; set; } = [];
    /// <summary>Terminals this client connection has open (views over sessions).</summary>
    public List<SshTerminalDto> Terminals { get; set; } = [];
}

public sealed class SshSessionDto
{
    /// <summary>Addressable id, host#N.</summary>
    public string Id { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    /// <summary>"agent" or "human".</summary>
    public string OpenedBy { get; set; } = string.Empty;
    /// <summary>How many terminals are currently attached.</summary>
    public int Viewers { get; set; }
}

/// <summary><see cref="MessageTypes.SshSessionClose"/> — end a live session for everyone.</summary>
public sealed class SshSessionClosePayload
{
    public string SessionId { get; set; } = string.Empty;
}

public sealed class SshHostDto
{
    public string Name { get; set; } = string.Empty;
    public string? Host { get; set; }
    public int Port { get; set; } = 22;
    public bool IsDefault { get; set; }
    public string? Description { get; set; }
}

public sealed class SshTerminalDto
{
    public string TerminalId { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
}

public sealed class PluginPanelOpenPayload
{
    public string PanelId { get; set; } = string.Empty;
    public string PanelType { get; set; } = string.Empty;
    public Dictionary<string, string?> Parameters { get; set; } = [];
}

public sealed class PluginPanelInputPayload
{
    public string PanelId { get; set; } = string.Empty;
    public string InputType { get; set; } = string.Empty;
    public JsonElement Data { get; set; }
}

public sealed class PluginPanelClosePayload
{
    public string PanelId { get; set; } = string.Empty;
}

public sealed class PluginPanelOpenedPayload
{
    public string PanelId { get; set; } = string.Empty;
}

public sealed class PluginPanelEventPayload
{
    public string PanelId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public object? Data { get; set; }
}

// ── Spawned sub-agent runs ────────────────────────────────────────────────────
/// <summary>Asks for one finished spawned run by id (<see cref="MessageTypes.SubagentGet"/>). The id
/// is the same one that rode every progress tick of the run — a client that watched the run has it
/// already, it never needs to be looked up.</summary>
public sealed class SubagentGetPayload
{
    public string RunId { get; set; } = string.Empty;
}

/// <summary>The transcript of one finished spawned run — answer to <see cref="MessageTypes.SubagentGet"/>.
/// <see cref="Messages"/> reuses <see cref="ChatMessageDto"/> rather than a run-specific shape: a
/// spawned run's conversation is a conversation, and a client that can already render one chat can
/// render this without new code.</summary>
public sealed class SubagentResultPayload
{
    /// <summary>False when the id is unknown — fallen out of the log's ring, or never existed. A
    /// normal answer, not an error: every other field is left at its default in that case.</summary>
    public bool Found { get; set; }

    public string RunId { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? SkillId { get; set; }
    public string Mode { get; set; } = string.Empty;

    /// <summary>ISO-8601 ("O" format).</summary>
    public string StartedAt { get; set; } = string.Empty;
    /// <summary>ISO-8601 ("O" format).</summary>
    public string FinishedAt { get; set; } = string.Empty;

    /// <summary>"completed" | "failed" | "cancelled".</summary>
    public string Outcome { get; set; } = string.Empty;
    public string? Error { get; set; }
    public string Result { get; set; } = string.Empty;
    public List<ChatMessageDto> Messages { get; set; } = new();
}

// ── Secret store ─────────────────────────────────────────────────────────────
/// <summary><see cref="MessageTypes.SecretSet"/> — store fields of an entry (merged over existing
/// fields; an entry is a named record like user+password or a lone token). Field values travel
/// browser→server only; never echoed back or logged.</summary>
public sealed class SecretSetPayload
{
    public string Key { get; set; } = string.Empty;
    /// <summary>Field name → value. E.g. { "user": "koe", "password": "…" }.</summary>
    public Dictionary<string, string> Fields { get; set; } = [];
    /// <summary>"user", "project" or "shared". <b>Required — there is no default.</b> The client must
    /// state where the secret goes; the server never picks for it, because a store that guesses
    /// eventually writes somewhere the user did not mean and reads back somebody else's value.</summary>
    public string Scope { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.SecretDelete"/> — remove a whole entry, or one field of it when
/// <see cref="Field"/> is set (deleting the last field removes the entry).</summary>
public sealed class SecretDeletePayload
{
    public string Key { get; set; } = string.Empty;
    public string? Field { get; set; }
    /// <summary>"user", "project" or "shared". Required — see <see cref="SecretSetPayload.Scope"/>.</summary>
    public string Scope { get; set; } = string.Empty;
}

/// <summary>One entry in a listing: key + field NAMES, never values. <see cref="Scope"/> travels
/// with every entry so a picker can show WHERE each credential lives instead of leaving the user to
/// guess between two identically named ones.</summary>
public sealed class SecretEntryDto
{
    public string Key { get; set; } = string.Empty;
    public List<string> Fields { get; set; } = [];
    /// <summary>"user", "project" or "shared".</summary>
    public string Scope { get; set; } = string.Empty;
    /// <summary>Full reference to paste into config: <c>secret:&lt;scope&gt;:&lt;key&gt;</c>.</summary>
    public string Reference { get; set; } = string.Empty;
    /// <summary>True when this caller may overwrite or delete the entry (shared scope + ACL).</summary>
    public bool CanManage { get; set; } = true;
}

/// <summary><see cref="MessageTypes.SecretResult"/> — entries per scope (keys + field names, NEVER
/// values). <see cref="ProjectOpen"/> is false when no project is open (project-scope edits are then
/// disabled in the UI). Shared entries the caller may not even see are filtered out server-side.</summary>
public sealed class SecretListResultPayload
{
    public List<SecretEntryDto> User { get; set; } = [];
    public List<SecretEntryDto> Project { get; set; } = [];
    public List<SecretEntryDto> Shared { get; set; } = [];
    public bool ProjectOpen { get; set; }
    public string? Error { get; set; }
}

/// <summary><see cref="MessageTypes.AttachmentsList"/> — lists attachments for chat and/or project scope.</summary>
public sealed class AttachmentsListPayload
{
    public string? ChatId { get; set; }
    /// <summary><c>"chat"</c>, <c>"project"</c>, or <c>"all"</c> (default).</summary>
    public string? Scope { get; set; }
}

/// <summary><see cref="MessageTypes.AttachmentsPut"/> — uploads a file into chat or project attachment storage.</summary>
public sealed class AttachmentsPutPayload
{
    public string? ChatId { get; set; }
    /// <summary><c>"chat"</c> or <c>"project"</c>.</summary>
    public string Scope { get; set; } = "chat";
    public string Name { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public string ContentBase64 { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.AttachmentsDelete"/> — removes a file from chat or project attachment storage.</summary>
public sealed class AttachmentsDeletePayload
{
    public string? ChatId { get; set; }
    /// <summary><c>"chat"</c> or <c>"project"</c>.</summary>
    public string Scope { get; set; } = "chat";
    public string File { get; set; } = string.Empty;
}

/// <summary>One stored attachment returned by <see cref="MessageTypes.AttachmentsResult"/>.</summary>
public sealed class AttachmentItemDto
{
    /// <summary><c>"chat"</c> or <c>"project"</c>.</summary>
    public string Scope { get; set; } = string.Empty;
    public string? ChatId { get; set; }
    public string File { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Uri { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public string Url { get; set; } = string.Empty;
}

/// <summary><see cref="MessageTypes.AttachmentsResult"/> — current attachments after list/put/delete.</summary>
public sealed class AttachmentsResultPayload
{
    public List<AttachmentItemDto> Chat { get; set; } = [];
    public List<AttachmentItemDto> Project { get; set; } = [];
    public string? Error { get; set; }
}
