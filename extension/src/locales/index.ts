import { computed } from 'vue'

import { es } from './es'
import { en } from './en'

import { usePreferencesStore } from '../stores/preferencesStore'

const messages = {
  es,
  en,
}

export function useLabels() {
  const preferences = usePreferencesStore()

  return computed(() => {
    return messages[preferences.settings.language]
  })
}
