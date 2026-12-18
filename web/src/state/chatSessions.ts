/**
 * Per-chat state, and the ONE place the server's chat-scoped events are dispatched.
 *
 * Why this exists. Every chat-scoped frame carries the chat it belongs to, but the log, the composer
 * and the status line each subscribed to the socket directly and each decided for itself whether to
 * check that id. Most did not, so a background chat's turn rendered into the visible chat's log and
 * overwrote its status line — and every new handler was one more chance to forget the check. Here the
 * check happens once, before any consumer sees anything: an event without a resolvable chat is
 * dropped, and everything else lands in ITS OWN session. Components read a session; they never
 * subscribe to chat traffic and never look at "the current chat" while handling an event.
 *
 * Memory. A session has a cheap head (flags, counters, draft) kept for every chat the window has
 * touched, and an expensive log (messages, tool cards) kept only where it is needed: the chat on
 * screen, chats with a turn in flight, and a couple of recently visited ones. Evicting a log drops
 * the watch with it, so the server stops sending that chat's stream. Coming back re-opens the chat —
 * the server is the source of truth for history anyway.
 */
import { reactive } from "vue";
import { client } from "../protocol/SplaClient";
import { store } from "./store";
import type { ChatDoubt, ChatMessage, DraftFileAttachment, FileAttachmentDto, ImageRef, ProgressNodePayload,
  TaskSummaryDto, ToolProgressDetail, ToolSetState } from "../protocol/types";
import type { ToolCallState } from "../surfaces/ToolCard.vue";

export type LogItem =
  | { kind: "user"; key: string; text: string; images?: ImageRef[]; files?: FileAttachmentDto[]; msgId?: string; createdAt?: string | number;
      /** Set when this "user" turn is actually an incoming reply across a correspondence
       *  (ADR_20260827-2 §2.5) — UserBubble renders it as speech ("← from peerFrom") instead of an
       *  ordinary human bubble. Undefined for every message a person actually typed. */
      peerFrom?: string;
      /** Compaction flags — see `ChatMessage.compacted`/`compactSummary` in protocol/types.ts. */
      compacted?: boolean; compactSummary?: boolean }
  | { kind: "assistant"; key: string; msgIndex: number; text: string; reasoning: string;
      msgId?: string; createdAt?: string | number;
      /** Generations the repetition guard threw away before this bubble got its real answer — the
       *  streamed text visible up to that point belonged to one of these, not to the final message.
       *  content/reasoning are the abandoned generation's own text, present live (from `llm.attempt`)
       *  and after reopening a chat saved with `agent: save_attempts` on. */
      attempts?: { index: number; outcome?: string; note?: string; chars?: number; durationMs?: number;
        waitMs?: number | null; waitStated?: boolean; content?: string; reasoning?: string }[] }
  | { kind: "tool" | "notice"; key: string; text: string }
  | { kind: "toolcall"; key: string; call: ToolCallState }
  | { kind: "permission"; key: string; requestId: string; toolName: string; argumentsText?: string }
  | { kind: "clarify"; key: string; requestId: string; question: string;
      options?: { label: string; description?: string }[] };

export interface ChatSession {
  chatId: string;

  // ── Head: cheap, kept for every chat this window has touched ──────────────
  turnActive: boolean;
  mode: string;
  modelId: string;
  /** The two per-turn knobs, as this chat currently runs. `reasoning` is the scalar grammar
   *  ("" | "off" | "on" | an effort word | "budget:N"); what the model will accept is a separate,
   *  provider-described question the status bar asks for on its own. */
  temperature: number | null;
  reasoning: string;
  activeSkill: string | null;
  toolSets: ToolSetState[];
  doubt: ChatDoubt | null;
  lastPrompt: number | null;
  lastCompletion: number | null;
  lastCached: number | null;
  lastCacheWrite: number | null;
  ctxUsed: number | null;
  ctxWindow: number | null;
  /** Unsent composer text and images — per chat, or switching away loses them (and, worse, could
   *  send an image attached in one chat to another). */
  draft: string;
  attachments: ImageRef[];
  fileAttachments: DraftFileAttachment[];

  /** True when this window holds the chat as a frozen snapshot rather than a live session: it was
   *  filled by `chat.read` (an archived chat), or it is a spawned run someone is watching. Set from
   *  what the server said, never from which button was pressed — and it is the SURFACE that is
   *  read-only, not the chat: the same id read here and later unarchived becomes an ordinary session
   *  the moment `chat.opened` arrives, which clears this. */
  readOnly: boolean;

