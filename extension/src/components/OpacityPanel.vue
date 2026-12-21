<script setup lang="ts">
import {
  ref,
  onMounted,
  onUnmounted,
} from 'vue'

import {
  Layers,
  RefreshCw,
  RotateCcw,
} from '@lucide/vue'

import { useLabels } from '../locales'

import {
  getOpacityStatus,
  setWindowOpacity,
  restoreWindowOpacity,
} from '../services/opacityService'

import type {
  OpacityStatus,
} from '../services/opacityService'

const labels = useLabels()

const status = ref<OpacityStatus | null>(null)
const opacity = ref(100)

const busy = ref(false)
const restoring = ref(false)
const error = ref('')

let desiredOpacity: number | null = null

let updateTimer:
  ReturnType<typeof setTimeout> | undefined

let refreshTimer:
  ReturnType<typeof setInterval> | undefined

let disposed = false

function applyStatus(result: OpacityStatus) {
  status.value = result

  if (!result.canControl) {
    desiredOpacity = null
  }

  if (desiredOpacity === null) {
    opacity.value = result.opacity ?? 100
  }
}

function handleError(err: unknown) {
  desiredOpacity = null

  error.value =
    err instanceof Error
      ? err.message
      : 'Opacity request failed.'
}

async function refresh() {
  if (busy.value || disposed) return

  busy.value = true
  error.value = ''

  try {
    const result = await getOpacityStatus()

    if (!disposed) {
      applyStatus(result)
    }
  } catch (err) {
    if (!disposed) {
      handleError(err)
    }
  } finally {
    busy.value = false

    schedulePendingUpdate()
  }
}

function schedulePendingUpdate() {
  clearTimeout(updateTimer)

  if (desiredOpacity === null || disposed) {
    return
  }

  updateTimer = setTimeout(() => {
    void flushOpacity()
  }, 100)
}

function changeOpacity(event: Event) {
  const input =
    event.target as HTMLInputElement

  const value = Number(input.value)

  opacity.value = value
  desiredOpacity = value

  schedulePendingUpdate()
}

async function flushOpacity() {
  if (
    disposed ||
    busy.value ||
    desiredOpacity === null
  ) {
    return
  }

  const value = desiredOpacity

  desiredOpacity = null
  busy.value = true
  error.value = ''

  try {
    const result =
      await setWindowOpacity(value)

    if (!disposed) {
      applyStatus(result)
    }
  } catch (err) {
    if (!disposed) {
      handleError(err)
    }
  } finally {
    busy.value = false

    schedulePendingUpdate()
  }
}

async function restore() {
  if (busy.value || disposed) return

  clearTimeout(updateTimer)

  desiredOpacity = null
  busy.value = true
  restoring.value = true
  error.value = ''

  try {
    const result = await restoreWindowOpacity()

    if (!disposed) {
      applyStatus(result)
    }
  } catch (err) {
    if (!disposed) {
      handleError(err)
    }
  } finally {
    busy.value = false
    restoring.value = false
  }
}

onMounted(() => {
  void refresh()

  refreshTimer = setInterval(() => {
    if (
      !busy.value &&
      !error.value &&
      desiredOpacity === null
    ) {
      void refresh()
    }
  }, 2500)
})

onUnmounted(() => {
  disposed = true
  desiredOpacity = null

  clearTimeout(updateTimer)
  clearInterval(refreshTimer)
})
</script>

<template>
  <section
    class="mt-4 space-y-4 rounded-xl border border-zinc-700 bg-zinc-900 p-4"
  >
    <div class="flex items-center justify-between">

      <h2 class="flex items-center gap-2 font-semibold">
        <Layers
          :size="18"
          class="text-violet-400"
        />

        {{ labels.windowOpacity }}
      </h2>

      <button
        :aria-label="labels.refresh"
        :title="labels.refresh"
        :disabled="busy"
        class="disabled:opacity-50"
        @click="refresh"
      >
        <RefreshCw
          :size="16"
          :class="{ 'animate-spin': busy }"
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

    <template v-else>

      <p
        v-if="!status"
        class="text-xs text-zinc-400"
      >
        {{ labels.opacityConnecting }}
      </p>

      <p
        v-else-if="status.canControl"
        class="text-xs text-emerald-400"
      >
        {{ status.active
          ? labels.opacityActive
          : labels.opacityReady }}
      </p>

      <p
        v-else
        class="text-xs text-zinc-400"
      >
        {{ status.windowCount === 0
          ? labels.opacityNoWindow
          : status.windowCount > 1
            ? labels.opacityMultipleWindows
            : labels.opacityUnavailable }}
      </p>

    </template>

    <div class="space-y-2">

      <div class="flex items-center justify-between">

        <label
          for="window-opacity"
          class="text-sm text-zinc-400"
        >
          {{ labels.opacity }}
        </label>

        <span class="text-lg font-semibold text-violet-400">
          {{ opacity }}%
        </span>

      </div>

      <input
        id="window-opacity"
        type="range"
        min="10"
        max="100"
        step="1"
        class="w-full accent-violet-500 disabled:opacity-40"
        :value="opacity"
        :disabled="
          !status?.canControl ||
          restoring ||
          !!error
        "
        @input="changeOpacity"
      />

      <div class="flex justify-between text-xs text-zinc-500">
        <span>10%</span>
        <span>100%</span>
      </div>

    </div>

    <button
      class="flex w-full items-center justify-center gap-2 rounded-lg bg-zinc-800 p-3 text-sm hover:bg-zinc-700 disabled:opacity-50"
      :disabled="busy || (!status?.active && !error)"
      @click="restore"
    >
      <RotateCcw :size="16" />

      {{ labels.restoreOpacity }}
    </button>

  </section>
</template> 