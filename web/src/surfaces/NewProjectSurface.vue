<template>
  <div class="solo-wizard">
    <NewProjectWizard @created="onCreated" @cancel="closeWindow" />
  </div>
</template>

<script setup lang="ts">
import NewProjectWizard from "./NewProjectWizard.vue";
import type { CreateProjectWizardResponse } from "../protocol/RegistryClient";

function onCreated(res: CreateProjectWizardResponse) {
  if (window.chrome?.webview) {
    try {
      window.chrome.webview.postMessage({ kind: "openProject", projectId: res.projectId });
      window.chrome.webview.postMessage({ kind: "closeWindow" });
      return;
    } catch { /* fall through */ }
  }
  window.location.href = "/?surface=hub";
}

function closeWindow() {
  if (window.chrome?.webview) {
    try {
      window.chrome.webview.postMessage({ kind: "closeWindow" });
      return;
    } catch { /* fall through */ }
  }
  window.close();
}
</script>

<style scoped>
.solo-wizard {
  height: 100vh;
  width: 100%;
  display: flex;
  flex-direction: column;
}
</style>