  // ── Log: expensive, evictable ─────────────────────────────────────────────
  /** False when the log has never been loaded, or was dropped to save memory. */
  logLoaded: boolean;
  items: LogItem[];
  /** Bubbles opened by llm.turn.start that no assistant.message has closed. A turn that dies in the
   *  provider call leaves one behind — it is the empty box that used to be a failure's only trace. */
  pending: number[];
  /** Live tool calls by id, so tool.progress/result can mutate the card in place. */
  calls: Record<string, ToolCallState>;
  /** Every live progress tree's nodes, flat and keyed by a WIRE id namespaced "{treeId}:{nodeId}"
   *  (see `SplaServiceHost.WireChatProgress` server-side — plain tree-local ids collide across trees).
   *  Holds more than the current turn's own: a background task's tree lives here too, and survives
   *  the reset below because its treeId prefix never matches `currentTurnTreeId`. */
  nodes: Record<string, ProgressNodeState>;
  /** The wire treeId prefix of the turn now running (or just finished) — from `llm.turn.start`'s
   *  `progressTreeId`. On the NEXT turn's start this is what gets swept out of `nodes`; anything
   *  under a different prefix (a background task) is left alone. */
  currentTurnTreeId: string | null;
  /** This chat's background tasks, restored from `chat.opened`'s `runningTasks` (wave 1) and kept
   *  current by `task.state.changed`. Not the source of truth for the task panel, which still asks
   *  `task.list` itself on open — this is what lets OTHER surfaces (a badge, a status line) know a
   *  task is running without opening that panel first. */
  tasks: TaskSummaryDto[];
}

/** One node of the turn's progress tree as the client holds it: the payload plus the children that
 *  have named it as their parent. */
export interface ProgressNodeState {
  nodeId: string;
  parentId: string | null;
  label: string;
  state: "running" | "completed" | "failed";
  fraction?: number | null;
  message?: string | null;
  details?: ToolProgressDetail[] | null;
  childIds: string[];
}

/** How many chats keep their log. A weak client keeps fewer; a chat mid-turn is never counted out. */
const LOG_BUDGET = (() => {
  const mem = (navigator as { deviceMemory?: number }).deviceMemory;
  return mem != null && mem <= 4 ? 2 : 4;
})();

const sessions = reactive(new Map<string, ChatSession>());
/** Most-recently-focused first — the eviction order. */
const recency: string[] = [];
let keySeq = 0;
const nextKey = () => "i" + (keySeq++);

const pendingNewChat = reactive({
  draft: "",
  creating: false,
});
let pendingCreatePromise: Promise<ChatSession> | null = null;
let resolvePendingCreate: ((s: ChatSession) => void) | null = null;
let rejectPendingCreate: ((err: Error) => void) | null = null;
let pendingCreateTimer: ReturnType<typeof setTimeout> | undefined;

export function getPendingNewChatDraft(): string { return pendingNewChat.draft; }
export function setPendingNewChatDraft(text: string): void { pendingNewChat.draft = text; }
export function isCreatingNewChat(): boolean { return pendingNewChat.creating; }

function cancelPendingCreate(reason: string, clearDraft = false) {
  if (pendingCreateTimer !== undefined) {
    clearTimeout(pendingCreateTimer);
    pendingCreateTimer = undefined;
  }
  const reject = rejectPendingCreate;
  pendingCreatePromise = null;
  resolvePendingCreate = null;
  rejectPendingCreate = null;
  pendingNewChat.creating = false;
  if (clearDraft) pendingNewChat.draft = "";
  if (reject) reject(new Error(reason));
}

/**
 * Ensures there is an active writable chat session: returns the current chat when already open, or
 * creates one via `chat.new` (deduplicating concurrent calls across typing/dropping/pasting).
 */
export function ensureActiveChat(): Promise<ChatSession> {
  const currentId = store.currentChat;
  if (currentId) {
    const existing = peekSession(currentId);
    if (!existing || !existing.readOnly) {
      return Promise.resolve(sessionFor(currentId));
    }
  }
  if (!store.connected) {
    return Promise.reject(new Error("Not connected to project."));
  }
  if (pendingCreatePromise) {
    return pendingCreatePromise;
  }

  pendingNewChat.creating = true;
  pendingCreatePromise = new Promise<ChatSession>((resolve, reject) => {
    resolvePendingCreate = resolve;
    rejectPendingCreate = reject;
    pendingCreateTimer = setTimeout(() => {
      cancelPendingCreate("Timed out creating a new chat.");
    }, 10000);

    const ok = client.send("chat.new", { title: null });
    if (!ok) {
      cancelPendingCreate("Socket is not open.");
    }
  });
  return pendingCreatePromise;
}

