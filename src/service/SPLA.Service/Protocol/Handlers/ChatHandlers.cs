using SPLA.Domain.Models;
using SPLA.Domain.Tools;
using SPLA.MCP.Core.ToolSets;
using SPLA.Runtime;
using SPLA.Service.Contracts;

namespace SPLA.Service;

/// <summary>Chat lifecycle for a project: list/new/rename/delete, open/watch, send a turn, and per-chat
/// settings. Chat-list mutations broadcast to the whole project so every window stays in sync.</summary>
internal sealed class ChatHandlers : IMessageHandler
{
    public IEnumerable<string> HandledTypes =>
    [
        MessageTypes.ChatList, MessageTypes.ChatNew, MessageTypes.ChatRename, MessageTypes.ChatDelete,
        MessageTypes.ChatArchive, MessageTypes.ChatUnarchive, MessageTypes.ChatArchivedList,
        MessageTypes.ChatOpen, MessageTypes.ChatRead, MessageTypes.ChatWatch, MessageTypes.ChatUnwatch,
        MessageTypes.ChatSend, MessageTypes.ChatSettings, MessageTypes.ChatReasoningGet,
        MessageTypes.ChatRewind, MessageTypes.ChatFork, MessageTypes.ChatCompact,
        MessageTypes.ChatSkillActivate, MessageTypes.ChatSkillDeactivate,
        MessageTypes.ChatToolSetDeactivate, MessageTypes.ChatDoubtClear,
        MessageTypes.TaskList, MessageTypes.TaskState, MessageTypes.TaskCancel,
        MessageTypes.CorrespondenceGraphGet,
    ];

    public Task HandleAsync(RequestContext ctx) => ctx.Env.Type switch
    {
        MessageTypes.ChatList     => List(ctx),
        MessageTypes.ChatNew      => New(ctx),
        MessageTypes.ChatRename   => Rename(ctx),
        MessageTypes.ChatDelete   => Delete(ctx),
        MessageTypes.ChatArchive  => Archive(ctx),
        MessageTypes.ChatUnarchive => Unarchive(ctx),
        MessageTypes.ChatArchivedList => ListArchived(ctx),
        MessageTypes.ChatOpen     => Open(ctx),
        MessageTypes.ChatRead     => Read(ctx),
        MessageTypes.ChatWatch    => Watch(ctx),
        MessageTypes.ChatUnwatch  => Unwatch(ctx),
        MessageTypes.ChatSend     => Send(ctx),
        MessageTypes.ChatSettings => Settings(ctx),
        MessageTypes.ChatReasoningGet => ReasoningGet(ctx),
        MessageTypes.ChatRewind   => Rewind(ctx),
        MessageTypes.ChatFork     => Fork(ctx),
        MessageTypes.ChatCompact  => Compact(ctx),
        MessageTypes.ChatSkillActivate => SkillActivate(ctx),
        MessageTypes.ChatSkillDeactivate => SkillDeactivate(ctx),
        MessageTypes.ChatToolSetDeactivate => ToolSetDeactivate(ctx),
        MessageTypes.ChatDoubtClear => DoubtClear(ctx),
        MessageTypes.TaskList  => TaskList(ctx),
        MessageTypes.TaskState => TaskState(ctx),
        MessageTypes.TaskCancel => TaskCancel(ctx),
        MessageTypes.CorrespondenceGraphGet => CorrespondenceGraphGet(ctx),
        _ => Task.CompletedTask
    };

    private static Task List(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        return ctx.Reply(MessageTypes.ChatListResult, new ChatListResultPayload { Chats = entry.Chats.List() });
    }

    private static Task CorrespondenceGraphGet(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        return ctx.Reply(MessageTypes.CorrespondenceGraphResult,
            new CorrespondenceGraphResultPayload { Edges = entry.Chats.CorrespondenceGraph() });
    }

