<script setup lang="ts">
import { usePreferencesStore } from '../stores/preferencesStore'

import type { VideoInfo } from '../types/video'

const props = defineProps<{
  video: VideoInfo | null
  loading: boolean
}>()

const emit = defineEmits<{
  applyVolume: [volume: number]
}>()

const preferences = usePreferencesStore()

async function saveCurrentVolume() {
  if (!props.video) return

  await preferences.save({
    preferredVolume: Math.round(
      props.video.volume * 100
    ),
  })
}

function applySavedVolume() {
  const volume = preferences.settings.preferredVolume

  if (volume !== null) {
    emit('applyVolume', volume)
  }
}
</script>

<template>
  <details
    class="mt-4 rounded-xl border border-zinc-700 bg-zinc-900 p-4"
  >
    <summary class="cursor-pointer font-semibold">
      Preferencias
    </summary>

    <div class="mt-4 space-y-4">

      <div class="flex items-center justify-between gap-3">

        <span class="text-sm text-zinc-400">
          Detección automática
        </span>

        <button
          class="rounded-lg bg-zinc-800 px-3 py-2 text-xs"
          :disabled="!preferences.ready || preferences.saving"
          @click="preferences.save({
            autoDetectOnOpen:
              !preferences.settings.autoDetectOnOpen
          })"
        >
          {{ preferences.settings.autoDetectOnOpen
            ? 'Activada'
            : 'Desactivada' }}
        </button>

      </div>

      <div class="flex justify-between text-sm">

        <span class="text-zinc-400">
          Volumen preferido
        </span>

        <span>
          {{ preferences.settings.preferredVolume === null
            ? 'Sin guardar'
            : `${preferences.settings.preferredVolume}%` }}
        </span>

      </div>

      <button
        class="w-full rounded-lg bg-zinc-800 p-2 text-sm disabled:opacity-50"
        :disabled="
          !props.video ||
          props.loading ||
          !preferences.ready ||
          preferences.saving
        "
        @click="saveCurrentVolume"
      >
        Guardar volumen actual
      </button>

      <button
        class="w-full rounded-lg bg-violet-600 p-2 text-sm disabled:opacity-50"
        :disabled="
          !props.video ||
          props.loading ||
          preferences.settings.preferredVolume === null
        "
        @click="applySavedVolume"
      >
        Aplicar volumen guardado
      </button>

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
