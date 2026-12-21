import { defineStore } from 'pinia'
import { ref } from 'vue'

import {
  DEFAULT_PREFERENCES,
  type Preferences,
} from '../types/preferences'

const STORAGE_KEY = 'floatvideo_preferences'

export const usePreferencesStore = defineStore(
  'preferences',
  () => {

    const settings = ref<Preferences>({
      ...DEFAULT_PREFERENCES,
    })

    const ready = ref(false)
    const saving = ref(false)
    const error = ref('')

    async function load() {
      error.value = ''

      try {
        const result = await chrome.storage.local.get(
          STORAGE_KEY
        )

        const saved = result[STORAGE_KEY] as
          Partial<Preferences> | undefined

        const savedVolume = saved?.preferredVolume

        settings.value = {
          autoDetectOnOpen:
            typeof saved?.autoDetectOnOpen === 'boolean'
              ? saved.autoDetectOnOpen
              : DEFAULT_PREFERENCES.autoDetectOnOpen,

          preferredVolume:
            typeof savedVolume === 'number' &&
              Number.isFinite(savedVolume)
                ? Math.min(100, Math.max(0, savedVolume))
                : null,
          language:
            saved?.language === 'en' ? 'en' : 'es',
        }
      } catch (err) {
        console.error(err)
        error.value = 'No se pudieron cargar las preferencias.'
      } finally {
        ready.value = true
      }
    }

    async function save(changes: Partial<Preferences>) {
      if (saving.value) return

      saving.value = true
      error.value = ''

      try {
        const updated = {
          ...settings.value,
          ...changes,
        }

        await chrome.storage.local.set({
          [STORAGE_KEY]: updated,
        })

        settings.value = updated
      } catch (err) {
        console.error(err)
        error.value = 'No se pudieron guardar las preferencias.'
      } finally {
        saving.value = false
      }
    }

    return {
      settings,
      ready,
      saving,
      error,
      load,
      save,
    }
  },
)
