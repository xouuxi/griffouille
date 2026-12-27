import type { AppState, Patch, Settings } from './types'

/**
 * The link to the Windows app. Messages travel as text:
 *   to the app:   JSON  { t: "edit", ... }
 *   from the app: "s:<json>" state · "f:<base64 png>" a frame of the cat · "a:<n>" the move playing · "r:<json>" an answer
 */
interface WebView {
  postMessage(message: string): void
  addEventListener(type: 'message', listener: (e: MessageEvent<string>) => void): void
  addEventListener(type: 'sharedbufferreceived', listener: (e: { getBuffer(): ArrayBuffer }) => void): void
}
const host = (window as unknown as { chrome?: { webview?: WebView } }).chrome?.webview

export const inHost = !!host

export function send(t: string, payload: Record<string, unknown> = {}) {
  host?.postMessage(JSON.stringify({ t, ...payload }))
}

let nextId = 1
const pending = new Map<number, (v: unknown) => void>()

export function request<T>(op: string, args: Record<string, unknown>): Promise<T> {
  return new Promise((resolve) => {
    const id = nextId++
    pending.set(id, resolve as (v: unknown) => void)
    send('req', { id, op, args })
  })
}

type Listener<T> = (v: T) => void
const stateListeners = new Set<Listener<AppState>>()
const frameListeners = new Set<Listener<string>>()
const actListeners = new Set<Listener<number>>()

const sub = <T,>(set: Set<Listener<T>>) => (cb: Listener<T>) => {
  set.add(cb)
  return () => void set.delete(cb)
}
export const onState = sub(stateListeners)
export const onFrame = sub(frameListeners)
export const onAct = sub(actListeners)

/** The picture of the cat the app draws into, shared with this page without copying (480 x 440, RGBA). */
export let frameBuffer: ArrayBuffer | null = null
host?.addEventListener('sharedbufferreceived', (e) => { frameBuffer = e.getBuffer() })

host?.addEventListener('message', (e) => {
  const d = e.data
  if (typeof d !== 'string') return
  if (d.startsWith('f:')) frameListeners.forEach((l) => l(d.slice(2)))
  else if (d.startsWith('a:')) actListeners.forEach((l) => l(Number(d.slice(2))))
  else if (d.startsWith('s:')) {
    const s = JSON.parse(d.slice(2)) as AppState
    stateListeners.forEach((l) => l(s))
  } else if (d.startsWith('r:')) {
    const r = JSON.parse(d.slice(2)) as { id: number; data: unknown }
    pending.get(r.id)?.(r.data)
    pending.delete(r.id)
  }
})

window.addEventListener('error', (e) => send('log', { text: `${e.message} @ ${e.filename}:${e.lineno}` }))
window.addEventListener('unhandledrejection', (e) => send('log', { text: `promise: ${String(e.reason)}` }))

// ---- what the interface can ask for
export const api = {
  ready: () => send('ready'),
  select: (id: string) => send('select', { id }),
  edit: (patch: Patch) => send('edit', { patch }),
  undo: () => send('undo'),
  random: () => send('random'),
  duplicate: () => send('duplicate'),
  remove: (id: string) => send('delete', { id }),
  restore: () => send('restore'),
  setting: <K extends keyof Settings>(key: K, value: Settings[K]) => send('setting', { key, value }),
  play: (act: number) => send('play', { act }),
  bones: (on: boolean) => send('bones', { on }),
  turn: (dx: number) => send('turn', { dx }),
  picture: () => send('picture'),
  login: (on: boolean) => send('login', { on }),
  yarn: () => send('yarn'),
}
