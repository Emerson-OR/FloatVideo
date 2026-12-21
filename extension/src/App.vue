<script setup lang="ts">
import { watch } from 'vue'

import PopupHeader from './components/PopupHeader.vue'
import VideoControls from './components/VideoControls.vue'
import PreferencesPanel from './components/PreferencesPanel.vue'

import { usePreferencesStore } from './stores/preferencesStore'
import { useVideoController } from './composables/useVideoController'

import OpacityPanel from './components/OpacityPanel.vue'

const preferences = usePreferencesStore()

const {
  detection,
  loading,
  error,
  execute,
} = useVideoController()

watch(
  () => preferences.settings.language,
  (language) => {
    document.documentElement.lang = language
  },
  { immediate: true },
)
</script>

<template>
  <main class="w-full p-5">

    <PopupHeader />

    <VideoControls
      :detection="detection"
      :loading="loading"
      :error="error"
      @action="execute"
    />
    
    <OpacityPanel />

    <PreferencesPanel
      :video="detection?.video ?? null"
      :loading="loading"
      @apply-volume="execute('setVolume', $event)"
    />

    <footer class="mt-5 text-center text-xs text-zinc-500">
      FloatVideo Free · v0.1.0
    </footer>

  </main>
</template>
