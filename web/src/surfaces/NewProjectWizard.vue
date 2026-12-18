<template>
  <div class="wizard">
    <div class="wiz-head">
      <h2>{{ t('New Project') }}</h2>
      <div class="wiz-steps">
        <span
          v-for="(label, idx) in stepLabels"
          :key="idx"
          class="wiz-step"
          :class="{ active: step === idx + 1, done: step > idx + 1 }"
        >
          {{ idx + 1 }}. {{ label }}
        </span>
      </div>
    </div>

    <div v-if="loadingCatalog" class="wiz-body wiz-loading">{{ t('Loading…') }}</div>

    <div v-else class="wiz-body">
      <!-- Step 1: Name and folder -->
      <div v-if="step === 1" class="wiz-pane">
        <label class="wiz-field">
          <span class="wiz-label">{{ t('Project name') }}</span>
          <input
            v-model="name"
            class="wiz-input"
            :placeholder="t('MyProject')"
            spellcheck="false"
            autofocus
          >
        </label>

        <div class="wiz-field">
          <span class="wiz-label">{{ t('Folder') }}</span>
          <div class="wiz-folder-row">
            <input
              v-model="directory"
              class="wiz-input"
              :placeholder="t('Choose a folder…')"
              spellcheck="false"
              @blur="checkTargetFolder"
            >
            <button type="button" class="wiz-btn" @click="browseFolder">{{ t('Browse…') }}</button>
            <button type="button" class="wiz-btn" @click="toggleInlineBrowser">
              {{ browserOpen ? t('Hide folders') : t('Folders') }}
            </button>
          </div>
        </div>

        <label class="wiz-check">
          <input v-model="createSubfolder" type="checkbox">
          <span>{{ t('Create a subfolder named after the project') }}</span>
        </label>

        <div v-if="previewManifestPath" class="wiz-preview">
          <span class="wiz-muted">{{ t('Manifest:') }}</span>
          <code>{{ previewManifestPath }}</code>
        </div>

        <div v-if="existingManifestsWarning" class="wiz-warn">
          {{ existingManifestsWarning }}
        </div>

        <div v-if="browserOpen" class="wiz-dir-browser">
          <div class="wiz-dir-bar">
            <button
              type="button"
              class="wiz-btn-sm"
              :disabled="!dirResult?.parentPath && !dirResult?.currentPath"
              @click="navigateDir(dirResult?.parentPath || '')"
            >⬆ {{ t('Up') }}</button>
            <span class="wiz-dir-path">{{ dirResult?.currentPath || t('Drives / Root') }}</span>
          </div>
          <div class="wiz-dir-list">
            <button
              v-for="d in dirResult?.directories || []"
              :key="d.path"
              type="button"
              class="wiz-dir-item"
              @click="pickBrowserDir(d.path)"
              @dblclick="navigateDir(d.path)"
            >
              <span>📁 {{ d.name }}</span>
              <span v-if="d.hasManifest" class="wiz-badge">.spla</span>
            </button>
          </div>
        </div>
      </div>

      <!-- Step 2: Built-in tools (all enabled by default) -->
      <div v-else-if="step === 2" class="wiz-pane">
        <div class="wiz-pane-head">
          <span>{{ t('Select built-in tools available to the agent') }}</span>
          <div class="wiz-bulk">
            <button type="button" class="wiz-btn-sm" @click="selectAllCaps(true)">{{ t('Enable all') }}</button>
            <button type="button" class="wiz-btn-sm" @click="selectAllCaps(false)">{{ t('Disable all') }}</button>
          </div>
        </div>
        <div class="wiz-groups">
          <div v-for="group in groupedCapabilities" :key="group.id" class="wiz-group">
            <div class="wiz-group-title">{{ group.title }}</div>
            <div class="wiz-list">
              <label v-for="cap in group.items" :key="cap.id" class="wiz-option">
                <input
                  type="checkbox"
                  :checked="enabledCaps.has(cap.id)"
                  @change="toggleCap(cap.id, ($event.target as HTMLInputElement).checked)"
                >
                <div class="wiz-opt-main">
                  <div class="wiz-opt-title">
                    {{ builtinTitleFor(cap.id) }}
                    <code class="wiz-cap-id">{{ cap.id }}</code>
                  </div>
                  <div v-if="cap.description" class="wiz-opt-desc">
                    <template v-for="(line, i) in cap.description.split('\n')" :key="i">
                      <span :class="{ 'wiz-opt-tools': i > 0 }">{{ i === 0 ? t(line) : line }}</span><br v-if="i < cap.description.split('\n').length - 1">
                    </template>
                  </div>
                  <div v-if="cap.requires.length" class="wiz-opt-req">
                    {{ t('requires:') }} {{ cap.requires.join(', ') }}
                  </div>
                </div>
              </label>
            </div>
          </div>
        </div>
      </div>

      <!-- Step 3: Plugins (all disabled by default) -->
      <div v-else-if="step === 3" class="wiz-pane">
        <div class="wiz-pane-head">
          <span>{{ t('Select plugins to enable for this project') }}</span>
          <div class="wiz-bulk">
            <button type="button" class="wiz-btn-sm" @click="selectAllPlugins(true)">{{ t('Enable all') }}</button>
            <button type="button" class="wiz-btn-sm" @click="selectAllPlugins(false)">{{ t('Disable all') }}</button>
          </div>
        </div>
        <div v-if="!catalog?.plugins.length" class="wiz-muted">{{ t('No plugins installed.') }}</div>
        <div v-else class="wiz-list">
          <label v-for="pl in catalog.plugins" :key="pl.id" class="wiz-option">
            <input
              type="checkbox"
              :checked="enabledPlugins.has(pl.id)"
              @change="togglePlugin(pl.id, ($event.target as HTMLInputElement).checked)"
            >
            <div class="wiz-opt-main">
              <div class="wiz-opt-title">
                {{ pl.name }}
                <span v-if="pl.name !== pl.id" class="wiz-muted">({{ pl.id }})</span>
              </div>
              <div v-if="pl.description" class="wiz-opt-desc">{{ t(pl.description) }}</div>
            </div>
          </label>
        </div>
      </div>

      <!-- Step 4: Default model -->
      <div v-else-if="step === 4" class="wiz-pane">
        <div class="wiz-pane-head">
          <span>{{ t('Choose the default model for chats in this project') }}</span>
        </div>
        <div class="wiz-list">
          <label class="wiz-option">
            <input v-model="defaultModelId" type="radio" value="">
            <div class="wiz-opt-main">
              <div class="wiz-opt-title">{{ t('Use global default') }}</div>
              <div class="wiz-opt-desc">
                {{ catalog?.machineDefaultModelId
                  ? t('Inherits global default ({model})', { model: catalog.machineDefaultModelId })
                  : t('Uses the machine configuration default at runtime') }}
              </div>
            </div>
          </label>
          <label v-for="m in catalog?.models || []" :key="m.id" class="wiz-option">
            <input v-model="defaultModelId" type="radio" :value="m.id">
            <div class="wiz-opt-main">
              <div class="wiz-opt-title">{{ m.label }}</div>
              <div class="wiz-opt-desc">{{ m.connectionName }} · {{ m.id }}</div>
            </div>
          </label>
        </div>
      </div>

      <div v-if="error" class="wiz-error">{{ error }}</div>
    </div>

    <div class="wiz-foot">
      <button type="button" class="wiz-btn" @click="$emit('cancel')">{{ t('Cancel') }}</button>
      <span class="wiz-spacer"></span>
      <button v-if="step > 1" type="button" class="wiz-btn" :disabled="submitting" @click="step--">
        {{ t('Back') }}
      </button>
      <button
        v-if="step < 4"
        type="button"
        class="wiz-btn primary"
        :disabled="loadingCatalog || (step === 1 && !canAdvanceStep1)"
        @click="nextStep"
      >{{ t('Next') }}</button>
      <button
        v-else
        type="button"
        class="wiz-btn primary"
        :disabled="submitting"
        @click="finish"
      >{{ submitting ? t('Creating…') : t('Finish') }}</button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { t } from "../i18n";
