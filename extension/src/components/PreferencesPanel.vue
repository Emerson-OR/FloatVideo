<script setup lang="ts">
import { usePreferencesStore } from '../stores/preferencesStore'
import { useLabels } from '../locales'

import type { VideoInfo } from '../types/video'

const props = defineProps<{
  video: VideoInfo | null
  loading: boolean
}>()

const emit = defineEmits<{
  applyVolume: [volume: number]
}>()

const preferences = usePreferencesStore()
const labels = useLabels()

async function saveCurrentVolume() {
  if (!props.video) return

  await preferences.save({
    preferredVolume: Math.round(props.video.volume * 100),
  })
}

function applySavedVolume() {
  const volume = preferences.settings.preferredVolume

  if (volume !== null) {
    emit('applyVolume', volume)
  }
}

async function changeLanguage(event: Event) {
  const select = event.target as HTMLSelectElement
  const language = select.value

  if (language === 'es' || language === 'en') {
    await preferences.save({ language })
  }
}
</script>

<template>
  <details
    class="mt-4 rounded-xl border border-zinc-700 bg-zinc-900 p-4"
  >
    <summary class="cursor-pointer font-semibold">
      {{ labels.preferences }}
    </summary>

    <div class="mt-4 space-y-4">

      <!-- Selector de idioma -->
      <div class="flex items-center justify-between gap-3">

        <label for="language" class="text-sm text-zinc-400">
          {{ labels.language }}
        </label>

        <select
          id="language"
          class="rounded-lg border border-zinc-700 bg-zinc-800 px-3 py-2 text-xs"
          :value="preferences.settings.language"
          :disabled="!preferences.ready || preferences.saving"
          @change="changeLanguage"
        >
          <option value="es">Español</option>
          <option value="en">English</option>
        </select>

      </div>

      <!-- Detección automática -->
      <div class="flex items-center justify-between gap-3">

        <span class="text-sm text-zinc-400">
          {{ labels.autoDetection }}
        </span>

        <button
          class="rounded-lg bg-zinc-800 px-3 py-2 text-xs hover:bg-zinc-700 disabled:opacity-50"
          :disabled="!preferences.ready || preferences.saving"
          @click="preferences.save({
            autoDetectOnOpen:
              !preferences.settings.autoDetectOnOpen
          })"
        >
          {{ preferences.settings.autoDetectOnOpen
            ? labels.enabled
            : labels.disabled }}
        </button>

      </div>

      <!-- Volumen preferido -->
      <div class="flex justify-between text-sm">

        <span class="text-zinc-400">
          {{ labels.preferredVolume }}
        </span>

        <span>
          {{ preferences.settings.preferredVolume === null
            ? labels.notSaved
            : `${preferences.settings.preferredVolume}%` }}
        </span>

      </div>

      <!-- Guardar volumen -->
      <button
        class="w-full rounded-lg bg-zinc-800 p-2 text-sm hover:bg-zinc-700 disabled:opacity-50"
        :disabled="
          !props.video ||
          props.loading ||
          !preferences.ready ||
          preferences.saving
        "
        @click="saveCurrentVolume"
      >
        {{ labels.saveVolume }}
      </button>

      <!-- Aplicar volumen -->
      <button
        class="w-full rounded-lg bg-violet-600 p-2 text-sm hover:bg-violet-500 disabled:opacity-50"
        :disabled="
          !props.video ||
          props.loading ||
          !preferences.ready ||
          preferences.saving ||
          preferences.settings.preferredVolume === null
        "
        @click="applySavedVolume"
      >
        {{ labels.applyVolume }}
      </button>

      <!-- Mensajes de error -->
      <p
        v-if="preferences.error"
        class="text-xs text-red-400"
        role="alert"
      >
        {{ preferences.error }}
      </p>

    </div>
  </details>
</template>
