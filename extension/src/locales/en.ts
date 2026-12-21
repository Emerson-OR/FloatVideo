import type { es } from './es'

export const en: Record<keyof typeof es, string> = {
  freeEdition: 'Free Edition',
  mediaControls: 'Media controls',
  videoDetected: 'Video detected',
  paused: 'Paused',
  notPaused: 'Not paused',

  openPiP: 'Open floating window',
  closePiP: 'Close floating window',

  play: 'Play',
  pause: 'Pause',
  mute: 'Mute',
  unmute: 'Unmute',
  volume: 'Volume',

  refresh: 'Refresh detection',
  searching: 'Searching for videos...',
  noVideos: 'No videos found.',
  scanPrompt: 'Click refresh to search for videos.',

  preferences: 'Preferences',
  autoDetection: 'Automatic detection',
  enabled: 'Enabled',
  disabled: 'Disabled',

  preferredVolume: 'Preferred volume',
  notSaved: 'Not saved',
  saveVolume: 'Save current volume',
  applyVolume: 'Apply saved volume',

  language: 'Language',
  operationError: 'The operation could not be completed.',
  windowOpacity: 'Window transparency',
  opacity: 'Opacity',
  opacityActive: 'Transparency enabled',
  opacityReady: 'Floating window available',
  opacityNoWindow: 'Open a floating window.',
  opacityMultipleWindows: 'Keep only one floating window open.',
  opacityUnavailable: 'This window cannot be controlled.',
  opacityConnecting: 'Checking window...', 
  restoreOpacity: 'Restore opacity',
}