import { builtinTitleFor, groupBuiltinCapabilities } from "../util/capabilityMeta";
import {
  registryClient,
  type BrowseDirsResult,
  type CreateProjectWizardResponse,
  type ProjectWizardCatalog,
} from "../protocol/RegistryClient";

const emit = defineEmits<{
  created: [res: CreateProjectWizardResponse];
  cancel: [];
}>();

const step = ref(1);
const stepLabels = computed(() => [
  t("Name & Folder"),
  t("Built-in Tools"),
  t("Plugins"),
  t("Default Model"),
]);

const loadingCatalog = ref(true);
const catalog = ref<ProjectWizardCatalog | null>(null);
const submitting = ref(false);
const error = ref("");

const name = ref("");
const directory = ref("");
const createSubfolder = ref(true);
const browserOpen = ref(false);
const dirResult = ref<BrowseDirsResult | null>(null);
const targetCheck = ref<BrowseDirsResult | null>(null);

const enabledCaps = ref<Set<string>>(new Set());
const enabledPlugins = ref<Set<string>>(new Set());
const defaultModelId = ref("");
const groupedCapabilities = computed(() => groupBuiltinCapabilities(catalog.value?.capabilities || []));

const embedded = typeof window !== "undefined" && !!window.chrome?.webview;

onMounted(async () => {
  try {
    const c = await registryClient.wizardCatalog();
    catalog.value = c;
    directory.value = c.defaultParentDir || "";
    enabledCaps.value = new Set(c.capabilities.map(cap => cap.id));
    enabledPlugins.value = new Set();
    await checkTargetFolder();
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e);
  } finally {
    loadingCatalog.value = false;
  }
});

