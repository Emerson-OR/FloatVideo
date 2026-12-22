const HOST_NAME = 'com.floatvideo.native_host'

let port = null
let pending = null
let queue = Promise.resolve()
let lifecycleTimer = null
let active = false
let windowAvailable = false
let startupUntil = 0

function clearLifecycleTimer() {
  clearTimeout(lifecycleTimer)
  lifecycleTimer = null
}

function closeConnection(message = 'Native host disconnected.') {
  clearLifecycleTimer()

  const currentPort = port

  port = null
  active = false
  windowAvailable = false

  if (pending) {
    const request = pending
    pending = null

    clearTimeout(request.timer)
    request.reject(new Error(message))
  }

  currentPort?.disconnect()
}

function scheduleLifecycle() {
  clearLifecycleTimer()

  if (!port) return

  lifecycleTimer = setTimeout(() => {
    lifecycleTimer = null

    if (active || windowAvailable ||
        Date.now() < startupUntil) {
      enqueueRequest({
        action: 'getStatus',
      }).catch(error => {
        console.warn('FloatVideo:', error.message)
      })
    } else if (!pending) {
      closeConnection()
    }
  }, active || windowAvailable ? 5000 : 1000)
}

function getPort() {
  if (port) return port

  const connection =
    chrome.runtime.connectNative(HOST_NAME)

  port = connection
  startupUntil = Date.now() + 15000

  connection.onMessage.addListener(message => {
    if (port !== connection || !pending) {
      return
    }

    const request = pending

    pending = null

    clearTimeout(request.timer)

    if (
      !message ||
      typeof message.ok !== 'boolean' ||
      (message.ok && message.action !== request.action)
    ) {
      request.reject(
        new Error('Invalid native host response.')
      )

      closeConnection()
      return
    }

    if (
      message.ok &&
      typeof message.active === 'boolean'
    ) {
      active = message.active
      windowAvailable = message.windowCount === 1
      scheduleLifecycle()
    }

    request.resolve(message)
  })

  connection.onDisconnect.addListener(() => {
    const error =
      chrome.runtime.lastError?.message ||
      'Native host disconnected.'

    if (port !== connection) return

    port = null
    active = false
    windowAvailable = false

    clearLifecycleTimer()

    if (pending) {
      const request = pending

      pending = null
      clearTimeout(request.timer)

      request.reject(new Error(error))
    }
  })

  return connection
}

function sendNativeRequest(message) {
  return new Promise((resolve, reject) => {
    clearLifecycleTimer()

    const connection = getPort()

    pending = {
      action: message.action,
      resolve,
      reject,
      timer: setTimeout(() => {
        closeConnection(
          'Native host response timed out.'
        )
      }, 8000),
    }

    try {
      connection.postMessage(message)
    } catch (error) {
      closeConnection(
        error instanceof Error
          ? error.message
          : 'Could not contact native host.'
      )
    }
  })
}

function enqueueRequest(message) {
  const result = queue.then(
    () => sendNativeRequest(message)
  )

  queue = result.catch(() => {})

  return result
}

chrome.runtime.onMessage.addListener(
  (message, sender, sendResponse) => {
    if (message?.target !== 'floatvideo-opacity') {
      return false
    }

    const allowedSender =
      sender.id === chrome.runtime.id &&
      sender.url === chrome.runtime.getURL('index.html')

    if (!allowedSender) {
      sendResponse({
        ok: false,
        error: 'Unauthorized sender.',
      })

      return false
    }

    const action = message.action

    const allowedActions = [
      'getStatus',
      'setOpacity',
      'restoreOpacity',
    ]

    if (!allowedActions.includes(action)) {
      sendResponse({
        ok: false,
        error: 'Invalid opacity action.',
      })

      return false
    }

    const request = { action }

    if (action === 'setOpacity') {
      const opacity = message.opacity

      if (
        !Number.isInteger(opacity) ||
        opacity < 10 ||
        opacity > 100
      ) {
        sendResponse({
          ok: false,
          error: 'Opacity must be between 10 and 100.',
        })

        return false
      }

      request.opacity = opacity
    }

    enqueueRequest(request)
      .then(response => sendResponse(response))
      .catch(error => {
        sendResponse({
          ok: false,
          error: error.message,
        })
      })

    return true
  }
)