    private static async Task New(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatNewPayload>() ?? new ChatNewPayload();

        string? role = null;
        if (!string.IsNullOrWhiteSpace(p.Role))
        {
            var available = entry.Runtime.Settings.Manifest?.Roles
                ?.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList()
                ?? [];
            role = available.FirstOrDefault(n => string.Equals(n, p.Role, StringComparison.OrdinalIgnoreCase));
            if (role == null)
            {
                var list = available.Count > 0 ? string.Join(", ", available) : "(none)";
                await ctx.Send(MessageTypes.Error, new ErrorPayload
                {
                    Message = $"Unknown role: {p.Role}. Available roles: {list}"
                });
                return;
            }
        }

        var chat = entry.Chats.CreateNew(p.Title, role: role, origin: p.Origin);
        await ctx.Session.SendOpenedAsync(chat);
        await BroadcastChatList(ctx, projectId, entry.Chats);
    }

    private static async Task Rename(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatRenamePayload>();
        if (p != null) { entry.Chats.Rename(p.ChatId, p.Title); await BroadcastChatList(ctx, projectId, entry.Chats); }
    }

    private static async Task Delete(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatDeletePayload>();
        if (p != null)
        {
            entry.Chats.Delete(p.ChatId);
            ctx.Session.MarkChatClosed(p.ChatId);   // nothing left to watch
            // The deleted chat may have been active or archived — broadcast both lists rather than
            // asking the caller which one it came from.
            await BroadcastChatList(ctx, projectId, entry.Chats);
            await BroadcastArchivedList(ctx, projectId, entry.Chats);
        }
    }

    private static async Task Archive(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatArchivePayload>();
        if (p != null)
        {
            entry.Chats.Archive(p.ChatId);
            ctx.Session.MarkChatClosed(p.ChatId);   // archived chats have no runtime to watch
            await BroadcastChatList(ctx, projectId, entry.Chats);
            await BroadcastArchivedList(ctx, projectId, entry.Chats);
        }
    }

    private static async Task Unarchive(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatArchivePayload>();
        if (p != null)
        {
            entry.Chats.Unarchive(p.ChatId);
            await BroadcastChatList(ctx, projectId, entry.Chats);
            await BroadcastArchivedList(ctx, projectId, entry.Chats);
        }
    }

    private static Task ListArchived(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        return ctx.Reply(MessageTypes.ChatArchivedListResult,
            new ChatArchivedListResultPayload { Chats = entry.Chats.ListArchived() });
    }

