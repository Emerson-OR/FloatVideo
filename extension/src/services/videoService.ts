import type {
  VideoAction,
  VideoDetection,
} from '../types/video'
import { toggleFloatingPlayer } from './floatingPlayer'

export async function runVideoAction(
  action: VideoAction = 'detect',
  volume: number = 0,
): Promise<VideoDetection> {

  const [tab] = await chrome.tabs.query({
    active: true,
    currentWindow: true,
  })

  if (tab?.id === undefined) {
    throw new Error('No hay una pestaña activa disponible.')
  }

  let floatingError = ''
  if (action === 'togglePiP') {
    const [floatingResult] = await chrome.scripting.executeScript({
      target: { tabId: tab.id },
      func: toggleFloatingPlayer,
    })
    floatingError = floatingResult?.result?.error || ''
  }

  const results = await chrome.scripting.executeScript({
    target: {
      tabId: tab.id,
    },

    args: [action === 'togglePiP' ? 'detect' : action, volume],

    func: async (
      action: VideoAction,
      volume: number,
    ): Promise<VideoDetection> => {

      const videos = Array.from(
        document.querySelectorAll('video')
      )

      videos.sort((a, b) => {
        const rectA = a.getBoundingClientRect()
        const rectB = b.getBoundingClientRect()

        return (
          rectB.width * rectB.height -
          rectA.width * rectA.height
        )
      })

      const pipElement = document.pictureInPictureElement
      const floatingWindow = (window as Window & {
        documentPictureInPicture?: { window: Window | null }
      }).documentPictureInPicture?.window
      const floatingVideo = floatingWindow && !floatingWindow.closed
        ? floatingWindow.document.querySelector(
          'video[data-floatvideo-player]'
        ) as HTMLVideoElement | null
        : null

      const video =
        floatingVideo ??
        (pipElement instanceof HTMLVideoElement
          ? pipElement
          : videos[0])

      if (!video) {
        return {
          title: document.title,
          total: videos.length,
          video: null,
        }
      }

      let actionError = ''

      try {
        switch (action) {

          case 'togglePlayback':
            if (video.paused) {
              await video.play()
            } else {
              video.pause()
            }
            break

          case 'toggleMute':
            video.muted = !video.muted
            break

          case 'setVolume':
            video.volume = Math.min(
              1,
              Math.max(0, volume / 100)
            )
            break

        }
      } catch (err) {
        actionError =
          err instanceof Error
            ? `${err.name}: ${err.message}`
            : String(err)
      }

      return {
        title: document.title,
        total: videos.length,

        actionError: actionError || undefined,

        video: {
          width: video.videoWidth,
          height: video.videoHeight,

          duration: Number.isFinite(video.duration)
            ? video.duration
            : null,

          currentTime: video.currentTime,
          paused: video.paused,
          muted: video.muted,
          volume: video.volume,

          pipActive:
            document.pictureInPictureElement === video ||
            floatingVideo === video,

          pipAvailable:
            !!(window as Window & {
              documentPictureInPicture?: object
            }).documentPictureInPicture ||
            (document.pictureInPictureEnabled &&
              !video.disablePictureInPicture &&
              typeof video.requestPictureInPicture === 'function'),
        },
      }
    },
  })

  const result = results[0]?.result

  if (!result) {
    throw new Error('No se recibió información del video.')
  }

  if (floatingError) result.actionError = floatingError
  return result
}

export function detectVideo(): Promise<VideoDetection> {
  return runVideoAction('detect')
}