const safeFolderName = computed(() =>
  name.value.trim().replace(/[<>:"/\\|?*\x00-\x1f]/g, "-").replace(/^[.\s]+|[.\s]+$/g, "") || "project");

const effectiveDirectory = computed(() => {
  const base = directory.value.trim().replace(/[\\/]+$/, "");
  if (!base) return "";
  if (!createSubfolder.value) return base;
  const sep = base.includes("\\") ? "\\" : "/";
  return `${base}${sep}${safeFolderName.value}`;
});

const previewManifestPath = computed(() => {
  if (!effectiveDirectory.value || !name.value.trim()) return "";
  const sep = effectiveDirectory.value.includes("\\") ? "\\" : "/";
  return `${effectiveDirectory.value}${sep}${safeFolderName.value}.spla`;
});

const existingManifestsWarning = computed(() => {
  if (!targetCheck.value?.existingManifests.length) return "";
  return t("This folder already contains a project ({file}). Choose another folder.", {
    file: targetCheck.value.existingManifests[0],
  });
});

const canAdvanceStep1 = computed(() =>
  !!name.value.trim() && !!directory.value.trim() && !existingManifestsWarning.value);

async function checkTargetFolder() {
  if (!effectiveDirectory.value) {
    targetCheck.value = null;
    return;
  }
  try {
    targetCheck.value = await registryClient.browseDirs(effectiveDirectory.value);
  } catch {
    targetCheck.value = null;
  }
}

watch([directory, name, createSubfolder], () => { void checkTargetFolder(); });

async function browseFolder() {
  error.value = "";
  if (embedded) {
    (window as unknown as Record<string, unknown>).splaOnFolderPicked = (dir: string | null) => {
      if (dir) {
        directory.value = dir;
        createSubfolder.value = false;
      }
    };
    try {
      window.chrome!.webview!.postMessage({ kind: "pickFolder" });
      return;
    } catch { /* fall back to inline browser */ }
  }
  browserOpen.value = true;
  await navigateDir(directory.value || undefined);
}

async function toggleInlineBrowser() {
  browserOpen.value = !browserOpen.value;
  if (browserOpen.value) await navigateDir(directory.value || undefined);
}

async function navigateDir(path?: string) {
  try {
    const res = await registryClient.browseDirs(path);
    dirResult.value = res;
    if (res.currentPath && res.exists) directory.value = res.currentPath;
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e);
  }
}

function pickBrowserDir(path: string) {
  directory.value = path;
}

function toggleCap(id: string, on: boolean) {
  const next = new Set(enabledCaps.value);
  if (on) {
    next.add(id);
    const cap = catalog.value?.capabilities.find(c => c.id === id);
    if (cap) for (const req of cap.requires) next.add(req);
  } else {
    next.delete(id);
  }
  enabledCaps.value = next;
}

function selectAllCaps(on: boolean) {
  enabledCaps.value = on && catalog.value
    ? new Set(catalog.value.capabilities.map(c => c.id))
    : new Set();
}

function togglePlugin(id: string, on: boolean) {
  const next = new Set(enabledPlugins.value);
  if (on) next.add(id);
  else next.delete(id);
  enabledPlugins.value = next;
}

function selectAllPlugins(on: boolean) {
  enabledPlugins.value = on && catalog.value
    ? new Set(catalog.value.plugins.map(p => p.id))
    : new Set();
}

async function nextStep() {
  error.value = "";
  if (step.value === 1) {
    await checkTargetFolder();
    if (!canAdvanceStep1.value) return;
  }
  step.value++;
}

async function finish() {
  error.value = "";
  submitting.value = true;
  try {
    const allCaps = !!catalog.value && enabledCaps.value.size === catalog.value.capabilities.length;
    const res = await registryClient.createProject({
      directory: directory.value.trim(),
      name: name.value.trim(),
      createSubfolder: createSubfolder.value,
      allCapabilitiesEnabled: allCaps,
      capabilities: allCaps ? undefined : [...enabledCaps.value],
      plugins: [...enabledPlugins.value],
      defaultModelId: defaultModelId.value || null,
    });
    emit("created", res);
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e);
  } finally {
    submitting.value = false;
  }
}
</script>

<style scoped>
.wizard {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
  background: var(--panel);
  color: var(--text);
}
.wiz-head {
  padding: 14px 18px 10px;
  border-bottom: 1px solid var(--border);
}
.wiz-head h2 {
  margin: 0 0 10px;
  font-size: var(--fs-md, 16px);
  font-weight: 600;
}
.wiz-steps {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}
.wiz-step {
  font-size: var(--fs-xs);
  color: var(--muted);
  padding: 3px 8px;
  border-radius: 999px;
  border: 1px solid var(--border);
}
.wiz-step.active {
  color: var(--accent);
  border-color: var(--accent);
  background: var(--accent-soft);
  font-weight: 600;
}
.wiz-step.done {
  color: var(--text);
}
.wiz-body {
  flex: 1 1 auto;
  min-height: 0;
  overflow-y: auto;
  padding: 14px 18px;
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.wiz-loading { color: var(--muted); }
.wiz-pane { display: flex; flex-direction: column; gap: 10px; }
.wiz-pane-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  font-size: var(--fs-sm);
  color: var(--muted);
}
.wiz-bulk { display: flex; gap: 6px; }
.wiz-field { display: flex; flex-direction: column; gap: 4px; }
.wiz-label { font-size: var(--fs-xs); color: var(--muted); font-weight: 600; }
.wiz-folder-row { display: flex; gap: 6px; }
.wiz-input {
  flex: 1;
  background: var(--bg);
  color: var(--text);
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  padding: 6px 10px;
  font: inherit;
}
.wiz-input:focus { outline: none; border-color: var(--accent); }
.wiz-check {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: var(--fs-sm);
  cursor: pointer;
}
.wiz-preview {
  font-size: var(--fs-xs);
  display: flex;
  gap: 6px;
  align-items: baseline;
  flex-wrap: wrap;
}
.wiz-preview code {
  background: var(--bg);
  padding: 2px 6px;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border);
}
.wiz-warn {
  padding: 8px 10px;
  border-radius: var(--radius-sm);
  border: 1px solid var(--danger);
  background: color-mix(in srgb, var(--danger) 12%, transparent);
  color: var(--danger);
  font-size: var(--fs-xs);
}
.wiz-dir-browser {
  border: 1px solid var(--border);
  border-radius: var(--radius);
  background: var(--bg);
  overflow: hidden;
}
.wiz-dir-bar {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 8px;
  border-bottom: 1px solid var(--border);
  font-size: var(--fs-xs);
}
.wiz-dir-path {
  color: var(--muted);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.wiz-dir-list {
  max-height: 160px;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
}
.wiz-dir-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 5px 10px;
  border: 0;
  background: transparent;
  color: var(--text);
  font: inherit;
  font-size: var(--fs-xs);
  text-align: left;
  cursor: pointer;
}
.wiz-dir-item:hover { background: var(--elevated); }
.wiz-badge {
  font-size: 10px;
  padding: 1px 5px;
  border-radius: var(--radius-sm);
  border: 1px solid var(--accent);
  color: var(--accent);
}
.wiz-list { display: flex; flex-direction: column; gap: 6px; }
.wiz-groups { display: flex; flex-direction: column; gap: 12px; }
.wiz-group { display: flex; flex-direction: column; gap: 6px; }
.wiz-group-title {
  font-size: var(--fs-xs); font-weight: 700; text-transform: uppercase;
  letter-spacing: .05em; color: var(--muted);
  border-bottom: 1px solid color-mix(in srgb, var(--border) 60%, transparent); padding-bottom: 2px;
}
.wiz-cap-id { font-family: var(--mono); font-size: var(--fs-xs); font-weight: 400; color: var(--muted); margin-left: 4px; }
.wiz-opt-tools { font-family: var(--mono); opacity: .9; }
.wiz-option {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 8px 10px;
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  background: var(--bg);
  cursor: pointer;
}
.wiz-option:hover { border-color: var(--accent); }
.wiz-opt-main { min-width: 0; display: flex; flex-direction: column; gap: 2px; }
.wiz-opt-title { font-size: var(--fs-sm); font-weight: 600; }
.wiz-opt-desc { font-size: var(--fs-xs); color: var(--muted); }
.wiz-opt-req { font-size: 11px; color: var(--accent); }
.wiz-muted { color: var(--muted); font-size: var(--fs-xs); }
.wiz-error {
  color: var(--danger);
  font-size: var(--fs-xs);
}
.wiz-foot {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 18px;
  border-top: 1px solid var(--border);
}
.wiz-spacer { flex: 1; }
.wiz-btn, .wiz-btn-sm {
  border: 1px solid var(--border);
  border-radius: var(--radius-sm);
  background: var(--bg);
  color: var(--text);
  cursor: pointer;
  font: inherit;
}
.wiz-btn { padding: 6px 12px; font-size: var(--fs-sm); }
.wiz-btn-sm { padding: 3px 8px; font-size: var(--fs-xs); }
.wiz-btn:hover:not(:disabled), .wiz-btn-sm:hover:not(:disabled) { border-color: var(--accent); }
.wiz-btn.primary {
  background: var(--accent);
  border-color: var(--accent);
  color: var(--accent-text, #fff);
  font-weight: 600;
}
.wiz-btn:disabled { opacity: .5; cursor: not-allowed; }
</style>