    private static async Task Open(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatOpenPayload>();

        // A spawned session whose run is still going never reaches GetOrOpen (see its own comment) —
        // check first and attach to the live feed instead of falling into "chat not found"
        // (ADR_20260910-2 §4.8, wave 2).
        var spawned = p != null ? entry.Chats.PeekSpawned(p.ChatId) : null;
        if (spawned != null)
        {
            await ctx.Session.SendOpenedSpawnedAsync(spawned);
            return;
        }

        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null)
        {
            // GetOrOpen refuses archived chats on purpose (KNOWN_ISSUES.md, resolved 2026-09-03) — say
            // so rather than "not found", which would be true of a missing id but not of this one.
            var archived = p != null && entry.Chats.Locate(p.ChatId) == SPLA.Domain.Settings.ChatLocation.Archived;
            var message = archived ? $"Chat is archived: {p!.ChatId}" : $"Chat not found: {p?.ChatId}";
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = message });
            return;
        }
        await ctx.Session.SendOpenedAsync(chat);
    }

    /// <summary>Hands back an archived chat's history to look at. Never creates a runtime, and
    /// deliberately never calls <c>MarkChatOpen</c>: a watch subscribes this connection to turn
    /// events, and an archived chat has no runtime that could ever produce one — registering it would
    /// leave the id stuck in the connection's watch set until the client thought to unwatch something
    /// it never watched.</summary>
    private static async Task Read(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatOpenPayload>();
        var session = p != null ? entry.Chats.ReadArchived(p.ChatId) : null;
        if (session == null)
        {
            // Symmetric with Open's own distinction: say which of the two things went wrong, because
            // "an active chat, open it properly" and "no such chat" call for different behaviour from
            // the client, and one message for both taught it nothing.
            var active = p != null && entry.Chats.Locate(p.ChatId) == SPLA.Domain.Settings.ChatLocation.Active;
            var message = active
                ? $"Chat is active, not archived — open it instead of reading it: {p!.ChatId}"
                : $"Chat not found: {p?.ChatId}";
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = message });
            return;
        }

        await ctx.Reply(MessageTypes.ChatReadResult, new ChatReadResultPayload
        {
            ChatId = session.Id,
            Title = session.Title,
            Messages = session.SnapshotMessages()
        });
    }

    private static Task Watch(RequestContext ctx)
    {
        // Registers this connection as a watcher of both the chat (for turn events) and the project
        // (for settings/usage broadcasts) without the side effects of ChatOpen (no chat.opened echo).
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatOpenPayload>();
        if (string.IsNullOrEmpty(p?.ChatId)) return Task.CompletedTask;

        // Wave 1 (ADR_20260910-2 §4.4): mark the watch through the chat's own feed gate when a live
        // runtime exists, same atomicity ChatOpen's snapshot relies on — a tear-off window must not
        // miss (or double-see) an event straddling the moment it starts watching either. An archived
        // or not-yet-open chat has no runtime to be atomic with; marking it directly is what this
        // already did.
        var spawned = entry.Chats.PeekSpawned(p.ChatId);
        if (spawned != null)
        {
            spawned.SnapshotForOpen(() => ctx.Session.MarkChatOpen(p.ChatId));
            return Task.CompletedTask;
        }

        var chat = entry.Chats.GetOrOpen(p.ChatId);
        if (chat != null) chat.SnapshotForOpen(() => ctx.Session.MarkChatOpen(p.ChatId));
        else ctx.Session.MarkChatOpen(p.ChatId);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stops sending this chat's turn events to this connection.
    ///
    /// <para>Deliberately explicit rather than implied by opening another chat: a chat whose turn is
    /// still running keeps streaming into the client's background session for that chat, which is the
    /// entire point of being able to switch away mid-answer. The client is the only side that knows
    /// when it has stopped keeping that session — so the client says so, here.</para>
    /// </summary>
    private static Task Unwatch(RequestContext ctx)
    {
        var p = ctx.Payload<ChatOpenPayload>();
        if (!string.IsNullOrEmpty(p?.ChatId)) ctx.Session.MarkChatClosed(p.ChatId);
        return Task.CompletedTask;
    }

    private static async Task Send(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatSendPayload>();
        if (p == null) return;

        // A spawned session belongs to whoever gave the errand while its one run is still going — a
        // second writer here is exactly the race one pump per chat exists to prevent (ADR §2.2). Once
        // the run has finished (Spawn.Outcome is set — and by then GetOrOpen serves it normally, see
        // below) the session is a chat like any other. Checked via PeekSpawned rather than reading
        // GetOrOpen's ChatRuntime, because a live spawned id never reaches GetOrOpen at all any more
        // (wave 2 — it would otherwise load the still-empty file).
        //
        // PLAN_20260903 stage 2 asked whether the client's read-only sub-agent window is a facade over
        // a real rule or merely a convention this one client keeps. It is a real rule, and this is it:
        // the refusal lives here, so a CLI or a third-party client that knows nothing about sub-agents
        // is refused on the same terms. What is deliberately NOT enforced is the window after the run
        // ends — a finished spawned session is an ordinary chat, and the client hides its composer as
        // a matter of taste (a sub-agent's window is for reading), not because writing would be wrong.
        if (entry.Chats.PeekSpawned(p.ChatId) != null)
        {
            await ctx.Send(MessageTypes.Error, new ErrorPayload
            {
                Message = "This session was spawned and its run is still in progress — it cannot take a message yet."
            });
            return;
        }

        var chat = entry.Chats.GetOrOpen(p.ChatId);
        if (chat == null) { await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = $"Chat not found: {p.ChatId}" }); return; }

        // The sender must watch this chat, otherwise the turn's stream (which fans out to watchers
        // only) would never reach the very client that started it.
        ctx.Session.MarkChatOpen(p.ChatId);

        // PLAN_20260825 wave D: a human message is queued like anything else the chat did not ask for at
        // the moment it asked — the pump (wave B) wakes for it immediately and unconditionally, whether the
        // chat was idle (starts a turn right away) or a turn was already running (the running turn's own
        // drain picks it up on its next loop iteration, or the pump starts the next turn the instant this
        // one's gate frees up). No more direct StartTurn call — that made "who begins a turn" a fact only a
        // live connection could produce, which is exactly the coupling this wave removes.
        List<SPLA.Domain.Models.FileAttachment>? liveFiles = null;
        List<SPLA.Domain.Models.ChatSessionFile>? storedFiles = null;
        if (p.Files is { Count: > 0 })
        {
            var incoming = new List<SPLA.Runtime.IncomingFileAttachment>(p.Files.Count);
            foreach (var f in p.Files)
            {
                if (string.IsNullOrWhiteSpace(f.Name)) continue;
                byte[] bytes;
                try
                {
                    bytes = string.IsNullOrEmpty(f.ContentBase64) ? [] : Convert.FromBase64String(f.ContentBase64);
                }
                catch (FormatException)
                {
                    await ctx.Send(MessageTypes.Error, new ErrorPayload
                    {
                        Message = $"Invalid base64 payload for attachment '{f.Name}'."
                    });
                    return;
                }
                var mode = string.Equals(f.Mode, "inline", StringComparison.OrdinalIgnoreCase)
                    ? SPLA.Domain.Models.FileAttachmentMode.Inline
                    : SPLA.Domain.Models.FileAttachmentMode.Reference;
                incoming.Add(new SPLA.Runtime.IncomingFileAttachment(f.Name, bytes, f.ContentType, mode));
            }
            if (incoming.Count > 0)
                (liveFiles, storedFiles) = chat.StoreIncomingFiles(incoming);
        }

        chat.NoteHumanMessage();
        var userMsg = new ChatMessage
        {
            Role = ChatRole.User,
            Content = p.Text ?? string.Empty,
            Images = p.Images is { Count: > 0 }
                ? p.Images.Select(i => new ImageAttachment(i.Url, i.Label)).ToList()
                : null,
            Files = liveFiles is { Count: > 0 } ? liveFiles : null
        };
        if (storedFiles is { Count: > 0 })
            chat.BindAttachedFiles(userMsg, storedFiles);
        chat.Inbox.Enqueue(userMsg, InboxItemKind.Human);
    }

    private static async Task Settings(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatSettingsPayload>();
        if (p == null) return;
        var chat = entry.Chats.GetOrOpen(p.ChatId);
        if (chat == null) return;
        chat.ApplySettings(p.Mode, p.ModelId, p.Temperature, p.Reasoning);
        await ctx.Session.SendOpenedAsync(chat);   // echo back the applied settings
    }

    /// <summary>
    /// Answers what this chat's model can do with its reasoning channel. Best-effort by construction:
    /// a provider that is down, or one that describes nothing, yields an unknown capability rather
    /// than an error — the status bar then says the lever is unavailable, which is the truth.
    /// </summary>
    private static async Task ReasoningGet(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatReasoningRequest>();
        if (p == null) return;
        var chat = entry.Chats.GetOrOpen(p.ChatId);
        if (chat == null) return;

        var caps = await chat.GetReasoningAsync(ctx.HostStopping);
        await ctx.Reply(MessageTypes.ChatReasoningResult, new ChatReasoningResult
        {
            ChatId = p.ChatId,
            ModelId = chat.ModelId,
            Reasoning = ProtocolMapper.ToDto(caps)
        });
    }

    private static async Task Rewind(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatRewindPayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null || p == null) return;
        if (!chat.Rewind(p.MsgId, p.Before))
        {
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = "Rewind failed — message not found or a turn is running." });
            return;
        }
        await ctx.Session.SendOpenedAsync(chat);   // re-render the truncated log
    }

    private static async Task Compact(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatCompactPayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null || p == null) return;

        var result = await chat.CompactAsync(ctx.HostStopping);
        if (!result.Compacted)
        {
            var message = result.Refusal switch
            {
                ChatRuntime.CompactRefusal.Busy => "Compact failed — a turn is running.",
                ChatRuntime.CompactRefusal.NothingToCompact => "Nothing to compact yet.",
                _ => $"Compact failed — {result.Error ?? "the model call did not produce a summary"}."
            };
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = message });
            return;
        }
        await ctx.Session.SendOpenedAsync(chat);   // re-render with the fresh summary and dimmed prefix
    }

    private static async Task Fork(RequestContext ctx)
    {
        var (entry, projectId) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatForkPayload>();
        var fork = p != null ? entry.Chats.Fork(p.ChatId, p.MsgId) : null;
        if (fork == null)
        {
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = "Fork failed — chat not found or a turn is running." });
            return;
        }
        await ctx.Session.SendOpenedAsync(fork);   // switches this client to the fork
        await BroadcastChatList(ctx, projectId, entry.Chats);
    }

    /// <summary>
    /// Hands a skill to the chat because a person picked it — the loan desk, and the cheapest of the
    /// three ways the ADR names of taking a book out.
    ///
    /// <para>The catalog costs nothing here: it is suppressed while a skill is active, so a chat with
    /// a handed-out skill carries no index at all. That closes the "weak model, small context" case
    /// outright, and it sidesteps the failure the stage-4 runs found — nothing has to be chosen by
    /// the model, so no competing tool can distract it from choosing.</para>
    /// </summary>
    private static async Task SkillActivate(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatSkillActivatePayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null || p == null) return;

        // Refusals are reported, not swallowed: the user picked this from a list, so "nothing
        // happened" would be indistinguishable from a lost message.
        if (chat.ActivateSkill(p.SkillId) is { } reason)
        {
            await ctx.Send(MessageTypes.Error, new ErrorPayload { Message = $"Cannot use skill: {reason}" });
            return;
        }

        await ctx.Session.Hub.BroadcastToWatchersAsync(chat.ChatId, MessageTypes.ChatSkillState,
            new ChatSkillStatePayload { ChatId = chat.ChatId, ActiveSkillId = chat.ActiveSkillId });
    }

    /// <summary>
    /// Ends the chat's skill on the user's say-so.
    ///
    /// <para>Exists because <c>skill_deactivate</c> is the model's decision, and a model that never
    /// makes it leaves the chat unable to recover on its own: the skills index is suppressed while a
    /// skill is active, so it cannot be pointed at another one, and <c>skill_activate</c> refuses a
    /// second. The CLI's <c>/skills unload</c> only reaches chats inside that one process — this is
    /// the same exit for every window on the service.</para>
    /// </summary>
    private static async Task SkillDeactivate(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatSkillDeactivatePayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null) return;

        chat.DeactivateSkill();

        // To watchers, not just the requester: two windows on one chat must not disagree about
        // whether a skill is running.
        await ctx.Session.Hub.BroadcastToWatchersAsync(chat.ChatId, MessageTypes.ChatSkillState,
            new ChatSkillStatePayload { ChatId = chat.ChatId, ActiveSkillId = chat.ActiveSkillId });
    }

    /// <summary>
    /// Clears the chat's doubt flag on the person's say-so.
    ///
    /// <para>Only a person can: the model has no tool for this, and it must not get one, because a
    /// mark that whatever it guards against can remove guards nothing. Clearing does not un-send
    /// anything that already left — it only affects what gets asked from here on, which is what
    /// bounds the cost of clearing it wrongly.</para>
    /// </summary>
    private static async Task DoubtClear(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatDoubtClearPayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null) return;

        chat.Doubt.Clear();

        // Persisted immediately, not at the next turn: a person who cleared the flag and closed the
        // window would otherwise find it back, and a decision that does not stick is not one.
        chat.Save();

        await ctx.Session.Hub.BroadcastToWatchersAsync(chat.ChatId, MessageTypes.ChatDoubtState,
            new ChatDoubtStatePayload { ChatId = chat.ChatId, Doubt = DoubtDto(chat) });
    }

    /// <summary>The chat's flag as the wire carries it, causes included: a bare red dot with no
    /// account of itself gets dismissed on reflex.</summary>
    public static ChatDoubtDto DoubtDto(SPLA.Runtime.ChatRuntime chat) => new()
    {
        Raised = chat.Doubt.IsRaised,
        Causes = chat.Doubt.Causes
            .Select(c => new ChatDoubtCauseDto
            {
                Zone = c.Origin.Zone,
                What = c.What,
                At = c.At.ToString("o")
            })
            .ToList()
    };

    /// <summary>
    /// Lowers a tool set the model (or a skill) raised in this chat. The person's control over what
    /// the agent can reach — and what lets <c>toolset_deactivate</c> stay a permission for the model
    /// instead of a duty it has to remember.
    /// </summary>
    private static async Task ToolSetDeactivate(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<ChatToolSetDeactivatePayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        if (chat == null || p == null) return;

        chat.DeactivateToolSet(p.SetId);

        await ctx.Session.Hub.BroadcastToWatchersAsync(chat.ChatId, MessageTypes.ChatToolSetState,
            new ChatToolSetStatePayload { ChatId = chat.ChatId, Sets = ToolSetDtos(entry, chat) });
    }

    /// <summary>
    /// Every set this chat can see — raised or merely announced — with what raised it. Sets levelled
    /// off are omitted: for this chat they do not exist, and listing them would leak what the project
    /// holds into a window that is not allowed to use it.
    /// </summary>
    internal static List<ToolSetStateDto> ToolSetDtos(RuntimeEntry entry, ChatRuntime chat)
    {
        var registry = entry.Runtime.ToolSets;
        var raised = chat.ActiveToolSets.ToDictionary(a => a.SetId, StringComparer.OrdinalIgnoreCase);

        return registry.All
            .Select(set => (Set: set, Level: registry.LevelOf(set.Id)))
            .Where(x => x.Level != ToolSetLevel.Disabled)
            .Select(x =>
            {
                raised.TryGetValue(x.Set.Id, out var activation);
                var isRaised = raised.ContainsKey(x.Set.Id);
                return new ToolSetStateDto
                {
                    SetId = x.Set.Id,
                    By = isRaised ? activation.By.ToString().ToLowerInvariant() : string.Empty,
                    Reason = isRaised ? activation.Reason : null,
                    Level = ToolSetRegistry.Format(x.Level),
                    Disclosed = isRaised || x.Level == ToolSetLevel.Enabled
                };
            })
            // A set waiting on a skill costs nothing and is invisible to the model until it runs —
            // showing it would turn a cost readout into a settings list.
            .Where(dto => dto.Disclosed || dto.Level == ToolSetRegistry.Format(ToolSetLevel.AgentDemand))
            .ToList();
    }

    /// <summary>
    /// Answers from the chat's real <c>BackgroundTaskRegistry</c> (plan step 1.1) — wired ahead of it
    /// in step 0.7 so a client could build a task panel before there was anything to show; this is the
    /// day-one read that comment promised, no second protocol round trip.
    /// </summary>
    private static Task TaskList(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<TaskListPayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;
        var tasks = chat?.Tasks.All.Select(ToSummary).ToList() ?? new List<TaskSummaryDto>();

        return ctx.Reply(MessageTypes.TaskListResult,
            new TaskListResult { ChatId = p?.ChatId ?? string.Empty, Tasks = tasks });
    }

    private static Task TaskState(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<TaskStatePayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;

        // No task with that id — not an error. A task that raced past its own completion between
        // list and state, or was never real, gets the same honest answer: nothing to show.
        if (chat == null || p == null || !chat.Tasks.TryGet(p.TaskId, out var record))
            return ctx.Reply(MessageTypes.TaskStateResult,
                new TaskStateResult { ChatId = p?.ChatId ?? string.Empty, Task = null, Result = null });

        return ctx.Reply(MessageTypes.TaskStateResult, new TaskStateResult
        {
            ChatId = p.ChatId,
            Task = ToSummary(record),
            Result = record.State == SPLA.Domain.Tools.BackgroundTaskState.Running ? null : record.Result?.TextContent
        });
    }

    private static Task TaskCancel(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<TaskCancelPayload>();
        var chat = p != null ? entry.Chats.GetOrOpen(p.ChatId) : null;

        // No reply, matching task.cancel's documented shape: cancelling is observed through the next
        // task.list/task.state a client asks for, not echoed back on this round trip.
        chat?.Tasks.Cancel(p!.TaskId);
        return Task.CompletedTask;
    }

    private static TaskSummaryDto ToSummary(SPLA.Domain.Tools.BackgroundTaskRecord record) => new()
    {
        TaskId = record.Id,
        ToolName = record.ToolName,
        State = record.State.ToString(),
        StartedAt = record.StartedAt.ToString("o")
    };

    private static Task BroadcastChatList(RequestContext ctx, string projectId, ChatRegistry chats)
        => ctx.Session.Hub.BroadcastToProjectAsync(projectId, MessageTypes.ChatListResult,
            new ChatListResultPayload { Chats = chats.List() });

    private static Task BroadcastArchivedList(RequestContext ctx, string projectId, ChatRegistry chats)
        => ctx.Session.Hub.BroadcastToProjectAsync(projectId, MessageTypes.ChatArchivedListResult,
            new ChatArchivedListResultPayload { Chats = chats.ListArchived() });
}
