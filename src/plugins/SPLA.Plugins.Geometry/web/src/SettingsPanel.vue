<!--
  The knobs of the markup workspace, in the window instead of in a hand-edited .spla.

  Everything here is a number the owner turns against a live model and then looks at the render: how
  dense the ruler is, how much of the print it covers, how large a digit has to be before the model
  reads it instead of guessing it. That loop is the whole reason these are settings at all
  (src/plugins/SPLA.Plugins.Geometry/AGENTS.md), and a loop that costs a text editor and a restart is
  a loop nobody runs. So the panel's job is not to look clever — it is to make one number cheap to
  change and to say, next to each one, what changing it does.
-->
<template>
  <div class="geom-settings">
    <section class="geom-card">
      <h3>{{ t('Render') }}</h3>
      <label class="geom-row"><span>{{ t('Working size (longest side, px)') }}</span>
        <input type="number" v-model.number="form.render_max_side" min="256" max="4096">
      </label>
      <p class="hint">{{ t('Every render is delivered at this size, and every coordinate the model passes is read in it.') }}</p>
      <label class="geom-row"><span>{{ t('Outline width (px)') }}</span>
        <input type="number" v-model.number="form.line_width" min="1" max="16">
      </label>
      <label class="geom-row"><span>{{ t('Font size') }}</span>
        <input type="number" v-model.number="form.font_size" min="8" max="48">
      </label>
      <p class="hint">{{ t('Object names and every ruler number. A digit too small to read is read anyway, wrongly.') }}</p>
      <label class="geom-row"><span>{{ t('Crop padding (fraction of the box)') }}</span>
        <input type="number" step="0.01" v-model.number="form.crop_padding" min="0" max="1">
      </label>
      <label class="geom-row"><span>{{ t('JPEG quality (0 = PNG)') }}</span>
        <input type="number" v-model.number="form.jpeg_quality" min="0" max="100">
      </label>
      <label class="geom-row"><span>{{ t('Renders kept per chat') }}</span>
        <input type="number" v-model.number="form.render_history" min="1" max="20">
      </label>
    </section>

    <section class="geom-card">
      <h3>{{ t('View grid') }}</h3>
      <label class="check"><input type="checkbox" v-model="form.grid"> <span>{{ t('Draw the grid by default') }}</span></label>
      <label class="geom-row"><span>{{ t('Spacing (px, 0 = derive from the frame)') }}</span>
        <input type="number" v-model.number="form.grid_step" min="0" max="500">
      </label>
      <label class="geom-row"><span>{{ t('Finest step (px)') }}</span>
        <input type="number" v-model.number="form.grid_min_step" min="4" max="256">
      </label>
      <p class="hint">{{ t('The lattice everything stands on, rulers included. The model reads the frame in patches of roughly this size, so lines closer together than one patch cost legibility and measure nothing.') }}</p>
      <label class="geom-row"><span>{{ t('Fine lines across the frame') }}</span>
        <input type="number" v-model.number="form.grid_lines" min="4" max="100">
      </label>
      <p class="hint">{{ t('What stays constant as the view is cropped: the density of the ruler, not its spacing.') }}</p>
      <label class="geom-row"><span>{{ t('Every Nth line is major and labelled') }}</span>
        <input type="number" v-model.number="form.grid_major_every" min="1" max="20">
      </label>
      <label class="geom-row"><span>{{ t('Transparency (%)') }}</span>
        <input type="number" v-model.number="form.grid_transparency" min="0" max="95">
      </label>
      <p class="hint">{{ t('An instrument you have to hunt for gets guessed past instead of read. If the grid hides too much, coarsen the step rather than fade the line.') }}</p>
      <label class="geom-row"><span>{{ t('Colour') }}</span>
        <span class="colour">
          <input type="color" :value="colourHex" @input="setColour(($event.target as HTMLInputElement).value)">
          <input v-model="form.grid_color" spellcheck="false">
        </span>
      </label>
    </section>

    <section class="geom-card">
      <h3>{{ t('Edge rulers') }}</h3>
      <label class="check"><input type="checkbox" v-model="form.edge_rulers"> <span>{{ t('Draw the rulers by default') }}</span></label>
      <label class="check"><input type="checkbox" v-model="form.ruler_labels"> <span>{{ t('Number every ruler line') }}</span></label>
      <label class="geom-row"><span>{{ t('Transparency (%)') }}</span>
        <input type="number" v-model.number="form.ruler_transparency" min="0" max="95">
      </label>
      <p class="hint">{{ t('Dashed lines are inside the box, solid ones outside it; both step on the finest step above. Their spacing is not a setting — it is computed from the box.') }}</p>
    </section>

    <section class="geom-card">
      <h3>{{ t('Probes') }}</h3>
      <label class="geom-row"><span>{{ t('Marker') }}</span>
        <select v-model="form.probe_marker">
          <option value="ring">{{ t('Hollow ring, number beside it') }}</option>
          <option value="dot">{{ t('Translucent dot, number beside it') }}</option>
          <option value="badge">{{ t('Disc with the number inside') }}</option>
          <option value="bare">{{ t('The number alone') }}</option>
        </select>
      </label>
      <label class="geom-row"><span>{{ t('Number beside a ring or dot') }}</span>
        <select v-model="form.probe_label">
          <option value="plate">{{ t('On a dark plate') }}</option>
          <option value="outline">{{ t('White with a dark outline') }}</option>
          <option value="dark">{{ t('Dark with a white outline') }}</option>
        </select>
      </label>
      <label class="geom-row"><span>{{ t('Colour') }}</span>
        <select v-model="form.probe_color">
          <option value="mono">{{ t('One colour for all') }}</option>
          <option value="edge">{{ t('The colour of the edge it answers for') }}</option>
        </select>
      </label>
      <label class="geom-row"><span>{{ t('Layout') }}</span>
        <select v-model="form.probe_layout">
          <option value="grid">{{ t('On the lattice') }}</option>
          <option value="jitter">{{ t('Shifted randomly within the slot') }}</option>
        </select>
      </label>
      <label class="geom-row"><span>{{ t('One probe per (px) along an edge') }}</span>
        <input type="number" v-model.number="form.probe_spacing" min="16" max="256">
      </label>
      <label class="geom-row"><span>{{ t('Scan spacing (px)') }}</span>
        <input type="number" v-model.number="form.probe_scan_spacing" min="24" max="512">
      </label>
      <p class="hint">{{ t('Covers the whole picture when there is no box yet. Coarser than the edge spacing: every probe is a number the model has to list.') }}</p>
      <label class="geom-row"><span>{{ t('Rows across a narrow band') }}</span>
        <input type="number" v-model.number="form.probe_rows" min="1" max="8">
      </label>
      <label class="geom-row"><span>{{ t('Settled when the band is within (px)') }}</span>
        <input type="number" v-model.number="form.probe_tolerance" min="1" max="64">
      </label>
      <label class="geom-row"><span>{{ t('Number size') }}</span>
        <input type="number" v-model.number="form.probe_font_size" min="8" max="48">
      </label>
      <p class="hint">{{ t('geom_probe_legibility finds the smallest size a model reads and uses it for the image being marked.') }}</p>
      <label class="check"><input type="checkbox" v-model="form.probe_show_box"> <span>{{ t('Draw the box under the probes') }}</span></label>
      <label class="check"><input type="checkbox" v-model="form.probe_veil"> <span>{{ t('Veil accepted objects') }}</span></label>
    </section>

    <p v-if="error" class="geom-err" role="alert">{{ error }}</p>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue';