function blank(chatId: string): ChatSession {
  return {
    chatId,
    turnActive: false,
    mode: "",
    modelId: "",
    temperature: null,
    reasoning: "",
    activeSkill: null,
    toolSets: [],
    doubt: null,
    lastPrompt: null,
    lastCompletion: null,
    lastCached: null,
    lastCacheWrite: null,
    ctxUsed: null,
    ctxWindow: null,
    draft: "",
    attachments: [],
    fileAttachments: [],
    readOnly: false,
    logLoaded: false,
    items: [],
    pending: [],
    calls: {},
    nodes: {},
    currentTurnTreeId: null,
    tasks: []
  };
}

/** The session for a chat, created (as a bare head) if this window has not seen it before. */
export function sessionFor(chatId: string): ChatSession {
  let s = sessions.get(chatId);
  if (!s) { s = blank(chatId); sessions.set(chatId, s); }
  return s;
}

/**
 * Puts a chat on screen.
 *
 * A chat this window already holds a log for is switched to locally: it is watched, so its log has
 * been kept current by the stream all along, and asking the server to open it again would answer with
 * a history snapshot that rebuilds the log from scratch. That rebuild is destructive in the middle of
 * a turn — the snapshot is what has been PERSISTED, and the sentence the model is streaming right now
 * is not in it. Whoever clicked between three working chats used to wipe the live answer out of each
 * one on the way in, and see it reappear only when the turn ended.
 *
 * Anything else — a chat this window has never loaded, or whose log was evicted — still goes to the
 * server, which is the source of truth for history.
 */
export function openChat(chatId: string) {
  const s = peekSession(chatId);
  if (s?.logLoaded && !s.readOnly) {
    store.currentChat = chatId;
    focusSession(chatId);
    return;
  }
  client.send("chat.open", { chatId });
}

/** The session for a chat, or undefined — for readers that must not create one as a side effect. */
export function peekSession(chatId: string | null): ChatSession | undefined {
  return chatId ? sessions.get(chatId) : undefined;
}

/** Marks a chat as the one on screen and prunes logs that no longer fit the budget. */
export function focusSession(chatId: string): ChatSession {
  const s = sessionFor(chatId);
  const at = recency.indexOf(chatId);
  if (at >= 0) recency.splice(at, 1);
  recency.unshift(chatId);
  evict();
  return s;
}

/**
 * Drops the logs of chats that are neither on screen, nor working, nor recent enough to matter.
 * Dropping a log also drops the watch: from that moment the server stops streaming that chat here,
 * which is the point — an unwatched chat is exactly one whose events we have nowhere to put.
 */
function evict() {
  let kept = 0;
  for (const chatId of recency) {
    const s = sessions.get(chatId);
    if (!s?.logLoaded) continue;
    const mustKeep = chatId === recency[0] || s.turnActive || kept < LOG_BUDGET;
    if (mustKeep) { kept++; continue; }
    dropLog(s);
  }
}

function dropLog(s: ChatSession) {
  s.logLoaded = false;
  s.items = [];
  s.pending = [];
  s.calls = {};
  client.send("chat.unwatch", { chatId: s.chatId });
}

// ── Log helpers ──────────────────────────────────────────────────────────────

function addCall(s: ChatSession, call: ToolCallState): ToolCallState {
  s.items.push({ kind: "toolcall", key: nextKey(), call });
  // Take the reactive proxy back, so later mutations re-render.
  const stored = (s.items[s.items.length - 1] as { call: ToolCallState }).call;
  if (call.callId) s.calls[call.callId] = stored;
  return stored;
}

/** Fallback for events that arrive without a usable toolCallId. */
function lastRunningByName(s: ChatSession, name: string): ToolCallState | undefined {
  for (let i = s.items.length - 1; i >= 0; i--) {
    const it = s.items[i];
    if (it.kind === "toolcall" && it.call.status === "running" && it.call.name === name) return it.call;
  }
  return undefined;
}

function bubble(s: ChatSession, msgIndex: number) {
  return s.items.find((i): i is Extract<LogItem, { kind: "assistant" }> =>
    i.kind === "assistant" && i.msgIndex === msgIndex);
}

/** Drops a bubble that never received text or reasoning. True if one was actually removed.
 *  A bubble carrying attempt markers is NOT empty even though its text is: the guard cleared that
 *  text on purpose, and the markers are the only remaining trace of the generations that were thrown
 *  away. Dropping it would erase the explanation in exactly the case that needs one. */
function discardEmptyBubble(s: ChatSession, msgIndex: number): boolean {
  const b = bubble(s, msgIndex);
  if (!b || b.text || b.reasoning || b.attempts?.length) return false;
  s.items = s.items.filter(i => !(i.kind === "assistant" && i.msgIndex === msgIndex));
  return true;
}

export function addNotice(s: ChatSession, text: string) {
  s.items.push({ kind: "notice", key: nextKey(), text });
}

