<template>
  <!-- The project lives in ProjectBar at the foot of this column now, not in this header: it is
       connection state, and repeating it here only stole width from the chat controls. -->
  <div class="sidebar-header">
    <div class="nav-tabs">
      <button
        class="nav-tab"
        :title="t('Chats')"
        @click="openPanel('chat')"
      >💬</button>
      <button
        class="nav-tab"
        :title="t('Project files')"
        @click="openPanel('workspace')"
      >◫</button>
      <button
        class="nav-tab"
        :title="t('Documents')"
        @click="openPanel('documents')"
      >📎</button>
      <button
        class="nav-tab"
        :title="t('Active sessions')"
        @click="openPanel('sessions')"
      >🗂</button>
    </div>
    <div class="new-split">
      <button class="btn-new" @click="newChat">{{ t('+ New') }}</button>
      <button
        class="btn-new-role"
        :disabled="!activeRoles.length"
        :title="activeRoles.length ? t('New chat with a role') : t('No active roles')"
        @click.stop="toggleRoleMenu"
      >▾</button>
      <div v-if="roleMenuOpen" class="role-menu" @click.stop>
        <div
          v-for="r in activeRoles" :key="r.name"
          class="role-menu-item"
          @click="newChatWithRole(r.name)"
        >{{ r.name }}</div>
      </div>
    </div>
  </div>

  <!-- Chat list — shown in both layouts so the user can switch chats while browsing files -->
  <div id="chats">
    <!-- Aggregate status indicator: if any chat is waiting (needs attention), show that; else if any
         is working (busy), show that. This lets the user notice activity even when the list is scrolled
         out of view. Clicking it scrolls to / selects the first chat in that state. -->
    <div v-if="aggregateState" class="status-line" :class="`aggregate-${aggregateState}`" @click="scrollToState">
      <span :title="aggregateLabel">●</span>
      <span class="label">{{ aggregateLabel }}</span>
    </div>

    <ChatListItem
      v-for="chat in store.chats"
      :key="chat.id"
      :chat="chat"
      :active="chat.id === store.currentChat"
      @select="onChatClick"
      @rename="rename"
      @delete="remove"
      @archive="archive"
      @open-window="openInWindow"
    />

    <!-- Archived chats — toggled from the status bar (ProjectBar), session-only. Rendered below the
         normal list rather than interleaved, so an active chat's position never shifts as things get
         archived/restored. -->
    <template v-if="store.showArchivedChats">
      <div class="archived-header">{{ t('Archived') }}</div>
      <ChatListItem
        v-for="chat in store.archivedChats"
        :key="chat.id"
        :chat="chat"
        :active="chat.id === store.currentChat"
        archived
        @select="onArchivedClick"
        @restore="restore"
        @delete-permanently="removePermanently"
      />
      <div v-if="!store.archivedChats.length" class="archived-empty">{{ t('No archived chats.') }}</div>
    </template>
  </div>

  <!-- Project/server status bar, pinned under the chat list. Nothing chat-scoped goes in here. -->
  <ProjectBar />

  <ProjectPicker v-if="store.projectPickerOpen" @close="store.projectPickerOpen = false" />
</template>

<script setup lang="ts">
import { t } from "../i18n";
import { computed, onUnmounted, ref, watch } from "vue";
import { client } from "../protocol/SplaClient";
import { store } from "../state/store";
import type { ChatSummary, RoleEditDto } from "../protocol/types";
import ChatListItem from "./ChatListItem.vue";
import ProjectPicker from "./ProjectPicker.vue";
import ProjectBar from "./ProjectBar.vue";
import { openPanel, openChatWindow } from "../dock/dockController";
import { forgetSession, openChat } from "../state/chatSessions";
import { collectSpawned } from "../state/chatTree";

const offList = client.on("chat.list.result", p => { store.chats = p.chats || []; });
const offArchivedList = client.on("chat.archived.list.result", p => { store.archivedChats = p.chats || []; });
onUnmounted(offList);
onUnmounted(offArchivedList);

// The toggle lives in ProjectBar (bottom status bar), but only ChatList knows when to actually fetch
// the archived list — no point asking while the section is collapsed. Fetch once on every rising edge.
watch(() => store.showArchivedChats, shown => { if (shown) client.send("chat.archived.list"); });

// ── ui.auto_open_subagents: pop a window for a spawned session the moment it appears ─────────────
// Off by default (ADR_20260827-2 §2.5: "a backend that opens windows by itself is not what anyone
// expects"). ChatList is the one place mounted for the whole life of the window, so it is where a
// NEW spawned chat is first noticed — every id already present the first time store.chats fills in
// is history, not an arrival, and must never trigger a window of its own.
const seenSpawnedIds = new Set<string>();
let seededSpawnedIds = false;

