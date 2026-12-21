export type VideoAction =
  | 'detect'
  | 'togglePlayback'
  | 'toggleMute'
  | 'togglePiP'
  | 'setVolume'

export interface VideoInfo {
  width: number
  height: number
  duration: number | null
  currentTime: number
  paused: boolean
  muted: boolean
  volume: number
  pipActive: boolean
  pipAvailable: boolean
}

export interface VideoDetection {
  title: string
  total: number
  video: VideoInfo | null
  actionError?: string
}