export function addLocalUserMessage(s: ChatSession, text: string, images?: ImageRef[], files?: FileAttachmentDto[]) {
  s.items.push({ kind: "user", key: nextKey(), text, images, files, createdAt: Date.now() });
}

export function dropItem(s: ChatSession, predicate: (i: LogItem) => boolean) {
  s.items = s.items.filter(i => !predicate(i));
}

// ── The demultiplexer ────────────────────────────────────────────────────────

/**
 * Chat-scoped events are only ever applied to the session named by the envelope. There is no
 * "fall back to whatever chat is open": that fallback is precisely how a background chat's stream
 * ended up in the visible log, and an event we cannot place is better dropped than misfiled.
 */
function on<P>(type: string, apply: (s: ChatSession, payload: P) => void) {
  client.on(type as never, ((payload: P, env: { chatId?: string }) => {
    if (!env.chatId) {
      console.warn("chat-scoped event without chatId — dropped:", type);
      return;
    }
    apply(sessionFor(env.chatId), payload);
  }) as never);
}

client.on("chat.opened", (p, env) => {
  const s = sessionFor(p.chatId || env.chatId || "");
  s.items = [];
  s.pending = [];
  s.calls = {};
  s.logLoaded = true;
  s.mode = p.mode || s.mode;
  s.modelId = p.modelId || "";
  s.temperature = p.temperature ?? null;
  s.reasoning = p.reasoning ?? "";
  s.activeSkill = p.activeSkillId || null;
  s.toolSets = p.toolSets || [];
  s.doubt = p.doubt ?? null;
  s.turnActive = !!p.turnActive;
  // An open is the opposite of a read: whatever made this session read-only (an archived snapshot,
  // a spawned run being watched) no longer holds once the server hands back a live session.
  s.readOnly = false;
  // Another chat has a different history size — a stale percentage is a lie until its first turn.
  s.lastPrompt = s.lastCompletion = s.ctxUsed = s.ctxWindow = null;

  hydrateMessages(s, p.messages);

  // The unfinished sentence, which the history above cannot contain. Given the live bubble's own
  // index, so the chunks that keep arriving append to it rather than opening a second bubble beside it.
  if (p.live) {
    const b = liveBubble(s, p.live.msgIndex);
    b.text = p.live.content;
    b.reasoning = p.live.reasoning;
    if (!s.pending.includes(p.live.msgIndex)) s.pending.push(p.live.msgIndex);
  }

  // Wave 1 (ADR_20260910-2 §4.4): the rest of what a client attaching mid-turn needs, from the same
  // atomic snapshot. s.nodes was already reset to {} above (the s.items=[]/s.calls={} reset a few
  // lines up does not touch it, so clear it explicitly) — an open is exactly the "rebuild from
  // scratch" moment llm.turn.start's own sweep only handles turn-to-turn, not window-to-window.
  s.nodes = {};
  s.currentTurnTreeId = null;
  for (const node of p.openProgressNodes || []) applyProgressNode(s, node);
  s.tasks = p.runningTasks || [];

  if (resolvePendingCreate) {
    if (pendingCreateTimer !== undefined) {
      clearTimeout(pendingCreateTimer);
      pendingCreateTimer = undefined;
    }
    const resolve = resolvePendingCreate;
    pendingCreatePromise = null;
    resolvePendingCreate = null;
    rejectPendingCreate = null;
    pendingNewChat.creating = false;
    if (pendingNewChat.draft && !s.draft) {
      s.draft = pendingNewChat.draft;
      pendingNewChat.draft = "";
    }
    store.currentChat = s.chatId;
    focusSession(s.chatId);
    resolve(s);
  }
});

/**
 * An archived chat, handed over as history to look at. Deliberately does NOT set `store.currentChat`
 * here — that is the caller's decision, exactly as it is for `chat.opened` (see main.ts) — and
 * deliberately sends no `chat.watch`: there is no runtime behind an archived chat, so there is
 * nothing that could ever emit an event to watch for.
 */
client.on("chat.read.result", (p, env) => {
  const s = sessionFor(p.chatId || env.chatId || "");
  s.items = [];
  s.pending = [];
  s.calls = {};
  s.logLoaded = true;
  s.readOnly = p.readOnly !== false;
  s.turnActive = false;
  // None of the per-turn knobs mean anything for a chat that will not take another turn, and showing
  // the ones left over from whatever was open before would be a straight lie about this chat.
  s.mode = "";
  s.modelId = "";
  s.temperature = null;
  s.reasoning = "";
  s.activeSkill = null;
  s.toolSets = [];
  s.doubt = null;
  s.lastPrompt = s.lastCompletion = s.ctxUsed = s.ctxWindow = null;

  hydrateMessages(s, p.messages);
});

