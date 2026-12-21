export type Language = 'es' | 'en'

export interface Preferences {
  autoDetectOnOpen: boolean
  preferredVolume: number | null
  language: Language
}

export const DEFAULT_PREFERENCES: Preferences = {
  autoDetectOnOpen: true,
  preferredVolume: null,
  language: 'es',
}
