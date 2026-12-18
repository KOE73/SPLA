import { t } from "../i18n";
import type { Envelope, ServerEvents, WireFrame } from "./types";
import { uuid } from "../util/uuid";

type Handler<P> = (payload: P, env: Envelope<P>) => void;
type WireListener = (frame: WireFrame) => void;

interface Pending {
  resolve: (v: unknown) => void;
  reject: (e: unknown) => void;
  timer: number;
}

/**
 * WebSocket transport + typed event bus + Promise-based RPC.
 * `send()` fires events (assistant streaming, broadcasts); `invoke()` is for commands
 * that expect a single correlated response (the server must echo back the same requestId).
 */
export class SplaClient {
  private ws?: WebSocket;
  private listeners = new Map<string, Set<Handler<unknown>>>();
  private pending = new Map<string, Pending>();
  private wireListeners = new Set<WireListener>();
  private reconnectTimer = 0;
  private attempts = 0;
  private customUrl?: string;

  /**
   * How long to wait before each retry. Rises so a service that is genuinely gone is not hammered
   * once a second forever — the old fixed 1.5s did exactly that, and because it never gave up it also
   * never let anyone say the agent had stopped. Capped at ten seconds, because an agent CAN come back
   * and a client that had backed off to minutes would look dead long after it wasn't.
   */
  private static readonly BACKOFF_MS = [400, 800, 1500, 3000, 6000, 10000];

  /**
   * Retries before the connection is called lost rather than slow — about three seconds.
   *
   * A few rather than one, so a momentary blip does not raise an alarm. But only a few: the first
   * version waited nearly ten seconds on the theory that a restarting service would reconnect before
   * then, and that theory was wrong — a real restart takes longer than any threshold worth using, so
   * the wait bought nothing and simply left the person staring at a dead window. What actually makes
   * an early call safe is that being wrong is cheap: the banner blocks nothing and clears itself the
   * moment the socket comes back.
   */
  private static readonly LOST_AFTER = 3;

  connect(): void {
    const proto = location.protocol === "https:" ? "wss://" : "ws://";
    const url = this.customUrl ?? (proto + location.host + "/ws");
    this.openSocket(url);
  }

  /**
   * Connects (or switches) the active chat WebSocket to an explicit URL (e.g. the hub's
   * `/registry/client-ws?project=...` proxy), tearing down any prior socket cleanly without
   * triggering lost-connection retry noise for the old target.
   */
  switchEndpoint(wsUrl: string): void {
    this.customUrl = wsUrl;
    clearTimeout(this.reconnectTimer);
    this.attempts = 0;
    this.closeSocketSilently();
    this.rejectPending(new Error("switched project endpoint"));
    this.openSocket(wsUrl);
  }

  private closeSocketSilently(): void {
    if (!this.ws) return;
    this.ws.onopen = null;
    this.ws.onclose = null;
    this.ws.onmessage = null;
    try { this.ws.close(); } catch { /* ignore */ }
    this.ws = undefined;
  }

  private rejectPending(err: Error): void {
    for (const [, p] of this.pending) {
      clearTimeout(p.timer);
      p.reject(err);
    }
    this.pending.clear();
  }

  private openSocket(url: string): void {
    this.ws = new WebSocket(url);
    this.ws.onopen = () => {
      this.attempts = 0;
      this.send("hello", { clientName: "web", protocolVersion: "1" });
    };
    this.ws.onclose = () => {
      const attempt = ++this.attempts;
      const lost = attempt > SplaClient.LOST_AFTER;
      const delay = SplaClient.BACKOFF_MS[Math.min(attempt - 1, SplaClient.BACKOFF_MS.length - 1)];

      this.emit(
        "conn",
        {
          on: false,
          lost,
          attempts: attempt,
          text: lost ? t("agent unreachable") : t("disconnected — retrying"),
        },
        { type: "conn", payload: {} });

      clearTimeout(this.reconnectTimer);
      this.reconnectTimer = window.setTimeout(() => this.connect(), delay);
    };
    this.ws.onmessage = ev => {
      let env: Envelope;
      try { env = JSON.parse(ev.data); } catch { return; } // malformed frame — drop, don't throw
      this.receive(env);
    };
  }

