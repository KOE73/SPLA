<!--
  The composer. Its text, its attachments and its Send/Stop state all belong to the chat it is
  editing — kept in that chat's session, so switching away and back finds the draft where it was, and
  an image attached in one chat can never be sent to another.
-->
<template>
  <div
    class="composer-drop"
    @dragenter.prevent="onDragEnter"
    @dragover.prevent="onDragOver"
    @dragleave="onDragLeave"
    @drop.prevent="onDrop"
  >
    <div v-if="dragging" class="drop-zones">
      <div
        class="drop-zone"
        :class="{ over: hoverZone === 'inline' }"
        @dragenter.prevent="hoverZone = 'inline'"
        @dragover.prevent="onZoneDragOver($event, 'inline')"
        @drop.prevent.stop="onDropZone($event, 'inline')"
      >
        <div class="drop-title">{{ t('Drop inline (into message)') }}</div>
        <div class="drop-sub">{{ t('Text goes directly into prompt; images as vision') }}</div>
      </div>
      <div
        class="drop-zone"
        :class="{ over: hoverZone === 'reference' }"
        @dragenter.prevent="hoverZone = 'reference'"
        @dragover.prevent="onZoneDragOver($event, 'reference')"
        @drop.prevent.stop="onDropZone($event, 'reference')"
      >
        <div class="drop-title">{{ t('Drop as document (attachment://)') }}</div>
        <div class="drop-sub">{{ t('Stored as chat resource; saves prompt context') }}</div>
      </div>
    </div>
    <div v-if="attachments.length" id="attachments">
      <div v-for="(img, i) in attachments" :key="i" class="thumb" :title="img.label">
        <img :src="img.url">
        <div v-if="img.label" class="thumb-label">{{ img.label }}</div>
        <button class="rm" @click="attachments.splice(i, 1)">✕</button>
      </div>
    </div>
    <div v-if="fileAttachments.length" class="file-attachments">
      <div v-for="(f, i) in fileAttachments" :key="f.name + ':' + i" class="file-chip">
        <span class="file-icon">📄</span>
        <span class="file-name" :title="`${f.name} (${f.contentType})`">{{ f.name }}</span>
        <span class="file-size">{{ formatFileSize(f.size) }}</span>
        <button
          type="button"
          class="file-mode"
          :class="{ inline: f.mode === 'inline', ref: f.mode === 'reference' }"
          :disabled="!f.isText"
          :title="f.isText ? t('Click to toggle inline / attachment://') : t('Binary files are sent as attachment:// references')"
          @click="toggleFileMode(f)"
        >{{ f.mode === 'inline' ? t('inline') : 'attachment://' }}</button>
        <button type="button" class="file-rm" @click="fileAttachments.splice(i, 1)">✕</button>
      </div>
    </div>
    <div v-if="queuedCount > 0" class="queued-chip" :title="`${queuedCount} message(s) waiting to be picked up`">
      {{ queuedCount }} queued
    </div>
    <div class="row">
      <button class="icon-btn" :title="t('Attach files or images')" @click="fileInput?.click()">+</button>
      <input ref="fileInput" type="file" multiple hidden @change="onFileInput">
      <textarea
        id="input"
        ref="textareaEl"
        v-model="text"
        rows="2"
        :placeholder="t('Message…  (Enter to send, Shift+Enter for newline, drop files or paste images)')"
        :disabled="!ready"
        @keydown.enter.exact.prevent="send"
        @input="autosize"
        @paste="onPaste"
      ></textarea>
      <button class="btn" :disabled="!ready" @click="send">{{ t('Send') }}</button>
      <button v-if="turnActive" class="btn danger" @click="stop">{{ t('Stop') }}</button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { t } from "../i18n";
import { computed, nextTick, onUnmounted, ref, watch } from "vue";
import { client } from "../protocol/SplaClient";
import { store } from "../state/store";
import { uiBus } from "../state/uiBus";
import { useChat } from "../state/chatContext";
import { addLocalUserMessage, type ChatSession } from "../state/chatSessions";
import type { DraftFileAttachment, FileAttachmentDto, FileAttachmentMode } from "../protocol/types";
import { formatFileSize, imageExtensionMime, isImageFile, readFilePayload } from "../util/files";