watch(() => store.chats, list => {
  const spawned = collectSpawned(list);
  if (!seededSpawnedIds) {
    seededSpawnedIds = true;
    for (const c of spawned) seenSpawnedIds.add(c.id);
    return;
  }
  for (const c of spawned) {
    if (seenSpawnedIds.has(c.id)) continue;
    seenSpawnedIds.add(c.id);
    if (store.autoOpenSubagents) openChatWindow(c.id, c.title || c.as || c.id);
  }
}, { deep: true });

const chatsContainerRef = ref<HTMLElement>();

function newChat() { client.send("chat.new", { title: null }); }

// ── Role picker on the split "+ New" button ────────────────────────────────────────────
// Fetched local to this component rather than a shared store: today ChatList is the only
// surface that needs the ACTIVE role list outside Settings, and Settings already owns the
// full roles.get/roles.result round trip for its own editor. If a third surface needs the
// list, that is the point to promote it into a shared store instead of duplicating this.
const roleMenuOpen = ref(false);
const activeRoles = ref<RoleEditDto[]>([]);

const offRoles = client.on("roles.result", p => {
  activeRoles.value = (p.roles || []).filter(r => r.active);
});
onUnmounted(offRoles);

// Ask on connect, not on the first click: the ▾ half of the button is hidden while the list is
// empty, so waiting for a click left it invisible until some other surface (Settings) happened to
// fetch the roles. Re-asking on every "conn" also keeps the list right across a reconnect.
const offRolesConn = client.on("conn", c => { if (c.on) client.send("roles.get"); });
onUnmounted(offRolesConn);
if (store.connected) client.send("roles.get");

function toggleRoleMenu() {
  roleMenuOpen.value = !roleMenuOpen.value;
  if (roleMenuOpen.value) client.send("roles.get");
}

function closeRoleMenu() { roleMenuOpen.value = false; }
document.addEventListener("click", closeRoleMenu);
onUnmounted(() => document.removeEventListener("click", closeRoleMenu));

function newChatWithRole(role: string) {
  client.send("chat.new", { title: null, role });
  roleMenuOpen.value = false;
}

function onChatClick(chatId: string) {
  openChat(chatId);
  openPanel("chat");
}

// An archived chat is read, not opened. `chat.open` refuses it on purpose (the server stopped
// resurrecting archived chats on 2026-09-03), so the archived section asks for the history instead —
// which the surface then shows without a composer. Setting currentChat here rather than waiting for
// the answer is what `chat.opened` does through main.ts; the read answer carries no such convention.
function onArchivedClick(chatId: string) {
  store.currentChat = chatId;
  client.send("chat.read", { chatId });
  openPanel("chat");
}

function rename(chat: ChatSummary) {
  const nt = prompt("Rename chat", chat.title || "");
  if (nt) client.send("chat.rename", { chatId: chat.id, title: nt });
}

function remove(chatId: string) {
  if (!confirm("Delete this chat?")) return;
  client.send("chat.delete", { chatId });
  forgetSession(chatId);
  if (chatId === store.currentChat) store.currentChat = null;
}

function archive(chatId: string) {
  client.send("chat.archive", { chatId });
  forgetSession(chatId);   // the runtime is closed server-side; drop any local session for it too
  if (chatId === store.currentChat) store.currentChat = null;
}

function openInWindow(chat: ChatSummary) {
  openChatWindow(chat.id, chat.title || chat.as || chat.id);
}

function restore(chatId: string) {
  client.send("chat.unarchive", { chatId });
}

function removePermanently(chatId: string) {
  if (!confirm("Permanently delete this archived chat? This cannot be undone.")) return;
  client.send("chat.delete", { chatId });
  forgetSession(chatId);
  if (chatId === store.currentChat) store.currentChat = null;
}

// Compute the aggregate state for the indicator. Priority: waiting > working > (nothing).
// This tells the user at a glance if there's something demanding attention or if work is in flight.
const aggregateState = computed(() => {
  const hasWaiting = store.chats.some(c => c.state === "waiting");
  if (hasWaiting) return "waiting";
  const hasWorking = store.chats.some(c => c.state === "working");
  if (hasWorking) return "working";
  return null;
});

// User-facing label for the aggregate indicator.
const aggregateLabel = computed(() => {
  if (aggregateState.value === "waiting") return t("Someone is waiting");
  if (aggregateState.value === "working") return t("Work in progress");
  return "";
});

