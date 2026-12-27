import { create } from 'zustand'
import type { AppState, CatStyle } from './types'

export type Tab = 'create' | 'react' | 'settings'

interface UI {
  app: AppState | null
  tab: Tab
  cat: number
  bones: boolean
  act: number
  setApp: (a: AppState) => void
  setTab: (t: Tab) => void
  setCat: (c: number) => void
  setBones: (b: boolean) => void
  setAct: (a: number) => void
}

export const useUI = create<UI>((set) => ({
  app: null,
  tab: 'create',
  cat: 0,
  bones: false,
  act: 0,
  setApp: (app) => set({ app }),
  setTab: (tab) => set({ tab }),
  setCat: (cat) => set({ cat, tab: 'create' }),
  setBones: (bones) => set({ bones }),
  setAct: (act) => set({ act }),
}))

/** The character being edited. Returns the stored item itself, so the selector stays stable. */
export function useCurrent(): { style: CatStyle; builtin: boolean } | null {
  return useUI((s) => s.app?.items.find((i) => i.style.id === s.app!.selected) ?? null)
}
