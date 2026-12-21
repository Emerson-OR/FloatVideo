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

function changeVolume(event: Event) {
  const input = event.target as HTMLInputElement

  execute('setVolume', Number(input.value))
}

onMounted(() => execute('detect'))
</script>

<template>
  <main class="w-[340px] p-5">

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
        No se encontraron videos.
      </p>

    </section>

    <footer class="mt-5 text-center text-xs text-zinc-500">
      FloatVideo Free · v0.1.0
    </footer>

  </main>
</template>
