<template>
  <div class="docs-panel">
    <div class="docs-section">
      <div class="docs-header">
        <span class="docs-title">{{ t('Chat documents') }}</span>
        <span v-if="!store.connected" class="docs-hint">{{ t('Connecting to project…') }}</span>
        <button v-else class="btn-mini" @click="pickUpload('chat')">+ {{ t('Upload') }}</button>
      </div>
      <div
        v-if="store.connected"
        class="docs-drop"
        @dragover.prevent
        @drop.prevent="onDrop($event, 'chat')"
      >
        <div v-if="!chatDocs.length" class="docs-empty">{{ chatId ? t('No documents in this chat yet. Drop files here.') : t('Drop files here to start a new chat with them.') }}</div>
        <div v-for="doc in chatDocs" :key="doc.uri" class="doc-row">
          <div class="doc-main">
            <span class="doc-name" :title="doc.uri">{{ doc.name }}</span>
            <span class="doc-meta">{{ formatFileSize(doc.size) }} · {{ doc.uri }}</span>
          </div>
          <div class="doc-actions">
            <button class="btn-mini" :title="t('Insert attachment:// URI into message')" @click="insertUri(doc.uri)">↩</button>
            <a class="btn-mini" :href="doc.url" :download="doc.name" :title="t('Download')">⬇</a>
            <button class="btn-mini danger" :title="t('Delete')" @click="removeDoc('chat', doc)">✕</button>
          </div>
        </div>
      </div>
    </div>

    <div class="docs-section">
      <div class="docs-header">
        <span class="docs-title">{{ t('Project documents') }}</span>
        <button class="btn-mini" @click="pickUpload('project')">+ {{ t('Upload') }}</button>
      </div>
      <div
        class="docs-drop"
        @dragover.prevent
        @drop.prevent="onDrop($event, 'project')"
      >
        <div v-if="!projectDocs.length" class="docs-empty">{{ t('No project documents yet. Drop shared files here.') }}</div>
        <div v-for="doc in projectDocs" :key="doc.uri" class="doc-row">
          <div class="doc-main">
            <span class="doc-name" :title="doc.uri">{{ doc.name }}</span>
            <span class="doc-meta">{{ formatFileSize(doc.size) }} · {{ doc.uri }}</span>
          </div>
          <div class="doc-actions">
            <button class="btn-mini" :title="t('Insert attachment:// URI into message')" @click="insertUri(doc.uri)">↩</button>
            <a class="btn-mini" :href="doc.url" :download="doc.name" :title="t('Download')">⬇</a>
            <button class="btn-mini danger" :title="t('Delete')" @click="removeDoc('project', doc)">✕</button>
          </div>
        </div>
      </div>
    </div>

    <div v-if="error" class="docs-error">{{ error }}</div>
    <input ref="fileInput" type="file" multiple hidden @change="onFileInput">
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { t } from "../i18n";
import { client } from "../protocol/SplaClient";
import type { AttachmentItemDto, AttachmentsResultPayload } from "../protocol/types";
import { store } from "../state/store";
import { ensureActiveChat, sessionFor } from "../state/chatSessions";
import { formatFileSize, readFilePayload } from "../util/files";

const chatId = computed(() => store.currentChat);
const chatDocs = ref<AttachmentItemDto[]>([]);
const projectDocs = ref<AttachmentItemDto[]>([]);
const error = ref("");
const fileInput = ref<HTMLInputElement>();
const uploadScope = ref<"chat" | "project">("chat");

function applyResult(res: AttachmentsResultPayload) {
  chatDocs.value = res.chat || [];
  projectDocs.value = res.project || [];
  error.value = res.error || "";
}

async function refresh() {
  if (!store.connected) return;
  try {
    const res = await client.invoke<AttachmentsResultPayload>("attachments.list", {
      chatId: chatId.value || undefined,
      scope: "all",
    });
    applyResult(res);
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e);
  }
}