const chat = useChat();
const fileInput = ref<HTMLInputElement>();
const textareaEl = ref<HTMLTextAreaElement>();

/** Draft and attachments live in the session; an absent session simply has nothing to edit. */
const text = computed({
  get: () => chat.session.value?.draft ?? "",
  set: v => { if (chat.session.value) chat.session.value.draft = v; }
});
const attachments = computed(() => chat.session.value?.attachments ?? []);
const fileAttachments = computed(() => chat.session.value?.fileAttachments ?? []);

// The server is the source of truth for "a turn is running": chat.opened carries it, so a window
// attaching mid-turn shows Stop. Sending no longer implies a turn starts — a message sent while one
// is already running just queues (PLAN_20260825 wave D) — so this composer stays open for typing and
// sending regardless of turnActive; only the connection/session state below gates it.
const turnActive = computed(() => !!chat.session.value?.turnActive);
const ready = computed(() => store.connected && !!chat.session.value);

// Messages enqueued but not yet picked up by a turn are those with kind="user" and no msgId yet.
// Per-item cancel is a known future gap — the server has no retraction capability yet.
const queuedCount = computed(() => {
  const items = chat.session.value?.items ?? [];
  return items.filter(i => i.kind === "user" && !i.msgId).length;
});

// ── Growing input ────────────────────────────────────────────────────────────
// Two rows for a one-liner, up to 16, then it scrolls. Chromium does this from CSS alone
// (`field-sizing: content` + max-height in #input), so the manual path below only runs where that
// property is missing — and only on input/paste/programmatic set, never on a timer.
const MAX_ROWS = 16;
const cssHandlesIt = typeof CSS !== "undefined" && CSS.supports?.("field-sizing", "content");

function autosize() {
  if (cssHandlesIt) return;
  const el = textareaEl.value;
  if (!el) return;
  const cs = getComputedStyle(el);
  const line = parseFloat(cs.lineHeight) || 20;
  const chrome = el.offsetHeight - el.clientHeight            // borders
    + parseFloat(cs.paddingTop) + parseFloat(cs.paddingBottom);
  el.style.height = "auto";                                   // shrink first, or it only ever grows
  el.style.height = Math.min(el.scrollHeight, line * MAX_ROWS + chrome) + "px";
}

/** Back to two rows — after a send, and whenever the text is replaced from outside. */
function resetSize() {
  const el = textareaEl.value;
  if (el && !cssHandlesIt) el.style.height = "";
}

// A different chat means a different draft, and therefore a different height.
watch(() => chat.chatId.value, () => nextTick(() => { resetSize(); autosize(); }));

const INLINE_AUTO_MAX_BYTES = 32 * 1024;

function addImageFile(file: File, target: ChatSession | undefined) {
  if (!target) return;
  const reader = new FileReader();
  const label = file.name && !/^image\.\w+$/i.test(file.name) ? file.name : undefined;
  reader.onload = () => {
    let url = reader.result as string;
    if (!file.type) {
      url = url.replace(/^data:[^;,]*/, `data:${imageExtensionMime(file.name)}`);
    }
    target.attachments.push({ url, label });
  };
  reader.readAsDataURL(file);
}

async function addDocumentFile(file: File, target: ChatSession | undefined, requestedMode?: FileAttachmentMode) {
  if (!target) return;
  const payload = await readFilePayload(file);
  let mode: FileAttachmentMode = "reference";
  if (payload.isText) {
    mode = requestedMode ?? (payload.bytes.length <= INLINE_AUTO_MAX_BYTES ? "inline" : "reference");
  }
  target.fileAttachments.push({
    name: payload.name,
    contentType: payload.contentType,
    contentBase64: payload.contentBase64,
    size: payload.bytes.length,
    isText: payload.isText,
    mode,
  });
}