/**
 * Turns a chat's persisted messages into log items. Shared by `chat.opened` and `chat.read.result`
 * because the two differ in what the chat IS, not in how its history reads — and a second copy of
 * this would drift, making an archived chat render subtly unlike the same chat before it was
 * archived.
 */
function hydrateMessages(s: ChatSession, messages: ChatMessage[]) {
  /** The call whose result was the last message, while only its image messages have followed it. */
  let afterCallId: string | undefined;
  for (const m of messages) {
    if (m.role === "user" && foldToolImages(s, m, afterCallId)) continue;
    if (m.role !== "tool") afterCallId = undefined;
    if (m.role === "user") {
      s.items.push({ kind: "user", key: nextKey(), text: m.content || "",
        images: m.images, files: m.files, msgId: m.msgId, createdAt: m.createdAt, peerFrom: m.peerFrom,
        compacted: m.compacted, compactSummary: m.compactSummary });
    } else if (m.role === "assistant") {
      // A degenerate-turn record has blank content/reasoning and exists purely for its attempts —
      // still worth a bubble, since dropping it would erase the only trace of what happened.
      if (m.content || m.reasoning || m.attempts?.length)
        // Historical bubbles get negative indices: the server's live indices are positive, so the two
        // can never collide inside one session.
        s.items.push({ kind: "assistant", key: nextKey(), msgIndex: -1 - s.items.length,
          text: m.content || "", reasoning: m.reasoning || "", msgId: m.msgId, createdAt: m.createdAt,
          attempts: m.attempts?.map(a => ({ index: a.index, outcome: a.outcome, note: a.note,
            chars: a.chars, durationMs: a.durationMs, waitMs: a.waitMs, waitStated: a.waitStated,
            content: a.content, reasoning: a.reasoning })) });
      for (const tc of m.toolCalls || [])
        addCall(s, { callId: tc.id, name: tc.name, argumentsText: tc.arguments, status: "done" });
    } else if (m.role === "tool") {
      afterCallId = m.toolCallId;
      const call = m.toolCallId ? s.calls[m.toolCallId] : undefined;
      if (call) call.result = m.content || "";
      else s.items.push({ kind: "tool", key: nextKey(),
        text: "← tool result (" + (m.content || "").length + " chars)" });
    }
  }
}

/**
 * A tool's pictures enter the conversation as a synthetic user-role message right after the call
 * (ConversationOrchestrator: vision APIs will not reliably take them inside a tool message), written as
 * `[Image from <tool>]` or `[Reference image: <name>]`. Nobody typed it, and live the pictures arrive on
 * `tool.result` under the call instead — so a reopened chat puts them back under that call too, rather
 * than as a "user" bubble that did not exist a moment ago. True when the message was folded; a message
 * with no call to fold into (it does not directly follow that call's result) stays an ordinary bubble.
 */
function foldToolImages(s: ChatSession, m: ChatMessage, afterCallId: string | undefined): boolean {
  if (!m.images?.length || !afterCallId) return false;
  const text = (m.content || "").trim();
  const from = /^\[Image from ([^\]]+)\]$/.exec(text);
  if (!from && !/^\[Reference image: [^\]]*\]$/.test(text)) return false;
  // By the id of the tool message it follows, not by name: one assistant turn may call the same
  // screenshot tool twice, and the second call's card must not collect the first call's picture.
  const call = s.calls[afterCallId];
  if (!call || (from && call.name !== from[1])) return false;
  call.images = [...(call.images ?? []), ...m.images];
  return true;
}

on("user.message", (s, p: { msgId: string; text?: string; createdAt?: string; peerFrom?: string; files?: FileAttachmentDto[] }) => {
  // A peer-kind arrival (p.peerFrom set) never has a local optimistic echo to attach to — nothing in
  // this window typed it — so it always falls through to the push below, exactly like a
  // server-initiated turn's text does.
  if (!p.peerFrom) {
    // Attach the server MsgId to the composer's optimistic echo. A server-initiated startup turn has
    // no echo, so its optional text becomes a real bubble instead.
    for (let i = s.items.length - 1; i >= 0; i--) {
      const it = s.items[i];
      if (it.kind === "user" && !it.msgId) {
        it.msgId = p.msgId;
        if (p.createdAt) it.createdAt = p.createdAt;
        if (p.files?.length) it.files = p.files;
        return;
      }
    }
  }
  if (p.text !== undefined || p.files?.length)
    s.items.push({ kind: "user", key: nextKey(), text: p.text ?? "", files: p.files, msgId: p.msgId,
      createdAt: p.createdAt, peerFrom: p.peerFrom });
});

