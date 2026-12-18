<template>
  <div class="picker-overlay" @click.self="close">
    <div class="picker-panel">
      <div class="picker-header">
        <b>{{ t('Projects') }}</b>
        <button class="x" :title="t('Close')" @click="close">✕</button>
      </div>

      <div class="picker-list">
        <div v-if="loading" class="picker-empty">{{ t('Loading…') }}</div>
        <div v-else-if="store.projects.length === 0" class="picker-empty">{{ t('No known projects yet.') }}</div>
        <ProjectListItem
          v-for="p in store.projects"
          :key="p.id"
          :project="p"
          :active="p.id === store.currentProjectId"
          @select="select"
        />
      </div>

      <div v-if="error" class="picker-error">{{ error }}</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { t } from "../i18n";
import { onMounted, ref } from "vue";
import { client } from "../protocol/SplaClient";
import { store } from "../state/store";
import { setCurrentProject } from "../state/project";
import { forgetAllSessions } from "../state/chatSessions";
import type { ProjectContextPayload, ProjectListResultPayload } from "../protocol/types";
import ProjectListItem from "./ProjectListItem.vue";

const emit = defineEmits<{ close: [] }>();
const loading = ref(true);
const error = ref<string | null>(null);

onMounted(async () => {
  try {
    const result = await client.invoke<ProjectListResultPayload>("project.recent");
    store.projects = result.projects || [];
  } finally {
    loading.value = false;
  }
});

function close() { emit("close"); }

/** Opens the project (building its runtime on first touch — cheap to repeat) and re-focuses the
 * whole sidebar/chat area on it. No new connection needed — same socket, the server just rebinds
 * the connection's current project (see AgentRuntimeRegistry/ClientConnection.Resolve). */
async function select(projectId: string) {
  try {
    const ctx = await client.invoke<ProjectContextPayload>("project.open", { projectId });
    applyContext(ctx);
  } catch (e) {
    error.value = "Failed to open project: " + e;
    console.error(error.value);
  }
}

function applyContext(ctx: ProjectContextPayload) {
  setCurrentProject(ctx.projectId, ctx.projectName);
  store.workspacePath = ctx.workspacePath ?? null;
  if (ctx.theme) store.theme = ctx.theme;
  store.currentChat = null;
  store.chats = [];
  forgetAllSessions();   // the other project's chats are not reachable from here
  client.send("chat.list", null);
  close();
}
</script>

<style scoped>
.picker-overlay {
  position: fixed;
  inset: 0;
  background: color-mix(in srgb, black 35%, transparent);
  display: flex;
  align-items: flex-start;
  justify-content: flex-start;
  z-index: 50;
}
.picker-panel {
  margin: 44px 0 0 8px;
  width: 300px;
  max-height: min(70vh, 480px);
  display: flex;
  flex-direction: column;
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: var(--radius);
  box-shadow: 0 8px 24px color-mix(in srgb, black 25%, transparent);
  overflow: hidden;
}
.picker-header {
  display: flex;
  align-items: center;
  padding: 8px 10px;
  border-bottom: 1px solid var(--border);
  font-size: var(--fs-sm);
}
.picker-header b { flex: 1; }
.picker-header .x {
  background: transparent;
  border: none;
  color: var(--muted);
  cursor: pointer;
  font-size: var(--fs-sm);
}
.picker-header .x:hover { color: var(--danger); }

.picker-list { overflow: auto; flex: 1; }
.picker-empty { padding: 12px 10px; color: var(--muted); font-size: var(--fs-sm); }
.picker-error { padding: 8px 10px; color: var(--danger); font-size: var(--fs-sm); border-top: 1px solid var(--border); }

.picker-footer { border-top: 1px solid var(--border); padding: 6px; }
.btn-new-project {
  width: 100%;
  background: transparent;
  border: 1px dashed var(--border);
  border-radius: var(--radius-sm);
  color: var(--text);
  font-size: var(--fs-sm);
  padding: 6px 8px;
  cursor: pointer;
}
.btn-new-project:hover { background: var(--accent-soft); color: var(--accent); border-color: var(--accent); }

.create-form { display: flex; flex-direction: column; gap: 6px; }
.create-input {
  width: 100%;
  box-sizing: border-box;
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  color: var(--text);
  font-size: var(--fs-sm);
  padding: 6px 8px;
}
.create-input:focus { outline: none; border-color: var(--accent); }
.create-actions { display: flex; justify-content: flex-end; gap: 6px; }
.create-cancel, .create-ok {
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  font-size: var(--fs-sm);
  padding: 5px 10px;
  cursor: pointer;
  background: transparent;
  color: var(--text);
}
.create-ok { background: var(--accent); color: var(--accent-contrast, #fff); border-color: var(--accent); }
.create-ok:disabled { opacity: 0.5; cursor: default; }
.create-cancel:hover { border-color: var(--danger); color: var(--danger); }
</style>