import type { MountApi } from './settings';
import { t } from './i18n';

const props = defineProps<{ api: MountApi }>();

// The defaults are GeometrySettings' own. They are repeated rather than fetched because the blob is
// empty until the first save, and a panel of blank boxes would then write zeros over every default
// the moment the owner touched one field.
const form = reactive({
  render_max_side: 1024,
  line_width: 3,
  font_size: 16,
  crop_padding: 0.05,
  jpeg_quality: 0,
  render_history: 5,
  grid: true,
  grid_step: 0,
  grid_min_step: 32,
  grid_lines: 24,
  grid_major_every: 4,
  grid_transparency: 10,
  grid_color: '#141414',
  edge_rulers: true,
  ruler_labels: true,
  ruler_transparency: 10,
  probe_marker: 'ring',
  probe_label: 'plate',
  probe_color: 'mono',
  probe_layout: 'grid',
  probe_spacing: 48,
  probe_scan_spacing: 96,
  probe_rows: 3,
  probe_tolerance: 4,
  probe_font_size: 12,
  probe_show_box: false,
  probe_veil: true
});

const error = ref('');
try { Object.assign(form, JSON.parse(props.api.getJson() || '{}')); }
catch (e) { error.value = String(e); }

// The stored value may carry alpha (#AARRGGBB), which no colour picker understands; the text field
// next to it stays the authority, and the swatch only ever writes plain #RRGGBB.
const colourHex = computed(() => /^#[0-9a-fA-F]{6}$/.test(form.grid_color) ? form.grid_color : '#141414');
function setColour(value: string) { form.grid_color = value; }

function toJson() { return JSON.stringify(form); }
defineExpose({ toJson });
</script>

<style scoped>
.geom-settings { display: flex; flex-direction: column; gap: var(--gap, 12px); color: var(--text, inherit); font-size: var(--fs-sm, 12px); }
.geom-card {
  display: flex; flex-direction: column; gap: 7px;
  padding: 10px 12px;
  border: 1px solid var(--border, #3a3a3c);
  border-radius: var(--radius, 8px);
  background: var(--elevated, #2d2d30);
}
h3 {
  margin: 0 0 2px;
  padding-bottom: 6px;
  border-bottom: 1px solid color-mix(in srgb, var(--border, #3a3a3c) 60%, transparent);
  font-size: var(--fs-sm, 12px); font-weight: 600; color: var(--accent, #4ea1ff);
}
p { margin: 0; }
.geom-row {
  display: grid;
  grid-template-columns: minmax(200px, 270px) minmax(160px, 240px);
  align-items: center;
  gap: 10px;
}
.geom-row > span:first-child { color: var(--muted, #9aa0a6); }
label.check { display: inline-flex; align-items: center; gap: 7px; cursor: pointer; }
input:not([type=checkbox]):not([type=color]), select {
  width: 100%; min-width: 0; height: 26px; padding: 3px 8px;
  background: var(--bg, #1e1e1e); color: var(--text, #e6e6e6);
  border: 1px solid var(--border, #3a3a3c); border-radius: var(--radius-sm, 6px);
  font: inherit;
}
input:not([type=checkbox]):not([type=color]):focus, select:focus { outline: none; border-color: var(--accent, #4ea1ff); }
.colour { display: flex; gap: 6px; align-items: center; }
.colour input[type=color] {
  width: 34px; height: 26px; padding: 1px;
  background: var(--bg, #1e1e1e); border: 1px solid var(--border, #3a3a3c); border-radius: var(--radius-sm, 6px);
}
.hint { color: var(--muted, #9aa0a6); font-size: var(--fs-xs, 11px); margin: -2px 0 2px; }
.geom-err { font-size: var(--fs-xs, 11px); color: var(--danger, #e05555); }
@media (max-width: 600px) {
  .geom-row { grid-template-columns: 1fr; gap: 4px; }
}
</style>
