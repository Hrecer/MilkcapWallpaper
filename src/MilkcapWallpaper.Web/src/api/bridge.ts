import type { MockBridgeHandler } from './mock'

export interface BridgeErrorBody {
  message: string
  type?: string
}

export interface BridgeRequest {
  id: number
  method: string
  params: Record<string, unknown>
}

export interface BridgeResponse {
  id: number
  ok: boolean
  result?: unknown
  error?: BridgeErrorBody
}

export interface BridgeEvent<T = unknown> {
  event: string
  data: T
}

type Listener = (data: unknown) => void

const pending = new Map<number, { resolve: (value: unknown) => void; reject: (error: Error) => void; timer: number }>()
const listeners = new Map<string, Listener[]>()
export const eventLog: BridgeEvent[] = []
let nextId = 1

function nativeBridge(): { postMessage(message: unknown): void; addEventListener(type: 'message', listener: (event: MessageEvent) => void): void } | undefined {
  return window.chrome?.webview
}

const native = nativeBridge()

// 开发环境且无原生桥宿主时，回退到本地模拟实现。
export const isMockMode = import.meta.env.DEV && !native

export function isBridgeAvailable(): boolean {
  return native !== undefined
}

function dispatchEvent(message: BridgeEvent) {
  if (eventLog.length >= 200) eventLog.shift()
  eventLog.push(message)
  for (const listener of listeners.get(message.event) ?? []) {
    try {
      listener(message.data)
    } catch (error) {
      console.error('[bridge] listener error', error)
    }
  }
}

native?.addEventListener('message', (event: MessageEvent) => {
  const message = event.data as BridgeResponse | BridgeEvent | undefined
  if (!message || typeof message !== 'object') return

  if ('id' in message && typeof message.id === 'number' && pending.has(message.id)) {
    const entry = pending.get(message.id)!
    pending.delete(message.id)
    window.clearTimeout(entry.timer)
    if (message.ok) {
      entry.resolve(message.result)
    } else {
      entry.reject(new Error(message.error?.message || 'bridge error'))
    }
    return
  }

  if ('event' in message && typeof message.event === 'string') {
    dispatchEvent(message)
  }
})

let mockHandler: Promise<MockBridgeHandler> | null = null

export function call<T = unknown>(method: string, params: Record<string, unknown> = {}, timeoutMs = 15_000): Promise<T> {
  if (!native) {
    if (!isMockMode) {
      return Promise.reject(new Error('WebView2 bridge unavailable'))
    }
    mockHandler ??= import('./mock').then((module) => module.createMockBridge(dispatchEvent))
    return mockHandler.then((handle) => handle(method, params)) as Promise<T>
  }
  return new Promise<T>((resolve, reject) => {
    const id = nextId++
    const timer = window.setTimeout(() => {
      pending.delete(id)
      reject(new Error(`timeout: ${method}`))
    }, timeoutMs)
    pending.set(id, {
      resolve: (value) => resolve(value as T),
      reject,
      timer,
    })
    native.postMessage({ id, method, params } satisfies BridgeRequest)
  })
}

export function on<T = unknown>(event: string, listener: (data: T) => void): () => void {
  const list = listeners.get(event) ?? []
  list.push(listener as Listener)
  listeners.set(event, list)
  return () => {
    const current = listeners.get(event) ?? []
    listeners.set(event, current.filter((item) => item !== listener))
  }
}