  /**
   * Processes one inbound frame. Split out of the socket handler so the dispatch rules can be
   * exercised without a socket — feeding two chats' interleaved frames is the only way to test that
   * they stay apart.
   */
  receive(env: Envelope): void {
    this.emitWire({ dir: "in", type: env.type, payload: env.payload, chatId: env.chatId, requestId: env.requestId, ts: Date.now() });

    if (env.requestId && this.pending.has(env.requestId)) {
      const p = this.pending.get(env.requestId)!;
      clearTimeout(p.timer);
      this.pending.delete(env.requestId);
      p.resolve(env.payload);
    }
    if (env.type === "welcome")
      this.emit("conn", { on: true, lost: false, attempts: 0, text: "connected" }, env);
    this.emit(env.type as keyof ServerEvents, env.payload as never, env);
  }

  disconnect(): void {
    clearTimeout(this.reconnectTimer);
    this.closeSocketSilently();
  }

  /**
   * Retries at once, from the top of the backoff. What the "try again" button calls: a person who has
   * just restarted the agent should not have to wait out a fifteen-second timer that exists only to
   * be polite to a service nobody was talking to.
   */
  reconnectNow(): void {
    clearTimeout(this.reconnectTimer);
    this.attempts = 0;
    this.connect();
  }

  /** Fire-and-forget send. Returns false (does not throw) if the socket isn't open. */
  send(type: string, payload?: unknown, extra?: { chatId?: string; requestId?: string }): boolean {
    const ok = !!this.ws && this.ws.readyState === WebSocket.OPEN;
    if (ok) this.ws!.send(JSON.stringify({ type, payload, ...extra }));
    // Only claim "out" in the wire log if it was actually sent — never lie about delivery.
    if (ok) this.emitWire({ dir: "out", type, payload, chatId: extra?.chatId, requestId: extra?.requestId, ts: Date.now() });
    return ok;
  }

  /** Command with a correlated response. Server must echo the same requestId. */
  invoke<R = unknown>(type: string, payload?: unknown, extra?: { chatId?: string }, timeoutMs = 15000): Promise<R> {
    const requestId = uuid();
    return new Promise<R>((resolve, reject) => {
      const timer = window.setTimeout(() => {
        this.pending.delete(requestId);
        reject(new Error(`timeout waiting for response to "${type}"`));
      }, timeoutMs);
      this.pending.set(requestId, { resolve: resolve as (v: unknown) => void, reject, timer });
      if (!this.send(type, payload, { ...extra, requestId })) {
        clearTimeout(timer);
        this.pending.delete(requestId);
        reject(new Error(`socket closed — could not send "${type}"`));
      }
    });
  }

  on<K extends keyof ServerEvents>(type: K, fn: Handler<ServerEvents[K]>): () => void {
    const key = type as string;
    let set = this.listeners.get(key);
    if (!set) { set = new Set(); this.listeners.set(key, set); }
    set.add(fn as Handler<unknown>);
    return () => { this.listeners.get(key)?.delete(fn as Handler<unknown>); };
  }

  onWire(fn: WireListener): () => void {
    this.wireListeners.add(fn);
    return () => { this.wireListeners.delete(fn); };
  }

  private emit<K extends keyof ServerEvents>(type: K, payload: ServerEvents[K], env: Envelope) {
    this.listeners.get(type as string)?.forEach(fn => {
      try { fn(payload as never, env as never); } catch (e) { console.error("handler for", type, e); }
    });
  }

  private emitWire(frame: Parameters<WireListener>[0]) {
    this.wireListeners.forEach(fn => { try { fn(frame); } catch (e) { console.error("wire listener", e); } });
  }
}

export const client = new SplaClient();
