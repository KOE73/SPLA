using System.Collections.Generic;
using SPLA.Domain.Llm;

namespace SPLA.Domain.Models;

public enum ContextRetention
{
    Persistent,
    UntilSuperseded,
    UntilResolved,
    NextStepOnly,
    Never
}

public class ChatMessage
{
    /// <summary>
    /// Stable human-readable identity for this message. Assigned by <see cref="Conversation.Add"/>;
    /// format: role-prefix + sequential number, e.g. U-1, A-2, T-3, S-4.
    /// Stable across message deletions — used as checkpoint/mark anchors.
    /// </summary>
    public string MsgId { get; set; } = string.Empty;

    /// <summary>
    /// Optional named rollback mark attached to this message. Set by the mark_set tool.
    /// At most one mark per message; searching for a mark name walks <see cref="Conversation.Messages"/>.
    /// </summary>
    public string? Mark { get; set; }

    /// <summary>
    /// True for invisible position-anchor messages inserted by checkpoint_save / mark_set.
    /// Labels are never sent to the LLM (filtered by ContextAssembler) and never persisted.
    /// They carry MsgId like L-1, L-2 and optionally a Mark name and resume text in Content.
    /// </summary>
    public bool IsLabel { get; set; }

    /// <summary>UTC creation time. Preserved across save/load so clients can show message age;
    /// defaults to "now" for messages created this session.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ChatRole Role { get; set; }
    public string? Content { get; set; } = string.Empty;

    /// <summary>
    /// Optional attached images for a user message, each a data URL (data:image/...;base64,...) with
    /// the name it is known by. When present, an OpenAI-compatible vision client emits the message
    /// content as a parts array (each image's name, then the image, then the text) instead of a plain
    /// string. Null/empty for normal text messages.
    /// </summary>
    public List<ImageAttachment>? Images { get; set; }

    /// <summary>
    /// Optional arbitrary files attached to a user message (CSV, XML, RDL, DOCX, binaries, etc.).
    /// Each attachment always lives under <c>attachment://chat/&lt;chatId&gt;/...</c>; inline ones
    /// also carry <see cref="FileAttachment.InlineText"/> so the model receives their content directly.
    /// Null/empty for messages with no attached files.
    /// </summary>
    public List<FileAttachment>? Files { get; set; }

    /// <summary>
    /// Separate chain-of-thought / reasoning text emitted by reasoning models
    /// (OpenAI <c>reasoning_content</c> field, or stripped from inline &lt;think&gt; tags).
    /// Null/empty when the model did not reason or reasoning was not exposed.
    /// </summary>
    public string? Reasoning { get; set; }

    // For when the assistant wants to call tools
    public List<ToolCall>? ToolCalls { get; set; }
    
    // For when we send tool results back to the assistant (Role = Tool)
    public string? ToolCallId { get; set; }

