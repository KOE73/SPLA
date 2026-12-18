<template>
  <div class="android-settings">
    <div class="and-toolbar">
      <span class="muted">{{ t('Runtime components and video stream configuration.') }}</span>
      <button type="button" class="and-btn" @click="refresh" :disabled="refreshing">↻ {{ t('Refresh') }}</button>
    </div>

    <section v-for="component in components" :key="component" class="and-card">
      <div class="and-card-head">
        <h3>{{ component === 'adb' ? 'ADB' : 'scrcpy' }}</h3>
        <span v-if="status" class="and-badge" :class="{ ok: status[component].installed }">
          {{ t(status[component].installed ? 'Installed' : 'Not installed') }}
          <template v-if="status[component].installed">
            · {{ status[component].version }} · {{ status[component].channel }} · {{ t(status[component].verified ? 'Verified' : 'Not verified') }}
          </template>
          <span v-if="status[component].experimental"> · {{ t('Experimental version') }}</span>
        </span>
      </div>

      <label class="and-row and-row-wide">
        <span class="and-label">{{ t('Component folder') }}</span>
        <input v-model="form[component + '_path']" :placeholder="status?.[component].defaultFolder" :disabled="busy(component)" @change="refresh" spellcheck="false">
      </label>

      <div v-if="status?.[component].folder" class="and-folder">{{ status[component].folder }}</div>
      <p v-if="status?.[component].error" class="and-err" role="alert">{{ status[component].error }}</p>

      <div class="actions">
        <button type="button" class="and-btn" :disabled="!status || busy(component) || !!status[component].error" @click="install(component, 'pinned')">{{ t('Install') }} {{ status?.pinned[component] }}</button>
        <button type="button" class="and-btn" :disabled="!status || busy(component) || !!status[component].error" @click="install(component, 'latest')">{{ t('Install latest (experimental)') }}</button>
      </div>

      <p v-if="status?.[component].job" class="and-job" aria-live="polite">
        {{ t(status[component].job!.stage) }} · {{ megabytes(status[component].job!.bytesDone) }} MB
        <template v-if="status[component].job!.bytesTotal"> / {{ megabytes(status[component].job!.bytesTotal!) }} MB</template>
        {{ status[component].job!.error }}
      </p>
    </section>

    <p v-if="error" class="and-err" role="alert">{{ error }}</p>

    <section class="and-card">
      <div class="and-card-head">
        <h3>{{ t('Stream') }}</h3>
      </div>

      <label v-for="field in numbers" :key="field.key" class="and-row">
        <span class="and-label">{{ t(field.label) }}</span>
        <input type="number" v-model.number="form[field.key]" :min="field.min" :max="field.max">
      </label>

      <div class="and-checks">
        <label class="and-check"><input type="checkbox" v-model="form.stay_awake"> <span>{{ t('Keep screen awake') }}</span></label>
        <label class="and-check"><input type="checkbox" v-model="form.screenshot_after_action"> <span>{{ t('Screenshot after action') }}</span></label>
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { onMounted, onUnmounted, reactive, ref } from 'vue';
import type { MountApi } from './mount';
import { t } from './i18n';
const props = defineProps<{ api: MountApi }>();
type Component = 'adb' | 'scrcpy';
interface Job { stage: string; bytesDone: number; bytesTotal?: number; error?: string }
interface ComponentStatus { folder?: string; defaultFolder: string; installed: boolean; version: string; channel: string; verified: boolean; experimental: boolean; error?: string; job?: Job }
type Status = Record<Component, ComponentStatus> & { pinned: Record<Component, string> };
const components: Component[] = ['adb', 'scrcpy'];
const form = reactive<Record<string, string | number | boolean>>({ adb_path: '', scrcpy_path: '', adb_server_port: 0, max_size: 1280, max_fps: 30, video_bit_rate: 8000000, stay_awake: true, screenshot_after_action: true, settle_ms: 300, settle_timeout_ms: 3000, idle_disconnect_minutes: 15 });
const error = ref('');
try { Object.assign(form, JSON.parse(props.api.getJson() || '{}')); } catch (e) { error.value = String(e); }
const numbers = [
  { key: 'max_size', label: 'Maximum size (0 = native)', min: 0, max: 4096 },
  { key: 'max_fps', label: 'Maximum FPS', min: 1, max: 120 },
  { key: 'video_bit_rate', label: 'Bit rate', min: 500000, max: 100000000 },
  { key: 'settle_ms', label: 'Settle time (ms)', min: 0, max: 5000 },
  { key: 'settle_timeout_ms', label: 'Settle timeout (ms)', min: 0, max: 30000 },
  { key: 'idle_disconnect_minutes', label: 'Idle disconnect (minutes)', min: 1, max: 1440 },
  { key: 'adb_server_port', label: 'ADB server port (0 = default)', min: 0, max: 65535 }
];
const status = ref<Status>(); const refreshing = ref(false); const starting = reactive<Record<Component, boolean>>({ adb: false, scrcpy: false });
let timer: ReturnType<typeof setTimeout> | undefined; let disposed = false;
const megabytes = (bytes: number) => (bytes / 1048576).toFixed(1);
function busy(component: Component) { const stage = status.value?.[component].job?.stage; return starting[component] || (!!stage && stage !== 'done' && stage !== 'failed'); }
async function invoke<R>(action: string, extra = {}): Promise<R> {
  const result = await props.api.invoke<{ ok: boolean; resultJson?: string; error?: string }>('plugin.action', { pluginId: 'android', action, valueJson: JSON.stringify({ ...form, ...extra }) });
  if (!result.ok || !result.resultJson) throw new Error(result.error || 'Android action failed');
  return JSON.parse(result.resultJson) as R;
}
async function refresh() {
  if (refreshing.value || disposed) return;
  clearTimeout(timer); refreshing.value = true;
  try { status.value = await invoke<Status>('runtimeStatus'); error.value = ''; }
  catch (e) { error.value = e instanceof Error ? e.message : String(e); }
  finally {
    refreshing.value = false;
    if (!disposed && components.some(busy)) timer = setTimeout(refresh, 1000);
  }
}
async function install(component: Component, channel: string) {
  starting[component] = true;
  try { const job = await invoke<Job>('install', { component, channel }); if (status.value) status.value[component].job = job; error.value = ''; }
  catch (e) { error.value = e instanceof Error ? e.message : String(e); }
  finally { starting[component] = false; if (!disposed) timer = setTimeout(refresh, 1000); }
}
function toJson() { return JSON.stringify(form); }
defineExpose({ toJson });
onMounted(refresh);
onUnmounted(() => { disposed = true; clearTimeout(timer); });
</script>

