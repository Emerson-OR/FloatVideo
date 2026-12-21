import {
  ref,
  onMounted,
  onBeforeUnmount,
} from 'vue'

import { runVideoAction } from '../services/videoService'
import { usePreferencesStore } from '../stores/preferencesStore'
import { useLabels } from '../locales'

import type {
  VideoAction,
  VideoDetection,
} from '../types/video'

const REFRESH_INTERVAL = 2000

export function useVideoController() {
  const preferences = usePreferencesStore()
  const labels = useLabels()

  const detection = ref<VideoDetection | null>(null)
  const loading = ref(false)
  const error = ref('')

  let refreshTimer: number | undefined
  let refreshing = false
  let disposed = false
  let revision = 0

  async function execute(
    action: VideoAction = 'detect',
    volume = 0,
  ) {
    if (loading.value || disposed) return

    revision++
    loading.value = true
    error.value = ''

    try {
      const result = await runVideoAction(action, volume)

      if (disposed) return

      detection.value = result
      error.value = result.actionError || ''
    } catch (err) {
      console.error(err)

      error.value =
        err instanceof Error
          ? err.message
          : labels.value.operationError
    } finally {
      loading.value = false
    }
  }

  async function refreshQuietly() {
    if (
      disposed ||
      loading.value ||
      refreshing ||
      detection.value === null
    ) {
      return
    }

    refreshing = true

    const currentRevision = revision

    try {
      const result = await runVideoAction('detect')

      if (
        !disposed &&
        !loading.value &&
        revision === currentRevision
      ) {
        detection.value = result
      }
    } catch (err) {
      if (
        !disposed &&
        revision === currentRevision
      ) {
        console.error(err)
        detection.value = null

        error.value =
          err instanceof Error
            ? err.message
            : labels.value.operationError
      }
    } finally {
      refreshing = false
    }
  }

  onMounted(async () => {
    await preferences.load()

    if (disposed) return

    if (preferences.settings.autoDetectOnOpen) {
      await execute('detect')
    }

    if (disposed) return

    refreshTimer = window.setInterval(
      refreshQuietly,
      REFRESH_INTERVAL,
    )
  })

  onBeforeUnmount(() => {
    disposed = true

    if (refreshTimer !== undefined) {
      window.clearInterval(refreshTimer)
    }
  })

  return {
    detection,
    loading,
    error,
    execute,
  }
}