function addPickedFiles(files: FileList | File[], modeHint?: FileAttachmentMode) {
  // Capture target chat now: reading is async and the user can switch chats before it finishes.
  const target = chat.session.value;
  for (const f of files) {
    if (isImageFile(f) && modeHint !== "reference") {
      addImageFile(f, target);
    } else {
      void addDocumentFile(f, target, modeHint);
    }
  }
}

function toggleFileMode(f: DraftFileAttachment) {
  if (!f.isText) return;
  f.mode = f.mode === "inline" ? "reference" : "inline";
}

function onFileInput(e: Event) {
  const input = e.target as HTMLInputElement;
  if (input.files) addPickedFiles(input.files);
  input.value = "";
}
// ── Drag & drop ──────────────────────────────────────────────────────────────
// A file dragged over a child element fires dragleave on the parent, so a plain boolean would
// flicker; counting enter/leave pairs is what actually tracks "still inside".
const dragDepth = ref(0);
const hoverZone = ref<FileAttachmentMode | null>(null);
const dragging = computed(() => dragDepth.value > 0);

/** Only a drag that actually carries files is ours — dragging selected text over it is not. */
function hasFiles(e: DragEvent) {
  return [...(e.dataTransfer?.items || [])].some(i => i.kind === "file")
    || !!e.dataTransfer?.types.includes("Files");
}
function extractDroppedFiles(dt: DataTransfer | null): File[] {
  let files: File[] = [...(dt?.files || [])];
  if (!files.length) {
    files = [...(dt?.items || [])]
      .filter(i => i.kind === "file")
      .map(i => i.getAsFile())
      .filter((f): f is File => !!f);
  }
  return files;
}
function onDragEnter(e: DragEvent) { if (hasFiles(e)) dragDepth.value++; }
function onDragOver(e: DragEvent) {
  if (hasFiles(e) && e.dataTransfer) e.dataTransfer.dropEffect = "copy";
}
function onZoneDragOver(e: DragEvent, zone: FileAttachmentMode) {
  hoverZone.value = zone;
  onDragOver(e);
}
function onDragLeave() {
  if (dragDepth.value > 0) dragDepth.value--;
  if (dragDepth.value === 0) hoverZone.value = null;
}
function onDrop(e: DragEvent) {
  const modeHint = hoverZone.value ?? undefined;
  dragDepth.value = 0;
  hoverZone.value = null;
  const files = extractDroppedFiles(e.dataTransfer);
  if (files.length) addPickedFiles(files, modeHint);
}
function onDropZone(e: DragEvent, zone: FileAttachmentMode) {
  dragDepth.value = 0;
  hoverZone.value = null;
  const files = extractDroppedFiles(e.dataTransfer);
  if (files.length) addPickedFiles(files, zone);
}

// A miss — a file dropped anywhere else in the window — would otherwise navigate the whole client
// away to that file. Swallow it instead; the drop still only lands where a handler above takes it.
function swallow(e: DragEvent) { if (hasFiles(e)) e.preventDefault(); }
document.addEventListener("dragover", swallow);
document.addEventListener("drop", swallow);
onUnmounted(() => {
  document.removeEventListener("dragover", swallow);
  document.removeEventListener("drop", swallow);
});

function onPaste(e: ClipboardEvent) {
  const imgs = [...(e.clipboardData?.items || [])]
    .filter(i => i.type.startsWith("image/"))
    .map(i => i.getAsFile())
    .filter((f): f is File => !!f);
  if (imgs.length) { e.preventDefault(); addPickedFiles(imgs); }
}

/** `/compact` is a client-side command, never a message to the model — see
 *  `docs/adr/ADR_20260911-3_agent_compaction.md` §2.6. Matched exactly (optionally trailing
 *  whitespace) so a message that merely starts with the word still sends as ordinary text. */
function tryCompactCommand(text: string): boolean {
  if (text.trim() !== "/compact") return false;
  chat.send("chat.compact");
  return true;
}

