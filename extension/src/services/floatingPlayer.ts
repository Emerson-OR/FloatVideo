// This function is injected into the video tab. Keep it self-contained:
// chrome.scripting.executeScript serializes the function without imports.
export async function toggleFloatingPlayer():
  Promise<{ error?: string }> {
  const api = (window as Window & {
    documentPictureInPicture?: {
      window: Window | null
      requestWindow(options: {
        width: number
        height: number
      }): Promise<Window>
    }
  }).documentPictureInPicture

  const existing = api?.window
  if (existing && !existing.closed &&
      existing.document.querySelector('[data-floatvideo-player]')) {
    existing.close()
    return {}
  }

  if (document.pictureInPictureElement) {
    await document.exitPictureInPicture()
    return {}
  }

  const videos = Array.from(document.querySelectorAll('video'))
  videos.sort((a, b) => {
    const aRect = a.getBoundingClientRect()
    const bRect = b.getBoundingClientRect()
    return bRect.width * bRect.height -
      aRect.width * aRect.height
  })
  const video = videos[0]

  if (!video) {
    return { error: 'No se encontraron videos.' }
  }

  if (!api) {
    await video.requestPictureInPicture()
    return {}
  }

  const originalParent = video.parentNode
  if (!originalParent) {
    return { error: 'No se puede mover este video.' }
  }

  let floatingWindow: Window
  try {
    floatingWindow = await api.requestWindow({
      width: 520,
      height: 320,
    })
  } catch (error) {
    return {
      error: error instanceof Error
        ? `${error.name}: ${error.message}`
        : String(error),
    }
  }

  const floatingDocument = floatingWindow.document
  floatingDocument.title = 'FloatVideo Picture-in-Picture'
  floatingDocument.documentElement.lang = 'es'

  const placeholder = document.createComment('FloatVideo video')
  originalParent.insertBefore(placeholder, video)
  const originalStyle = video.getAttribute('style')
  video.dataset.floatvideoPlayer = 'true'

  const style = floatingDocument.createElement('style')
  style.textContent = `
    * { box-sizing: border-box; }
    html, body { width: 100%; height: 100%; margin: 0; }
    body { background: #09090b; color: #f4f4f5;
      font: 13px system-ui, sans-serif; overflow: hidden; }
    #fv-root { position: relative; width: 100%; height: 100%; }
    #fv-video { width: 100%; height: 100%; display: grid;
      place-items: center; }
    #fv-video video { width: 100% !important; height: 100% !important;
      max-width: none !important; max-height: none !important;
      object-fit: contain !important; position: static !important;
      display: block !important; }
    #fv-menu-button { position: absolute; z-index: 3; top: 10px;
      right: 10px; width: 34px; height: 34px; border-radius: 9px;
      border: 1px solid #71717a; color: white;
      background: rgba(24, 24, 27, .9); cursor: pointer;
      font-size: 23px; line-height: 20px; }
    #fv-menu { position: absolute; z-index: 2; top: 0; right: 0;
      width: min(320px, 100%); height: 100%; padding: 48px 14px 14px;
      overflow: auto; background: rgba(18, 18, 24, .97);
      box-shadow: -8px 0 24px #0009; display: none; }
    #fv-menu.open { display: block; }
    #fv-menu h2 { font-size: 15px; margin: 4px 0 12px; }
    #fv-menu h3 { font-size: 13px; margin: 16px 0 8px; }
    #fv-menu button, #fv-menu select { color: white;
      background: #27272a; border: 1px solid #52525b;
      border-radius: 7px; padding: 7px; cursor: pointer; }
    #fv-menu button:hover { background: #3f3f46; }
    #fv-menu button:disabled, #fv-menu input:disabled {
      opacity: .5; cursor: not-allowed; }
    #fv-menu input[type=range] { width: 100%; accent-color: #8b5cf6; }
    .fv-row { display: flex; gap: 6px; align-items: center;
      justify-content: space-between; margin: 7px 0; }
    .fv-row button { flex: 1; }
    .fv-stack { display: grid; gap: 7px; }
    #fv-error { color: #fca5a5; min-height: 1em; }
    #fv-status { color: #a1a1aa; min-height: 1em; }
  `
  floatingDocument.head.append(style)

  const root = floatingDocument.createElement('div')
  root.id = 'fv-root'
  root.innerHTML = `
    <div id="fv-video"></div>
    <button id="fv-menu-button" type="button" aria-label="Controles de FloatVideo"
      aria-expanded="false">⋮</button>
    <aside id="fv-menu" aria-label="Controles de FloatVideo">
      <h2>FloatVideo</h2>
      <div id="fv-error" role="alert"></div>
      <h3 id="fv-media-heading"></h3>
      <div class="fv-row">
        <button id="fv-play" type="button"></button>
        <button id="fv-mute" type="button"></button>
      </div>
      <div class="fv-row"><label id="fv-volume-label" for="fv-volume"></label>
        <span id="fv-volume-value"></span></div>
      <input id="fv-volume" type="range" min="0" max="100" step="1">
      <h3 id="fv-opacity-heading"></h3>
      <div id="fv-status"></div>
      <div class="fv-row"><label id="fv-opacity-label" for="fv-opacity"></label>
        <span id="fv-opacity-value"></span></div>
      <input id="fv-opacity" type="range" min="10" max="100" step="1">
      <div class="fv-stack"><button id="fv-restore" type="button"></button></div>
      <h3 id="fv-preferences-heading"></h3>
      <div class="fv-row"><label id="fv-language-label" for="fv-language"></label>
        <select id="fv-language"><option value="es">Español</option>
          <option value="en">English</option></select></div>
      <div class="fv-row"><span id="fv-auto-label"></span>
        <button id="fv-auto" type="button"></button></div>
      <div class="fv-row"><span id="fv-saved-label"></span>
        <span id="fv-saved-value"></span></div>
      <div class="fv-stack">
        <button id="fv-save-volume" type="button"></button>
        <button id="fv-apply-volume" type="button"></button>
        <button id="fv-close" type="button"></button>
      </div>
    </aside>
  `
  floatingDocument.body.append(root)
  const element = (id: string) =>
    floatingDocument.getElementById(id) as HTMLElement
  element('fv-video').append(video)

  const translations = {
    es: {
      menu: 'Controles de FloatVideo',
      media: 'Control multimedia',
      play: 'Reproducir',
      pause: 'Pausar',
      mute: 'Silenciar',
      unmute: 'Activar sonido',
      volume: 'Volumen',
      opacity: 'Transparencia de ventana',
      opacityLabel: 'Opacidad',
      restore: 'Restaurar opacidad',
      preferences: 'Preferencias',
      language: 'Idioma',
      auto: 'Detección automática',
      enabled: 'Activada',
      disabled: 'Desactivada',
      saved: 'Volumen preferido',
      notSaved: 'Sin guardar',
      save: 'Guardar volumen actual',
      apply: 'Aplicar volumen guardado',
      close: 'Cerrar ventana flotante',
      noWindow: 'No se puede controlar esta ventana.',
    },
    en: {
      menu: 'FloatVideo controls',
      media: 'Media controls',
      play: 'Play',
      pause: 'Pause',
      mute: 'Mute',
      unmute: 'Unmute',
      volume: 'Volume',
      opacity: 'Window transparency',
      opacityLabel: 'Opacity',
      restore: 'Restore opacity',
      preferences: 'Preferences',
      language: 'Language',
      auto: 'Automatic detection',
      enabled: 'Enabled',
      disabled: 'Disabled',
      saved: 'Preferred volume',
      notSaved: 'Not saved',
      save: 'Save current volume',
      apply: 'Apply saved volume',
      close: 'Close floating window',
      noWindow: 'This window cannot be controlled.',
    },
  }

  type Preferences = {
    autoDetectOnOpen: boolean
    preferredVolume: number | null
    language: 'es' | 'en'
  }
  let preferences: Preferences = {
    autoDetectOnOpen: true,
    preferredVolume: null,
    language: 'es',
  }
  const storageKey = 'floatvideo_preferences'
  const volume = element('fv-volume') as HTMLInputElement
  const opacity = element('fv-opacity') as HTMLInputElement
  const language = element('fv-language') as HTMLSelectElement
  const menu = element('fv-menu')
  const menuButton = element('fv-menu-button')
  let opacityTimer: ReturnType<typeof setTimeout> | undefined

  function render() {
    const labels = translations[preferences.language]
    floatingDocument.documentElement.lang = preferences.language
    menuButton.setAttribute('aria-label', labels.menu)
    menu.setAttribute('aria-label', labels.menu)
    element('fv-media-heading').textContent = labels.media
    element('fv-play').textContent = video.paused
      ? labels.play : labels.pause
    element('fv-mute').textContent = video.muted
      ? labels.unmute : labels.mute
    element('fv-volume-label').textContent = labels.volume
    volume.value = String(Math.round(video.volume * 100))
    element('fv-volume-value').textContent = volume.value + '%'
    element('fv-opacity-heading').textContent = labels.opacity
    element('fv-opacity-label').textContent = labels.opacityLabel
    element('fv-restore').textContent = labels.restore
    element('fv-preferences-heading').textContent = labels.preferences
    element('fv-language-label').textContent = labels.language
    language.value = preferences.language
    element('fv-auto-label').textContent = labels.auto
    element('fv-auto').textContent = preferences.autoDetectOnOpen
      ? labels.enabled : labels.disabled
    element('fv-saved-label').textContent = labels.saved
    element('fv-saved-value').textContent =
      preferences.preferredVolume === null
        ? labels.notSaved
        : preferences.preferredVolume + '%'
    element('fv-save-volume').textContent = labels.save
    element('fv-apply-volume').textContent = labels.apply;
    (element('fv-apply-volume') as HTMLButtonElement).disabled =
      preferences.preferredVolume === null
    element('fv-close').textContent = labels.close
  }

  async function savePreferences() {
    await chrome.storage.local.set({ [storageKey]: preferences })
    render()
  }

  async function nativeRequest(action: string, value?: number) {
    const response = await chrome.runtime.sendMessage({
      target: 'floatvideo-opacity',
      action,
      opacity: value,
    }) as {
      ok: boolean
      error?: string
      canControl?: boolean
      opacity?: number | null
    }
    if (!response?.ok) {
      throw new Error(response?.error || 'Native host is not available.')
    }
    return response
  }

  async function refreshOpacity() {
    try {
      const status = await nativeRequest('getStatus')
      const canControl = status.canControl === true
      opacity.disabled = !canControl
      element('fv-status').textContent = canControl
        ? '' : translations[preferences.language].noWindow
      if (typeof status.opacity === 'number' &&
          floatingDocument.activeElement !== opacity) {
        opacity.value = String(status.opacity)
        element('fv-opacity-value').textContent =
          status.opacity + '%'
      }
      element('fv-error').textContent = ''
    } catch (error) {
      opacity.disabled = true
      element('fv-error').textContent =
        error instanceof Error ? error.message : String(error)
    }
  }

  menuButton.addEventListener('click', () => {
    const open = menu.classList.toggle('open')
    menuButton.setAttribute('aria-expanded', String(open))
    if (open) void refreshOpacity()
  })
  element('fv-play').addEventListener('click', async () => {
    try {
      if (video.paused) await video.play()
      else video.pause()
      render()
    } catch (error) {
      element('fv-error').textContent =
        error instanceof Error ? error.message : String(error)
    }
  })
  element('fv-mute').addEventListener('click', () => {
    video.muted = !video.muted
    render()
  })
  volume.addEventListener('input', () => {
    video.volume = Number(volume.value) / 100
    render()
  })
  opacity.addEventListener('input', () => {
    element('fv-opacity-value').textContent = opacity.value + '%'
    clearTimeout(opacityTimer)
    opacityTimer = setTimeout(async () => {
      try {
        await nativeRequest('setOpacity', Number(opacity.value))
        element('fv-error').textContent = ''
      } catch (error) {
        element('fv-error').textContent =
          error instanceof Error ? error.message : String(error)
      }
    }, 100)
  })
  element('fv-restore').addEventListener('click', async () => {
    try {
      await nativeRequest('restoreOpacity')
      await refreshOpacity()
    } catch (error) {
      element('fv-error').textContent =
        error instanceof Error ? error.message : String(error)
    }
  })
  language.addEventListener('change', async () => {
    preferences.language = language.value === 'en' ? 'en' : 'es'
    await savePreferences()
  })
  element('fv-auto').addEventListener('click', async () => {
    preferences.autoDetectOnOpen = !preferences.autoDetectOnOpen
    await savePreferences()
  })
  element('fv-save-volume').addEventListener('click', async () => {
    preferences.preferredVolume = Math.round(video.volume * 100)
    await savePreferences()
  })
  element('fv-apply-volume').addEventListener('click', () => {
    if (preferences.preferredVolume !== null) {
      video.volume = preferences.preferredVolume / 100
      render()
    }
  })
  element('fv-close').addEventListener('click', () => {
    floatingWindow.close()
  })
  video.addEventListener('play', render)
  video.addEventListener('pause', render)
  video.addEventListener('volumechange', render)

  let restored = false
  floatingWindow.addEventListener('pagehide', () => {
    if (restored) return
    restored = true
    clearTimeout(opacityTimer)
    video.removeEventListener('play', render)
    video.removeEventListener('pause', render)
    video.removeEventListener('volumechange', render)
    if (placeholder.parentNode) {
      placeholder.parentNode.replaceChild(video, placeholder)
    } else if (originalParent.isConnected) {
      originalParent.appendChild(video)
    }
    if (originalStyle === null) video.removeAttribute('style')
    else video.setAttribute('style', originalStyle)
    delete video.dataset.floatvideoPlayer
  }, { once: true })

  try {
    const saved = (await chrome.storage.local.get(storageKey))[
      storageKey
    ] as Partial<Preferences> | undefined
    if (saved) {
      preferences = {
        autoDetectOnOpen:
          typeof saved.autoDetectOnOpen === 'boolean'
            ? saved.autoDetectOnOpen : true,
        preferredVolume:
          typeof saved.preferredVolume === 'number'
            ? Math.min(100, Math.max(0, saved.preferredVolume))
            : null,
        language: saved.language === 'en' ? 'en' : 'es',
      }
    }
  } catch (error) {
    element('fv-error').textContent =
      error instanceof Error ? error.message : String(error)
  }

  render()
  opacity.disabled = true
  element('fv-opacity-value').textContent = '100%'
  const statusTimer = setInterval(() => {
    if (menu.classList.contains('open')) {
      void refreshOpacity()
    }
  }, 2500)
  floatingWindow.addEventListener('pagehide', () => {
    clearInterval(statusTimer)
  }, { once: true })
  return {}
}
