/** One character, as the Windows app describes it. Colours are "RRGGBB" with no #. Enums are numbers. */
export interface CatStyle {
  id: string
  name: string
  animal: number
  pattern: number
  fur: string
  fur2: string
  eye: string
  pupil: string
  pupilSize: number
  eyeSize: number
  outline: string
  outlineWidth: number
  inner: string
  nose: boolean
  accent: string
  accessory: number
  accessoryColor: string
  chub: number
  head: number
  ears: number
  tail: number
  fluff: number
  word: string
  emoji: string
  imageFile: string | null
}

export interface StyleItem {
  style: CatStyle
  builtin: boolean
}

export interface Settings {
  enabled: boolean
  hidePointer: boolean
  showDot: boolean
  naps: boolean
  sounds: boolean
  speech: boolean
  jumps: boolean
  reactErrors: boolean
  reactLoading: boolean
  typingMode: number
  theme: number
  size: number
  opacity: number
  dotSize: number
  soundVolume: number
}

export interface AppState {
  selected: string
  items: StyleItem[]
  settings: Settings
  acts: string[]
  canUndo: boolean
  atLogin: boolean
  dark: boolean
  accent: string | null
  yarn: boolean
  hiddenCount: number
}

export type Patch = Partial<Omit<CatStyle, 'id'>>