function send() {
  const s = chat.session.value;
  if (!s) return;
  const text = s.draft.trim();
  if (!text && !s.attachments.length && !s.fileAttachments.length) return;

  if (!s.attachments.length && !s.fileAttachments.length && tryCompactCommand(text)) {
    s.draft = "";
    nextTick(() => { resetSize(); textareaEl.value?.focus(); });
    return;
  }

  const images = s.attachments.slice();
  const draftFiles = s.fileAttachments.slice();
  const optimisticFiles: FileAttachmentDto[] | undefined = draftFiles.length
    ? draftFiles.map(f => ({
        name: f.name,
        uri: `attachment://chat/${f.name}`,
        contentType: f.contentType || "application/octet-stream",
        size: f.size,
        mode: f.mode,
      }))
    : undefined;
  const wireFiles = draftFiles.map(f => ({
    name: f.name,
    contentType: f.contentType,
    contentBase64: f.contentBase64,
    mode: f.mode,
  }));

  addLocalUserMessage(s, text, images, optimisticFiles);
  s.draft = "";
  s.attachments = [];
  s.fileAttachments = [];
  chat.send("chat.send", {
    text,
    images,
    ...(wireFiles.length ? { files: wireFiles } : {}),
  });
  nextTick(() => { resetSize(); textareaEl.value?.focus(); });
}

function stop() {
  const id = chat.chatId.value;
  if (id) client.send("cancel", null, { chatId: id });
}

// Rewind pulls the removed user message back into the composer for editing.
const offComposerSet = uiBus.on("composer.set", p => {
  if (chat.session.value) chat.session.value.draft = (p as { text: string }).text;
  nextTick(() => { resetSize(); autosize(); textareaEl.value?.focus(); });
});

// The input becoming usable again is the moment to put the caret back in it.
watch(ready, on => { if (on) nextTick(() => textareaEl.value?.focus()); });

onUnmounted(offComposerSet);
</script>

<style scoped>
/* The wrapper only exists to catch the drag; it must keep the layout #composer > .center-col gave. */
.composer-drop { display: flex; flex-direction: column; gap: var(--sp-2); position: relative; }
.drop-zones {
  position: absolute;
  inset: 0;
  z-index: 5;
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  padding: 6px;
  background: color-mix(in srgb, var(--bg) 88%, transparent);
  border-radius: var(--radius);
}
.drop-zone {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 8px 12px;
  border: 2px dashed var(--border);
  border-radius: var(--radius);
  background: var(--elevated);
  color: var(--text);
  gap: 2px;
  transition: border-color .12s, background-color .12s;
}
.drop-zone.over {
  border-color: var(--accent);
  background: var(--accent-soft);
}
.drop-title { font-size: var(--fs-sm); font-weight: 600; }
.drop-sub { font-size: var(--fs-xs); color: var(--muted); }
.file-attachments {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.file-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 3px 6px;
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  background: var(--elevated);
  font-size: var(--fs-xs);
  max-width: 100%;
}
.file-name {
  font-weight: 500;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  max-width: 180px;
}
.file-size { color: var(--muted); }
.file-mode {
  border: 1px solid var(--border);
  border-radius: 999px;
  padding: 1px 6px;
  font-size: 11px;
  background: var(--bg);
  color: var(--text);
  cursor: pointer;
}
.file-mode.inline { border-color: var(--accent); color: var(--accent); }
.file-mode:disabled { opacity: .7; cursor: not-allowed; }
.file-rm {
  border: 0;
  background: transparent;
  color: var(--muted);
  cursor: pointer;
  padding: 0 3px;
}
.file-rm:hover { color: var(--text); }
.queued-chip {
  font-size: var(--fs-xs);
  color: var(--muted);
  border: 1px solid var(--border);
  background: var(--bg-2, color-mix(in srgb, var(--text) 4%, transparent));
  border-radius: 999px;
  padding: 2px 8px;
  margin: 4px 10px 0 10px;
  display: inline-block;
}
</style>
