export interface Preferences {
  autoDetectOnOpen: boolean
  preferredVolume: number | null
}

export const DEFAULT_PREFERENCES: Preferences = {
  autoDetectOnOpen: true,
  preferredVolume: null,
}