on("llm.turn.start", (s, p: { msgIndex: number; progressTreeId?: string | null }) => {
  // The server opens one progress tree per user turn, and this event fires once per LLM call inside
  // it — so the boundary to clear on is entering a turn, not this event as such.
  if (!s.turnActive) {
    // Sweep only the PREVIOUS turn's own nodes (its wire treeId prefix) — never a blanket reset,
    // so a background task's tree (a different prefix, still getting its own progress.node ticks
    // across turn boundaries) is not wiped and made to fragment and reappear from nothing.
    // Falls back to the old blanket clear when there is no prefix to sweep by — an older server
    // that never sends progressTreeId, or a race where this turn's own start still hasn't. Nodes
    // otherwise leak forever across turns for any client the field never reaches.
    if (s.currentTurnTreeId) {
      const prefix = s.currentTurnTreeId + ":";
      for (const id of Object.keys(s.nodes)) if (id.startsWith(prefix)) delete s.nodes[id];
    } else {
      s.nodes = {};
    }
    s.currentTurnTreeId = p.progressTreeId ?? null;
  }
  s.turnActive = true;
  s.items.push({ kind: "assistant", key: "a" + p.msgIndex, msgIndex: p.msgIndex, text: "", reasoning: "",
    createdAt: Date.now() });
  s.pending.push(p.msgIndex);
});

/**
 * The bubble a live chunk belongs to, created if it is gone.
 *
 * It can be gone in the middle of a turn: anything that rebuilds the log (a `chat.opened` for a chat
 * already on screen, an eviction that dropped it) removes the bubble `llm.turn.start` made, while the
 * model keeps streaming into an index nothing is holding any more. Dropping those chunks was silent
 * and looked like the stream itself had stopped — the text reappeared only at the end of the turn,
 * when `assistant.message` built the bubble back. Rebuilding it here costs one object and keeps the
 * stream visible; the same reasoning is why `assistant.message` has always done it.
 */
function liveBubble(s: ChatSession, msgIndex: number) {
  let b = bubble(s, msgIndex);
  if (!b) {
    s.items.push({ kind: "assistant", key: "a" + msgIndex, msgIndex, text: "", reasoning: "",
      createdAt: Date.now() });
    b = bubble(s, msgIndex)!;
  }
  return b;
}

on("delta", (s, p: { msgIndex: number; text: string }) => {
  liveBubble(s, p.msgIndex).text += p.text;
});

on("reasoning", (s, p: { msgIndex: number; text: string }) => {
  liveBubble(s, p.msgIndex).reasoning += p.text;
});

on("llm.attempt", (s, p: { msgIndex: number; index: number; outcome?: string; note?: string;
  chars?: number; durationMs?: number; waitMs?: number | null; waitStated?: boolean;
  content?: string; reasoning?: string }) => {
  const b = bubble(s, p.msgIndex);
  if (!b) return;
  // Everything streamed into this bubble so far belonged to the generation that just got thrown
  // away — clear it so the retry (or the notice, if this was the last one) starts from empty instead
  // of the reader seeing a loop's tail glued to the real answer. The text is not lost: it rides along
  // on the marker itself (p.content/p.reasoning), which is what lets the reader open it back up.
  b.text = "";
  b.reasoning = "";
  (b.attempts ??= []).push({ index: p.index, outcome: p.outcome, note: p.note,
    chars: p.chars, durationMs: p.durationMs, waitMs: p.waitMs, waitStated: p.waitStated,
    content: p.content, reasoning: p.reasoning });
});

on("assistant.message", (s, p: { msgIndex: number;
  message: { content?: string; reasoning?: string; msgId?: string; createdAt?: string } }) => {
  s.pending = s.pending.filter(i => i !== p.msgIndex);
  let b = bubble(s, p.msgIndex);
  if (!b) {
    s.items.push({ kind: "assistant", key: "a" + p.msgIndex, msgIndex: p.msgIndex, text: "", reasoning: "" });
    b = bubble(s, p.msgIndex)!;
  }
  b.text = p.message.content || "";
  if (p.message.reasoning) b.reasoning = p.message.reasoning;
  if (p.message.msgId) b.msgId = p.message.msgId;
  if (p.message.createdAt) b.createdAt = p.message.createdAt;
});

on("tool.started", (s, p: { toolCall: { id: string; name: string; arguments: string } }) => {
  s.turnActive = true;
  addCall(s, { callId: p.toolCall.id, name: p.toolCall.name, argumentsText: p.toolCall.arguments,
    status: "running", startedAt: Date.now() });
});

on("tool.progress", (s, p: { toolCallId?: string; toolName: string;
  fraction?: number; message?: string; details?: { label: string; value: string }[] }) => {
  const call = (p.toolCallId && s.calls[p.toolCallId]) || lastRunningByName(s, p.toolName);
  if (call) call.progress = { fraction: p.fraction, message: p.message, details: p.details };
});