<style scoped>
.android-settings { display: flex; flex-direction: column; gap: var(--gap, 12px); color: var(--text, inherit); font-size: var(--fs-sm, 12px); }
.and-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap; }
.muted { color: var(--muted, #9aa0a6); font-size: var(--fs-xs, 11px); }
.and-card {
  display: flex; flex-direction: column; gap: 8px;
  padding: 10px 12px;
  border: 1px solid var(--border, #3a3a3c);
  border-radius: var(--radius, 8px);
  background: var(--elevated, #2d2d30);
}
.and-card-head {
  display: flex; align-items: center; justify-content: space-between; gap: 8px; flex-wrap: wrap;
  padding-bottom: 6px;
  border-bottom: 1px solid color-mix(in srgb, var(--border, #3a3a3c) 60%, transparent);
}
h3 { margin: 0; font-size: var(--fs-sm, 12px); font-weight: 600; color: var(--accent, #4ea1ff); }
.and-badge {
  font-size: var(--fs-xs, 11px); color: var(--muted, #9aa0a6);
  border: 1px solid var(--border, #3a3a3c); border-radius: 999px; padding: 1px 8px;
}
.and-badge.ok { color: var(--ok, #2e9e5b); border-color: color-mix(in srgb, var(--ok, #2e9e5b) 50%, transparent); }
.and-row {
  display: grid;
  grid-template-columns: minmax(180px, 240px) 150px;
  align-items: center;
  gap: 10px;
}
.and-row.and-row-wide {
  grid-template-columns: minmax(180px, 240px) minmax(220px, 1fr);
}
.and-label { color: var(--muted, #9aa0a6); }
input:not([type=checkbox]) {
  width: 100%; min-width: 0; height: 26px; padding: 3px 8px;
  background: var(--bg, #1e1e1e); color: var(--text, #e6e6e6);
  border: 1px solid var(--border, #3a3a3c); border-radius: var(--radius-sm, 6px);
  font: inherit;
}
input:not([type=checkbox]):focus { outline: none; border-color: var(--accent, #4ea1ff); }
.and-checks { display: flex; flex-wrap: wrap; gap: 16px; padding-top: 4px; }
.and-check { display: inline-flex; align-items: center; gap: 6px; cursor: pointer; }
.actions { display: flex; gap: 8px; flex-wrap: wrap; }
.and-btn {
  padding: 4px 10px;
  background: var(--bg, #1e1e1e); color: var(--text, #e6e6e6);
  border: 1px solid var(--border, #3a3a3c); border-radius: var(--radius-sm, 6px);
  font: inherit; font-size: var(--fs-sm, 12px); cursor: pointer;
}
.and-btn:hover:not(:disabled) { border-color: var(--accent, #4ea1ff); background: var(--accent-soft, rgba(78,161,255,.14)); color: var(--accent, #4ea1ff); }
.and-btn:disabled { opacity: .5; cursor: default; }
.and-folder { font-family: var(--mono, monospace); font-size: var(--fs-xs, 11px); color: var(--muted, #9aa0a6); overflow-wrap: anywhere; }
.and-job { margin: 0; font-size: var(--fs-xs, 11px); color: var(--muted, #9aa0a6); }
.and-err { margin: 0; font-size: var(--fs-xs, 11px); color: var(--danger, #e05555); }
@media (max-width: 600px) {
  .and-row, .and-row.and-row-wide { grid-template-columns: 1fr; gap: 4px; }
}
</style>
