<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'

import PopupHeader from './components/PopupHeader.vue'
import VideoControls from './components/VideoControls.vue'
import PreferencesPanel from './components/PreferencesPanel.vue'

import { runVideoAction } from './services/videoService'
import { usePreferencesStore } from './stores/preferencesStore'

import type {
  VideoAction,
  VideoDetection,
} from './types/video'

const preferences = usePreferencesStore()

watch(
  () => preferences.settings.language,
  (language) => {
    document.documentElement.lang = language
  },
  { immediate: true },
)

const detection = ref<VideoDetection | null>(null)
const loading = ref(false)
const error = ref('')

async function execute(
  action: VideoAction = 'detect',
  volume = 0,
) {
  if (loading.value) return

  loading.value = true
  error.value = ''

  try {
    const result = await runVideoAction(action, volume)

    detection.value = result
    error.value = result.actionError || ''
  } catch (err) {
    console.error(err)

    error.value =
      err instanceof Error
        ? err.message
        : 'No se pudo controlar el video.'
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  await preferences.load()

  if (preferences.settings.autoDetectOnOpen) {
    await execute('detect')
  }
})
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