    /// <summary>
    /// Tokens the provider reported for the request (prompt) and the answer (completion).
    /// <c>null</c> means the provider does not expose usage — UI must treat absence as "unknown"
    /// and render nothing rather than a misleading 0. See <see cref="ITokenUsageReporter"/>.
    /// </summary>
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }

    public ContextRetention RetentionPolicy { get; set; } = ContextRetention.Persistent;
    public string? ReplacementKey { get; set; }

    /// <summary>
    /// True for a message a call asked to keep for the rest of the chat — today, a reference picture
    /// read with <see cref="ImageKeep.Pinned"/>. <see cref="RetentionPolicy"/> alone cannot express
    /// this: compaction hides whatever falls in its prefix by fact of position, not by policy, so a
    /// <see cref="ContextRetention.Persistent"/> reference would die on the first <c>/compact</c>.
    /// Compaction skips a pinned message the way it skips a scope marker — the point of pinning being
    /// that the picture behaves like part of the prompt rather than like a result that scrolled past.
    /// False for every ordinary message.
    /// </summary>
    public bool Pinned { get; set; }

    /// <summary>
    /// The correspondent's role, for a message that arrived across a correspondence
    /// (<see cref="SPLA.Runtime.ChatRuntime.SendReply"/>, <c>InboxItemKind.Peer</c>) — display metadata
    /// only, never sent to the provider (see <c>ConversationOrchestrator</c>, which builds the wire
    /// call from <see cref="Role"/>/<see cref="Content"/> alone) and never read by anything the model
    /// sees. Null for every ordinary message, which is the overwhelming majority.
    /// <para>
    /// This is what lets the client render a reply as speech ("← from the architect") instead of an
    /// indistinguishable human message, without changing the wire format of the reply itself
    /// (<c>docs/adr/ADR_20260827-2_core_roles.md</c> §2.5): the message the provider sees is still a
    /// plain <see cref="ChatRole.User"/> turn, exactly as before this field existed.
    /// </para>
    /// </summary>
    public string? PeerFrom { get; set; }

    /// <summary>
    /// True for messages that are shown to the user but must never be sent to the model
    /// (status notices, guard warnings, command echoes, error bubbles). This is the domain
    /// replacement for the old UI-level <c>is SystemMessageViewModel</c> check: whether a
    /// message reaches the model is decided here, on the message itself, not by its render type.
    /// </summary>
    public bool IsEphemeral { get; set; }

    /// <summary>
    /// Generations the repetition guard threw away BEFORE this message was produced — the model saw
    /// none of them; only the generation that finally succeeded became <see cref="Content"/>/
    /// <see cref="Reasoning"/> here. They hang off the message that succeeded them rather than
    /// becoming messages of their own on purpose: giving each abandoned attempt its own
    /// <see cref="ChatRole.Assistant"/> entry would let a throwaway generation consume a <see cref="MsgId"/>
    /// and sit inside rewind/fork's message-list walk as if it were something a person could return to.
    /// As a list on the message that actually happened, neither problem exists and nothing downstream
    /// needs to know to skip them.
    /// <para>
    /// Never sent to the model — not even indirectly: when every attempt in a call loops, the message
    /// this list rides on is added with empty <see cref="Content"/> for exactly that reason (see the
    /// orchestrator's degenerate-turn handling), and context assembly already drops an empty-content,
    /// no-tool-calls message — see <c>ContextAssembler.ShouldSend</c> and <see cref="Conversation.ShouldPersist"/>.
    /// </para>
    /// </summary>
    public List<GenerationAttempt>? Attempts { get; set; }

    /// <summary>
    /// Set on a marker message recording that project rules for this folder (and its ancestors up
    /// to the project root) have been loaded into the prompt — see
    /// <c>docs/adr/ADR_20260911-2_agent_agents-md-scopes.md</c> §2.5 and
    /// <c>AgentsScopeStage</c>/<c>ScopedAgentsContributor</c>. Path from the project root, forward
    /// slashes, no leading or trailing slash, never empty (the root is not a scope — it is covered
    /// by <c>RootAgents</c>/<c>ProjectAgentsContributor</c> unconditionally).
    /// <para>
    /// Never sent to the model (<see cref="SPLA.Domain.Context.ContextAssembler.ShouldSend"/> treats
    /// a marker like a label) but, unlike a label, always persisted regardless of
    /// <c>saveToolCalls</c> — see <see cref="Conversation.ShouldPersist"/> — since it is the only
    /// record of which scopes a session has already seen rules for.
    /// </para>
    /// </summary>
    public string? ScopeMarker { get; set; }

    /// <summary>
    /// True for the working-summary record <c>ChatRuntime.CompactAsync</c> inserts before the kept
    /// tail — see <c>docs/adr/ADR_20260911-3_agent_compaction.md</c> §2.2. <see cref="Role"/> stays
    /// <see cref="ChatRole.User"/> (template compatibility, <see cref="Conversation.ShouldPersist"/>);
    /// this flag is what lets a client render it as a "compacted context" plate instead of an ordinary
    /// human bubble, and what lets <see cref="Conversation.TruncateTo(int)"/> recognise a rollback that
    /// crosses a compaction boundary. <see cref="MsgId"/> carries the <c>C-</c> prefix reserved for
    /// this kind of record. False for every ordinary message.
    /// </summary>
    public bool CompactSummary { get; set; }

    /// <summary>
    /// Set on a message that compaction hid from the model: the <see cref="MsgId"/> of the summary
    /// record that replaced it (ADR_20260911-3 §2.1/§2.5). Rides alongside
    /// <see cref="RetentionPolicy"/> = <see cref="ContextRetention.Never"/> rather than replacing it,
    /// because <see cref="Conversation.TruncateTo(int)"/> needs to find every message a given summary
    /// covers when a rollback removes that summary, to hand <see cref="RetentionPolicy"/> back to
    /// <see cref="ContextRetention.Persistent"/> and clear this field on all of them — the point being
    /// that undoing a compaction restores exactly the state before it, not merely "un-hides everything
    /// forever". Null for every message never touched by a compaction, and for a scope marker or label
    /// (ADR §2.3: compaction skips both on purpose — they are never sent to the model in the first
    /// place and have nothing to be hidden from).
    /// </summary>
    public string? CompactedBy { get; set; }
}