// Click handler: select the first chat in the current state and bring it into view.
function scrollToState() {
  if (!aggregateState.value) return;
  const target = store.chats.find(c => c.state === aggregateState.value);
  if (target) {
    onChatClick(target.id);
  }
}
</script>

<style scoped>
/* ── Sidebar header (div, not header — avoids #sidebar header global rule) ────── */
.sidebar-header {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px var(--pad);
  border-bottom: 1px solid var(--border);
  background: var(--panel);
  flex-shrink: 0;
}

/* ── Nav tabs (💬 / ◫) ───────────────────────────────────────────────────────── */
.nav-tabs {
  display: flex;
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  overflow: hidden;
  flex-shrink: 0;
}

.nav-tab {
  background: transparent;
  border: none;
  padding: 3px 8px;
  font-size: 14px;
  line-height: 1;
  cursor: pointer;
  color: var(--muted);
  transition: background 0.1s;
}
.nav-tab:hover:not(.active) {
  background: color-mix(in srgb, var(--text) 6%, transparent);
}
.nav-tab.active {
  background: var(--accent-soft);
  color: var(--accent);
}

/* ── New chat button ─────────────────────────────────────────────────────────── */
.btn-new {
  margin-left: auto;
  background: transparent;
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  color: var(--text);
  font-size: var(--fs-sm);
  padding: 3px 8px;
  cursor: pointer;
  white-space: nowrap;
  flex-shrink: 0;
}
.btn-new:hover { background: var(--accent-soft); color: var(--accent); border-color: var(--accent); }

/* ── Split "+ New" button: main part unchanged, narrow ▾ part opens the role menu ───────── */
.new-split { margin-left: auto; position: relative; display: flex; flex-shrink: 0; }
.new-split .btn-new { margin-left: 0; border-radius: var(--radius-sm) 0 0 var(--radius-sm); border-right: none; }
.btn-new-role {
  background: transparent;
  border: 1px solid var(--border);
  border-radius: 0 var(--radius-sm) var(--radius-sm) 0;
  color: var(--text);
  font-size: var(--fs-sm);
  padding: 3px 5px;
  cursor: pointer;
}
.btn-new-role:disabled { opacity: 0.4; cursor: default; }
.btn-new-role:not(:disabled):hover { background: var(--accent-soft); color: var(--accent); border-color: var(--accent); }
.role-menu {
  position: absolute;
  top: 100%;
  right: 0;
  margin-top: 2px;
  min-width: 120px;
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.2);
  z-index: 20;
}
.role-menu-item {
  padding: var(--sp-2) var(--sp-3);
  font-size: var(--fs-sm);
  cursor: pointer;
  white-space: nowrap;
}
.role-menu-item:hover { background: var(--accent-soft); color: var(--accent); }

/* ── Aggregate status indicator ────────────────────────────────────────────────── */
/* Pinned at the top of the chat list when any chat has activity. Gives users at-a-glance
   visibility of waiting (demands attention) or working (in progress) states. Clicking it
   jumps to / selects the first chat in that state. Each style has distinct visuals:
   waiting — urgent accent pulse; working — subtle quiet pulse. */
.status-line {
  padding: 6px 10px;
  border-bottom: 1px solid color-mix(in srgb, var(--border) 40%, transparent);
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: var(--fs-xs);
  cursor: pointer;
  flex-shrink: 0;
  user-select: none;
}
.status-line:hover { background: color-mix(in srgb, var(--text) 6%, transparent); }
.status-line span:first-child { font-size: 6px; }
.status-line.aggregate-waiting span:first-child {
  color: var(--danger);
  animation: status-waiting-pulse 0.8s ease-in-out infinite;
}
@keyframes status-waiting-pulse { 0%, 100% { opacity: 1; } 50% { opacity: .5; } }
.status-line.aggregate-waiting .label { color: var(--danger); font-weight: 600; }
.status-line.aggregate-working span:first-child {
  color: var(--accent);
  animation: status-working-pulse 1.6s ease-in-out infinite;
}
@keyframes status-working-pulse { 0%, 100% { opacity: .35; } 50% { opacity: 1; } }
.status-line.aggregate-working .label { color: var(--accent); }
.status-line .label { flex: 1; }

/* ── Archived chats section ──────────────────────────────────────────────────── */
.archived-header {
  padding: 6px 10px 2px;
  font-size: var(--fs-xs);
  color: var(--muted);
  text-transform: uppercase;
  letter-spacing: 0.04em;
  opacity: 0.7;
}
.archived-empty {
  padding: 4px 10px 8px;
  font-size: var(--fs-xs);
  color: var(--muted);
  opacity: 0.6;
}
</style>
