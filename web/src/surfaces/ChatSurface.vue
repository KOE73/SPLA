<!--
  The chat. This component owns the chat id for everything beneath it: the log, the composer and the
  status line receive it through provide/inject and neither read the global focus nor stamp ids onto
  their own commands. Switching chats is a change of session here, not a teardown down there.
-->
<template>
  <div id="main" class="chat-surface">
    <div id="log">
      <div class="center-col">
        <ChatLog v-if="chatId" />
        <div v-else class="chat-empty">
          <template v-if="!store.connected">
            <div class="chat-empty-title">{{ t('Connecting to project…') }}</div>
          </template>
          <template v-else>
            <div class="chat-empty-title">
              {{ store.chats.length > 0 ? t('No chat selected') : t('No chats in this project yet') }}
            </div>
            <div class="chat-empty-sub">
              {{ t('Type, paste, or attach files below to start a new chat automatically.') }}
            </div>
            <button type="button" class="chat-empty-btn" @click="startNewChat">
              {{ t('+ New Chat') }}
            </button>
          </template>
        </div>
      </div>
    </div>
    <TaskPanel />
    <!-- A read-only surface loses the composer AND the status bar: the latter is entirely settings
         for the next turn (mode, model, temperature, reasoning, skills, tool sets), and there is no
         next turn here. What replaces them is a line saying why, so the missing composer reads as an
         answer rather than as a window that failed to finish loading. -->
    <div v-if="readOnly" id="readonly-note">{{ readOnlyReason }}</div>
    <template v-else>
      <div id="composer"><WidthRail /><div class="center-col"><Composer /></div></div>
      <!-- The settings footer folds away. It is the next turn's knobs, not the conversation, and it
           was eating the bottom of every window; the handle is what keeps it findable. -->
      <button class="chrome-handle" :title="chromeOpen ? 'Hide settings' : 'Show settings'"
              @click="toggleChrome">{{ chromeOpen ? "⌄" : "⌃" }}</button>
      <div id="chrome" :class="{ collapsed: !chromeOpen }">
        <div id="status"><StatusBar /></div>
        <div id="filters"><Filters /></div>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { t } from "../i18n";
import { computed, ref, watch } from "vue";
import ChatLog from "./ChatLog.vue";
import Composer from "./Composer.vue";
import StatusBar from "./StatusBar.vue";
import Filters from "./Filters.vue";
import WidthRail from "./WidthRail.vue";
// Mounted inline, not only registered in registry.ts — registry.ts alone only reaches a tear-off
// window opened at ?surface=taskPanel, and PLAN_20260825 wave E's whole point ("видно, что гасишь")
// needs the panel visible in the ordinary chat window, not behind a URL nobody would guess.
import TaskPanel from "./TaskPanel.vue";
import { store } from "../state/store";
import { ensureActiveChat, focusSession, peekSession } from "../state/chatSessions";
import { findChat } from "../state/chatTree";
import { provideChat } from "../state/chatContext";
import { client } from "../protocol/SplaClient";

// Folded or not is a preference of this window, not of a chat — it outlives both.
const chromeOpen = ref(localStorage.getItem("spla.chromeOpen") !== "0");
function toggleChrome() {
  chromeOpen.value = !chromeOpen.value;
  localStorage.setItem("spla.chromeOpen", chromeOpen.value ? "1" : "0");
}

const chatId = computed(() => store.currentChat);
const session = computed(() => peekSession(chatId.value));

/**
 * The two surfaces that show a conversation nobody in this window may write to, and they are read-only
 * for different reasons — see PLAN_20260903:
 *
 *  - an archived chat is a frozen snapshot; the session says so because `chat.read` filled it, and
 *    the server refuses `chat.open`/`chat.send` for it outright;
 *  - a spawned session is live, but the writer is the tool that gave the errand, not whoever is
 *    watching. That one is enforced server-side too while its run is in progress (`ChatHandlers.Send`
 *    refuses it) — this is the facade over a real rule, not a facade instead of one.
 */
const spawned = computed(() => {
  const id = chatId.value;
  return !!id && findChat(store.chats, id)?.origin === "spawned";
});
const readOnly = computed(() => !!session.value?.readOnly || spawned.value);
const readOnlyReason = computed(() =>
  spawned.value
    ? t("This session is a sub-agent's — it is driven by whoever gave it the errand, not from here.")
    : t("This chat is archived. Restore it from the chat list to write in it again."));

// Focusing is a state change (it reorders which logs are worth keeping), so it belongs in a watcher
// rather than inside the computed that reads the session.
watch(chatId, id => { if (id) focusSession(id); }, { immediate: true });

function startNewChat() {
  void ensureActiveChat().catch(() => {});
}

provideChat({
  chatId,
  session,
  send(type: string, payload: Record<string, unknown> = {}) {
    const id = chatId.value;
    if (!id) return;
    client.send(type, { chatId: id, ...payload });
  }
});
</script>

<style scoped>
.chat-surface { width: 100%; height: 100%; min-width: 0; min-height: 0; }

#readonly-note {
  padding: 8px var(--pad);
  border-top: 1px solid var(--border);
  color: var(--muted);
  font-size: 12px;
}

.chat-empty {
  margin: 48px auto;
  padding: 20px 24px;
  max-width: 460px;
  text-align: center;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  border: 1px dashed var(--border);
  border-radius: var(--radius);
  background: color-mix(in srgb, var(--panel) 55%, transparent);
}
.chat-empty-title { font-size: 15px; font-weight: 600; color: var(--text); }
.chat-empty-sub { font-size: var(--fs-sm); color: var(--muted); line-height: 1.45; }
.chat-empty-btn {
  margin-top: 4px;
  border: 1px solid var(--accent);
  background: var(--accent-soft);
  color: var(--accent);
  border-radius: var(--radius-sm);
  padding: 6px 14px;
  font-weight: 600;
}
.chat-empty-btn:hover { background: var(--accent); color: var(--accent-contrast); }
</style>
