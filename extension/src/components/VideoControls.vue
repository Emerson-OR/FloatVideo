<script setup lang="ts">
import {
  PictureInPicture2,
  Video,
  RefreshCw,
  Play,
  Pause,
  Volume2,
  VolumeX,
} from '@lucide/vue'

import type {
  VideoAction,
  VideoDetection,
} from '../types/video'

import { useLabels } from '../locales'

const labels = useLabels()

defineProps<{
  detection: VideoDetection | null
  loading: boolean
  error: string
}>()

const emit = defineEmits<{
  action: [action: VideoAction, volume?: number]
}>()


function changeVolume(event: Event) {
  const input = event.target as HTMLInputElement

  emit('action', 'setVolume', Number(input.value))
}
</script>

<template>
  <section
    class="mt-5 space-y-4 rounded-xl border border-zinc-700 bg-zinc-900 p-4"
  >
    <div class="flex items-center justify-between">

      <h2 class="flex items-center gap-2 font-semibold">
        <Video :size="18" class="text-violet-400" />
        {{ labels.mediaControls }}
      </h2>

      <button
        :aria-label="labels.refresh"
        :title="labels.refresh"
        :disabled="loading"
        @click="emit('action', 'detect')"
      >
        <RefreshCw
          :size="16"
          :class="{ 'animate-spin': loading }"
        />
      </button>

    </div>

    <p
      v-if="error"
      class="text-xs text-red-400"
      role="alert"
    >
      {{ error }}
    </p>

    <template v-if="detection?.video">

      <p class="font-medium text-emerald-400">
        {{ labels.videoDetected }}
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
            ? labels.paused
            : labels.notPaused }}
        </span>

      </div>

      <button
        class="flex w-full items-center justify-center gap-2 rounded-lg bg-violet-600 p-3 font-medium hover:bg-violet-500 disabled:opacity-50"
        :disabled="loading"
        @click="emit('action', 'togglePiP')"
      >
        <PictureInPicture2 :size="18" />

        {{ detection.video.pipActive
            ? labels.closePiP
            : labels.openPiP }}
      </button>

      <div class="grid grid-cols-2 gap-2">

        <button
          class="flex items-center justify-center gap-2 rounded-lg bg-zinc-800 p-3 hover:bg-zinc-700 disabled:opacity-50"
          :disabled="loading"
          @click="emit('action', 'togglePlayback')"
        >
          <Play
            v-if="detection.video.paused"
            :size="16"
          />

          <Pause v-else :size="16" />

          {{ detection.video.paused
            ? labels.play
            : labels.pause }}
        </button>

        <button
          class="flex items-center justify-center gap-2 rounded-lg bg-zinc-800 p-3 hover:bg-zinc-700 disabled:opacity-50"
          :disabled="loading"
          @click="emit('action', 'toggleMute')"
        >
          <VolumeX
            v-if="detection.video.muted"
            :size="16"
          />

          <Volume2 v-else :size="16" />

          {{ detection.video.muted
            ? labels.unmute
            : labels.mute }}
        </button>

      </div>

      <div class="space-y-2">

        <div class="flex justify-between text-sm">
          <label for="volume">{{ labels.volume }}</label>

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
      {{ labels.searching }}
    </p>

    <p v-else-if="!error" class="text-sm text-zinc-400">
      {{ detection
        ? labels.noVideos
        : labels.scanPrompt }}
    </p>

  </section>
</template>