function pickUpload(scope: "chat" | "project") {
  uploadScope.value = scope;
  fileInput.value?.click();
}

async function uploadFiles(files: FileList | File[], scope: "chat" | "project") {
  let targetChatId = chatId.value;
  if (scope === "chat" && !targetChatId) {
    try {
      targetChatId = (await ensureActiveChat()).chatId;
    } catch (e) {
      error.value = e instanceof Error ? e.message : String(e);
      return;
    }
  }
  for (const file of files) {
    try {
      const payload = await readFilePayload(file);
      const res = await client.invoke<AttachmentsResultPayload>("attachments.put", {
        chatId: scope === "chat" ? targetChatId || undefined : undefined,
        scope,
        name: payload.name,
        contentType: payload.contentType,
        contentBase64: payload.contentBase64,
      });
      applyResult(res);
    } catch (e) {
      error.value = e instanceof Error ? e.message : String(e);
    }
  }
}

function onFileInput(e: Event) {
  const input = e.target as HTMLInputElement;
  if (input.files?.length) void uploadFiles(input.files, uploadScope.value);
  input.value = "";
}

function onDrop(e: DragEvent, scope: "chat" | "project") {
  const files = [...(e.dataTransfer?.files || [])];
  if (files.length) void uploadFiles(files, scope);
}

async function removeDoc(scope: "chat" | "project", doc: AttachmentItemDto) {
  try {
    const res = await client.invoke<AttachmentsResultPayload>("attachments.delete", {
      chatId: scope === "chat" ? chatId.value || undefined : undefined,
      scope,
      file: doc.file,
    });
    applyResult(res);
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e);
  }
}

async function insertUri(uri: string) {
  const id = chatId.value;
  if (!id && !store.connected) {
    navigator.clipboard?.writeText(uri).catch(() => {});
    return;
  }
  try {
    const s = id ? sessionFor(id) : await ensureActiveChat();
    const sep = s.draft && !/\s$/.test(s.draft) ? " " : "";
    s.draft = s.draft + sep + uri + " ";
  } catch {
    navigator.clipboard?.writeText(uri).catch(() => {});
  }
}

const offUser = client.on("user.message", () => { void refresh(); });
const offTurn = client.on("turn.complete", () => { void refresh(); });
const offProject = client.on("project.context", () => { void refresh(); });

watch([chatId, () => store.connected], () => { void refresh(); }, { immediate: true });
onMounted(() => { void refresh(); });
onUnmounted(() => { offUser(); offTurn(); offProject(); });
</script>

<style scoped>
.docs-panel {
  display: flex;
  flex-direction: column;
  gap: 14px;
  padding: 12px;
  height: 100%;
  overflow-y: auto;
}
.docs-section { display: flex; flex-direction: column; gap: 6px; }
.docs-header { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
.docs-title { font-size: var(--fs-sm); font-weight: 600; }
.docs-hint, .docs-empty { font-size: var(--fs-xs); color: var(--muted); padding: 6px 0; }
.docs-drop {
  border: 1px dashed var(--border);
  border-radius: var(--radius);
  padding: 8px;
  background: var(--bg);
  display: flex;
  flex-direction: column;
  gap: 6px;
}
.doc-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 4px 6px;
  border-radius: var(--radius-sm);
  background: var(--elevated);
}
.doc-main { min-width: 0; display: flex; flex-direction: column; }
.doc-name { font-size: var(--fs-xs); font-weight: 500; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.doc-meta { font-size: 11px; color: var(--muted); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.doc-actions { display: flex; gap: 4px; flex-shrink: 0; }
.btn-mini {
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  background: var(--bg);
  color: var(--text);
  font-size: 11px;
  padding: 2px 7px;
  cursor: pointer;
  text-decoration: none;
}
.btn-mini:hover { border-color: var(--accent); }
.btn-mini.danger:hover { border-color: var(--danger); color: var(--danger); }
.docs-error { font-size: var(--fs-xs); color: var(--danger); }
</style>