/** A node, creating a stub if it has only been named so far — see the handler below. */
function nodeFor(s: ChatSession, id: string): ProgressNodeState {
  let n = s.nodes[id];
  if (!n) {
    n = { nodeId: id, parentId: null, label: "", state: "running", childIds: [] };
    s.nodes[id] = n;
  }
  return n;
}

/**
 * The nested picture, which `tool.progress` cannot carry: it reports the top-level call only, so a
 * script's parallel children and a spawned sub-agent's whole run were invisible here while a foreign
 * head over MCP could see them.
 *
 * The stream is flat and append-only; the shape is rebuilt by attaching each node to its parent. A
 * child whose parent has not arrived yet gets it as a stub rather than being dropped — parallel work
 * gives no ordering guarantee, and a dropped node is a branch that never appears.
 */
on("progress.node", (s, p: ProgressNodePayload) => applyProgressNode(s, p));

/**
 * Merges one progress node — from the live `progress.node` event, or one of `chat.opened`'s
 * `openProgressNodes` (wave 1, ADR_20260910-2 §4.4) — the same way either time: a client attaching to
 * a chat mid-turn must build the exact same tree a client that had been watching all along already
 * has, and the merge rule (append-only, attach-by-parentId, tolerate an unseen parent) is what makes
 * that true regardless of which of the two carried the node first.
 */
function applyProgressNode(s: ChatSession, p: ProgressNodePayload) {
  const node = nodeFor(s, p.nodeId);
  const isNew = node.label === "";

  node.parentId = p.parentId ?? null;
  node.label = p.label;
  node.state = p.state;
  node.fraction = p.fraction;
  node.message = p.message;
  node.details = p.details;

  // A spawned run's id rides on its node's details, wherever in the tree that node sits (agent_spawn
  // may itself run nested under a script). Stash it on the call rather than leaving it in the node
  // map: s.nodes is rebuilt from scratch at the next llm.turn.start, but the tool card this belongs to
  // stays in the log for as long as the conversation does, and it is the only thing still around to
  // ask "which run was that" once the turn is over.
  //
  // A list, not one id: agent_spawn_batch is a single tool call with several runs beneath it, and
  // keeping only the first would present one of them as though it were the whole call — the very
  // confusion the per-run branches in the tree exist to prevent.
  const runDetail = p.details?.find(d => d.label === "run");
  if (runDetail) {
    const root = rootOf(s, p.nodeId);
    if (root) {
      // By node id first. Matching on the tool's name is the fallback, and only that: with a batch
      // there is one root and many runs, so the precise answer must win wherever it exists.
      const call = findCallByRootNodeId(s, root.nodeId) ?? lastRunningByName(s, root.label);
      if (call) {
        call.runIds ??= [];
        if (!call.runIds.includes(runDetail.value)) call.runIds.push(runDetail.value);
      }
    }
  }

  if (!isNew) return;

  if (p.parentId) {
    const parent = nodeFor(s, p.parentId);
    if (!parent.childIds.includes(p.nodeId)) parent.childIds.push(p.nodeId);
    return;
  }

  // A root is one tool call. Matched by name, the same fallback tool.progress already uses: the node
  // is opened inside ExecuteToolAsync, so tool.started has always been sent by the time it arrives.
  const call = lastRunningByName(s, p.label);
  if (call) call.rootNodeId = p.nodeId;
}

/** Walks a node's parentId chain up to the root (parentId === null). */
function rootOf(s: ChatSession, nodeId: string): ProgressNodeState | undefined {
  let n = s.nodes[nodeId];
  while (n?.parentId) n = s.nodes[n.parentId];
  return n;
}

/** Fallback for when the root's tool call has already finished by the time a nested `run` detail
 *  arrives — lastRunningByName only sees calls still in flight. */
function findCallByRootNodeId(s: ChatSession, rootNodeId: string): ToolCallState | undefined {
  for (const it of s.items) if (it.kind === "toolcall" && it.call.rootNodeId === rootNodeId) return it.call;
  return undefined;
}

on("tool.result", (s, p: { toolCallId: string; toolName: string; result?: string; images?: ImageRef[] | null }) => {
  const call = s.calls[p.toolCallId] || lastRunningByName(s, p.toolName);
  if (call) {
    call.result = p.result || ""; call.status = "done"; call.finishedAt = Date.now();
    if (p.images?.length) call.images = p.images;
  }
  else addNotice(s, "← " + p.toolName + " (" + (p.result || "").length + " chars)");
});

on("notice", (s, p: { text: string }) => addNotice(s, p.text));

