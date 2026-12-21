export interface OpacityStatus {
  windowCount: number
  active: boolean
  canControl: boolean
  opacity: number | null
}

type OpacityAction =
  | 'getStatus'
  | 'setOpacity'
  | 'restoreOpacity'

interface NativeResponse {
  ok: boolean
  action?: string
  error?: string
  windowCount?: number
  active?: boolean
  canControl?: boolean
  opacity?: number | null
  restored?: boolean
}

async function sendRequest(
  action: OpacityAction,
  opacity?: number,
): Promise<NativeResponse> {
  const response = await chrome.runtime.sendMessage({
    target: 'floatvideo-opacity',
    action,
    opacity,
  }) as NativeResponse | undefined

  if (!response?.ok) {
    throw new Error(
      response?.error ||
      'Native host is not available.'
    )
  }

  return response
}

function readStatus(
  response: NativeResponse,
): OpacityStatus {
  if (
    typeof response.windowCount !== 'number' ||
    typeof response.active !== 'boolean' ||
    typeof response.canControl !== 'boolean' ||
    (
      response.opacity !== null &&
      typeof response.opacity !== 'number'
    )
  ) {
    throw new Error('Invalid opacity status.')
  }

  return {
    windowCount: response.windowCount,
    active: response.active,
    canControl: response.canControl,
    opacity: response.opacity,
  }
}

export async function getOpacityStatus():
  Promise<OpacityStatus> {
  const response = await sendRequest('getStatus')

  return readStatus(response)
}

export async function setWindowOpacity(
  opacity: number,
): Promise<OpacityStatus> {
  const response = await sendRequest(
    'setOpacity',
    opacity,
  )

  return readStatus(response)
}

export async function restoreWindowOpacity():
  Promise<OpacityStatus> {
  await sendRequest('restoreOpacity')

  return getOpacityStatus()
}