<template>
  <div class="s-panel" data-tab="features">
    <div class="s-head"><b>{{ t('Built-in tools') }}</b><span class="hint">{{ t(hint) }}</span></div>
    <div class="s-sub">{{ t('Core tool groups the agent can call directly (not plugins, not skills). Toggling one adds or removes its tools from the agent — and the matching piece of its system prompt.') }}</div>

    <div class="ft-groups">
      <div v-if="!features.length" class="notice">{{ t('no capabilities reported') }}</div>

      <section v-for="group in groupedFeatures" :key="group.id" class="ft-group">
        <div class="ft-group-head">
          <span class="ft-group-title">{{ group.title }}</span>
          <span class="ft-group-count">{{ group.items.filter(i => i.enabled).length }} / {{ group.items.length }}</span>
        </div>
        <div class="ft-list">
          <CapabilityRow
            v-for="feature in group.items" :key="feature.id"
            :item="feature"
            :badge="badgeFor(feature)"
            @toggle="enabled => onToggle(feature, enabled)" />
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { t } from "../../i18n";
import { computed, onUnmounted, ref } from "vue";
import { client } from "../../protocol/SplaClient";
import type { CapabilityDto } from "../../protocol/types";
import { groupBuiltinCapabilities } from "../../util/capabilityMeta";
import CapabilityRow from "./CapabilityRow.vue";

const features = ref<CapabilityDto[]>([]);
const hint = ref("");
const groupedFeatures = computed(() => groupBuiltinCapabilities(features.value));

function badgeFor(feature: CapabilityDto): string | undefined {
  return feature.requires?.length
    ? t("needs {deps}", { deps: feature.requires.join(", ") })
    : undefined;
}

/**
 * Dependencies are pulled in here as well as on the server, so the checkbox the user just clicked
 * agrees with what will be saved. Turning a capability OFF also turns off anything that depends on
 * it — the server would resolve those back on otherwise, and a switch that silently undoes itself is
 * worse than one that explains what it took with it.
 */
function onToggle(feature: CapabilityDto, enabled: boolean) {
  feature.enabled = enabled;

  if (enabled) {
    for (const dep of feature.requires || []) {
      const target = features.value.find(f => f.id === dep);
      if (target && !target.enabled) onToggle(target, true);
    }
    return;
  }

  for (const dependent of features.value)
    if (dependent.enabled && dependent.requires?.includes(feature.id))
      onToggle(dependent, false);
}

const off = client.on("features.result", p => {
  features.value = p.features || [];
  const bits: string[] = [];
  if (p.canPersist === false) bits.push(t("no .spla project — session-only"));
  if (p.restartToApply) bits.push(t("tools are registered once at startup — restart to apply"));
  hint.value = bits.join(" · ");
});
onUnmounted(off);

function save(): Promise<void> {
  return new Promise((resolve, reject) => {
    const timer = window.setTimeout(() => { offRes(); reject(new Error("save timed out")); }, 8000);
    const offRes = client.on("features.result", () => { clearTimeout(timer); offRes(); resolve(); });
    const ok = client.send("features.save", { features: features.value });
    if (!ok) { clearTimeout(timer); offRes(); reject(new Error("socket closed")); }
  });
}

defineExpose({ save });
</script>

<style scoped>
.s-sub { font-size: var(--fs-xs); color: var(--muted); margin: -2px 0 8px; }
.ft-groups { display: flex; flex-direction: column; gap: 14px; }
.ft-group { display: flex; flex-direction: column; gap: 6px; }
.ft-group-head {
  display: flex; align-items: baseline; justify-content: space-between; gap: 8px;
  padding-bottom: 3px; border-bottom: 1px solid color-mix(in srgb, var(--border) 60%, transparent);
}
.ft-group-title {
  font-size: var(--fs-xs); font-weight: 700; text-transform: uppercase;
  letter-spacing: .05em; color: var(--muted);
}
.ft-group-count { font-family: var(--mono); font-size: var(--fs-xs); color: var(--faint); }
.ft-list { display: flex; flex-direction: column; gap: var(--gap, 8px); }
</style>