on("token.usage", (s, p: { promptTokens?: number; completionTokens?: number; cachedTokens?: number; cacheWriteTokens?: number; contextLength?: number }) => {
  s.lastPrompt = p.promptTokens ?? null;
  s.lastCompletion = p.completionTokens ?? null;
  s.lastCached = p.cachedTokens ?? null;
  s.lastCacheWrite = p.cacheWriteTokens ?? null;
  if (p.promptTokens != null) {
    s.ctxUsed = p.promptTokens + (p.completionTokens ?? 0);
    s.ctxWindow = p.contextLength ?? null;
  }
});

// Permission/clarify carry their correlation id on the envelope, not in the payload, so they are
// wired directly rather than through the payload-only helper above. The chatId check is the same
// one — and here it also matters for safety: a permission dialog must never appear over a chat other
// than the one whose tool is asking.
client.on("permission.request", (p, env) => {
  if (!env.chatId || !env.requestId) return;
  sessionFor(env.chatId).items.push({ kind: "permission", key: nextKey(), requestId: env.requestId,
    toolName: p.toolName, argumentsText: p.arguments });
});
client.on("clarify.request", (p, env) => {
  if (!env.chatId || !env.requestId) return;
  sessionFor(env.chatId).items.push({ kind: "clarify", key: nextKey(), requestId: env.requestId,
    question: p.question, options: p.options });
});

client.on("ask.resolved", (p, env) => {
  // An outstanding question is gone — either answered elsewhere, cancelled, or timed out. Remove its item
  // from the session. The local removal that happens immediately when the user answers is already gone; this
  // is for cases where another window answered it first. Removing an already-removed item is a no-op.
  if (!env.chatId || !env.requestId) return;
  const s = peekSession(env.chatId);
  if (s) {
    s.items = s.items.filter(i =>
      !(((i.kind === "permission" || i.kind === "clarify") && i.requestId === env.requestId)));
  }
});

on("task.state.changed", (s, p: { task: TaskSummaryDto }) => {
  const i = s.tasks.findIndex(t => t.taskId === p.task.taskId);
  if (i >= 0) s.tasks[i] = p.task; else s.tasks.push(p.task);
});

on("chat.skill.state", (s, p: { activeSkillId?: string | null }) => { s.activeSkill = p.activeSkillId || null; });
on("chat.toolset.state", (s, p: { sets?: ToolSetState[] }) => { s.toolSets = p.sets || []; });
on("chat.doubt.state", (s, p: { doubt: ChatDoubt }) => { s.doubt = p.doubt; });

on("turn.complete", (s, p: { error?: string; cancelled?: boolean; activeSkillId?: string | null }) => {
  s.turnActive = false;
  s.activeSkill = p.activeSkillId || null;

  // A cancelled or failed turn can strand cards mid-spin.
  for (const it of s.items)
    if (it.kind === "toolcall" && it.call.status === "running") {
      it.call.status = "done";
      it.call.finishedAt = Date.now();
    }

  // A bubble opened for a turn that produced nothing is not an answer, it is the shape of a failure.
  let discarded = false;
  for (const msgIndex of s.pending) discarded = discardEmptyBubble(s, msgIndex) || discarded;
  s.pending = [];

  if (p.error) addNotice(s, "⚠ Turn failed: " + p.error);
  else if (p.cancelled) addNotice(s, "⏹ Turn cancelled.");
  else if (discarded) addNotice(s, "⚠ The model returned no output for this turn.");

  // A chat that has stopped working no longer earns its log.
  evict();
});

/**
 * Connection-level errors carry no chat. They are shown in the chat on screen because that is where
 * the person is looking — the one deliberate exception to "never fall back to the current chat", and
 * it is safe precisely because the frame belongs to no chat at all.
 */
client.on("error", (p, env) => {
  const s = peekSession(env.chatId ?? store.currentChat);
  if (s) addNotice(s, "⚠ " + p.message);
});

/**
 * A reconnect (`welcome` fires on every one, including the first) hands this window a brand-new
 * server-side connection that watches nothing yet — every session this window thought was live and
 * watched is not, from the server's point of view, watched any more. Without this, `openChat`'s
 * `logLoaded` fast path kept switching to it locally forever, and the chat's stream stayed dead: the
 * watch that died with the old connection was never re-established because nothing ever asked the
 * server to.
 */
client.on("conn", c => {
  if (!c.on) cancelPendingCreate("Disconnected");
});

client.on("welcome", () => {
  for (const s of sessions.values()) s.logLoaded = false;
});

/** A deleted chat leaves nothing behind. */
export function forgetSession(chatId: string) {
  sessions.delete(chatId);
  const at = recency.indexOf(chatId);
  if (at >= 0) recency.splice(at, 1);
}

/** Switching projects: none of these chats are reachable from the new one. */
export function forgetAllSessions() {
  cancelPendingCreate("Session reset", true);
  sessions.clear();
  recency.length = 0;
}
