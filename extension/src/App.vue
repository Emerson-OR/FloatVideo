<script setup lang="ts">
import { ref, onMounted } from 'vue'

import {
  PictureInPicture2,
  Video,
  RefreshCw,
  Play,
  Pause,
  Volume2,
  VolumeX,
} from '@lucide/vue'

import { runVideoAction } from './services/videoService'

import type {
  VideoAction,
  VideoDetection,
} from './types/video'

import { usePreferencesStore } from './stores/preferencesStore'

const detection = ref<VideoDetection | null>(null)
const loading = ref(false)
const error = ref('')
const preferences = usePreferencesStore()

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

function changeVolume(event: Event) {
  const input = event.target as HTMLInputElement

  execute('setVolume', Number(input.value))
}

onMounted(async () => {
  await preferences.load()

  if (preferences.settings.autoDetectOnOpen) {
    await execute('detect')
  }
})

async function saveCurrentVolume() {
  if (!detection.value?.video) return

  const volume = Math.round(
    detection.value.video.volume * 100
  )

  await preferences.save({
    preferredVolume: volume,
  })
}
</script>

<template>
  <main class="w-full p-5">

    <header class="flex items-center gap-3">
      <div class="rounded-xl bg-violet-600 p-3">
        <PictureInPicture2 :size="24" />
      </div>

      <div>
        <h1 class="text-xl font-bold">FloatVideo</h1>
        <p class="text-xs text-zinc-400">Free Edition</p>
      </div>
    </header>

    <section
      class="mt-5 space-y-4 rounded-xl border border-zinc-700 bg-zinc-900 p-4"
    >

      <div class="flex items-center justify-between">
        <h2 class="flex items-center gap-2 font-semibold">
          <Video :size="18" class="text-violet-400" />
          Control multimedia
        </h2>

        <button
          aria-label="Actualizar detección"
          title="Actualizar detección"
          :disabled="loading"
          @click="execute('detect')"
        >
          <RefreshCw
            :size="16"
            :class="{ 'animate-spin': loading }"
          />
        </button>
      </div>

      <p v-if="error" class="text-xs text-red-400">
        {{ error }}
      </p>

      <template v-if="detection?.video">

        <p class="font-medium text-emerald-400">
          Video detectado
        </p>

        <p class="text-sm text-zinc-400">
          {{ detection.title }}
        </p>

        <div class="flex items-center justify-between text-xs">

          <span class="rounded bg-zinc-800 px-2 py-1">
            {{ detection.video.width }}
            x
            {{ detection.video.height }}
          </span>

          <span class="text-zinc-400">
            {{ detection.video.paused
              ? 'Pausado'
              : 'No pausado' }}
          </span>

        </div>

        <button
          class="flex w-full items-center justify-center gap-2 rounded-lg bg-violet-600 p-3 font-medium hover:bg-violet-500 disabled:opacity-50"
          :disabled="loading"
          @click="execute('togglePiP')"
        >
          <PictureInPicture2 :size="18" />

          {{ detection.video.pipActive
            ? 'Cerrar ventana flotante'
            : 'Abrir ventana flotante' }}
        </button>

        <div
          class="grid grid-cols-2 gap-2"
        >

          <button
            class="flex items-center justify-center gap-2 rounded-lg bg-zinc-800 p-3"
            :disabled="loading"
            @click="execute('togglePlayback')"
          >
            <Play
              v-if="detection.video.paused"
              :size="16"
            />

            <Pause v-else :size="16" />

            {{ detection.video.paused
              ? 'Reproducir'
              : 'Pausar' }}
          </button>

          <button
            class="flex items-center justify-center gap-2 rounded-lg bg-zinc-800 p-3"
            :disabled="loading"
            @click="execute('toggleMute')"
          >
            <VolumeX
              v-if="detection.video.muted"
              :size="16"
            />

            <Volume2 v-else :size="16" />

            {{ detection.video.muted
              ? 'Activar sonido'
              : 'Silenciar' }}
          </button>

        </div>

        <div class="space-y-2">
          <div class="flex justify-between text-sm">
            <label for="volume">Volumen</label>

            <span class="text-zinc-400">
              {{ Math.round(detection.video.volume * 100) }}%
            </span>
          </div>

          <input
            id="volume"
            type="range"
            min="0"
            max="100"
            step="1"
            class="w-full accent-violet-500"
            :value="Math.round(detection.video.volume * 100)"
            :disabled="loading"
            @change="changeVolume"
          />
        </div>

      </template>

      <p v-else-if="loading" class="text-sm text-zinc-400">
        Buscando videos...
      </p>

      <p v-else-if="!error" class="text-sm text-zinc-400">
        {{ detection
          ? 'No se encontraron videos.'
          : 'Pulsa actualizar para buscar videos.' }}
      </p>

    </section>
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
            !detection?.video ||
            loading ||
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
            !detection?.video ||
            loading ||
            preferences.settings.preferredVolume === null
          "
          @click="execute(
            'setVolume',
            preferences.settings.preferredVolume ?? 0
          )"
        >
          Aplicar volumen guardado
        </button>

        <p
          v-if="preferences.error"
          class="text-xs text-red-400"
        >
          {{ preferences.error }}
        </p>

      </div>
    </details>

    <footer class="mt-5 text-center text-xs text-zinc-500">
      FloatVideo Free · v0.1.0
    </footer>

  </main>
</template>
