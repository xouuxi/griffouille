import { useEffect, useState } from 'react'
import { HexColorPicker } from 'react-colorful'
import { Popover } from 'radix-ui'
import { motion } from 'motion/react'
import { Pipette } from 'lucide-react'
import { useThrottled } from '../lib/hooks'
import { cx, Label } from './ui'

const norm = (h: string) => h.replace('#', '').toUpperCase()
const valid = (h: string) => /^[0-9a-fA-F]{6}$/.test(h)

const RECENT_KEY = 'griffouille.recent'
const loadRecent = (): string[] => { try { return JSON.parse(localStorage.getItem(RECENT_KEY) ?? '[]') } catch { return [] } }
const saveRecent = (c: string) => {
  try { localStorage.setItem(RECENT_KEY, JSON.stringify([c, ...loadRecent().filter((x) => x !== c)].slice(0, 10))) } catch { /* private mode */ }
}

type EyeDropperCtor = new () => { open: () => Promise<{ sRGBHex: string }> }
const EyeDropper = (window as unknown as { EyeDropper?: EyeDropperCtor }).EyeDropper

function Dot({ color, selected, onClick, size = 34 }: { color: string; selected: boolean; onClick?: () => void; size?: number }) {
  return (
    <motion.button
      type="button"
      onClick={onClick}
      whileHover={{ scale: 1.14 }}
      whileTap={{ scale: 0.9 }}
      title={'#' + color}
      aria-label={'#' + color}
      aria-pressed={selected}
      className={cx('relative rounded-full shadow-[inset_0_0_0_1px_rgb(0_0_0/0.14)]', selected && 'ring-2 ring-ink ring-offset-2 ring-offset-panel')}
      style={{ width: size, height: size, background: '#' + color }}
    >
    </motion.button>
  )
}

/** The “any colour” picker: a colour square, a hue bar, a hex field, an eyedropper and your recent colours. */
function Picker({ value, onChange, onClose }: { value: string; onChange: (c: string) => void; onClose: () => void }) {
  const [hex, setHex] = useState(value)
  const [text, setText] = useState(value)
  const [recent] = useState(loadRecent)
  useEffect(() => { setHex(value); setText(value) }, [value])
  const push = useThrottled((c: string) => onChange(c), 45)
  const set = (c: string, immediate = false) => {
    const n = norm(c)
    setHex(n); setText(n)
    if (immediate) onChange(n); else push(n)
  }
  useEffect(() => () => saveRecent(hex), [hex])
  return (
    <div className="flex flex-col gap-3.5">
      <HexColorPicker className="picker" color={'#' + hex} onChange={(c) => set(c)} />
      <div className="flex items-center gap-2">
        <span className="h-9 w-9 shrink-0 rounded-full shadow-[inset_0_0_0_1px_rgb(0_0_0/0.18)]" style={{ background: '#' + hex }} />
        <div className="flex h-9 flex-1 items-center rounded-xl border border-line bg-field px-3 focus-within:border-gold">
          <span className="mr-1 text-soft">#</span>
          <input
            value={text}
            maxLength={7}
            spellCheck={false}
            aria-label="Code couleur"
            onChange={(e) => { const t = norm(e.target.value); setText(t); if (valid(t)) set(t) }}
            onBlur={() => setText(hex)}
            onKeyDown={(e) => { if (e.key === 'Enter') onClose() }}
            className="w-full bg-transparent font-mono text-[13px] uppercase outline-none"
          />
        </div>
        {EyeDropper && (
          <button
            type="button"
            title="Pipette : prendre une couleur à l'écran"
            onClick={async () => { try { const r = await new EyeDropper().open(); set(r.sRGBHex, true) } catch { /* cancelled */ } }}
            className="grid h-9 w-9 place-items-center rounded-xl bg-card transition hover:brightness-95 active:scale-95"
          >
            <Pipette size={16} />
          </button>
        )}
      </div>
      {recent.length > 0 && (
        <div>
          <div className="mb-1.5 text-[11.5px] font-semibold text-soft">Récentes</div>
          <div className="flex flex-wrap gap-1.5">
            {recent.map((c) => (
              <Dot key={c} color={c} size={24} selected={c === hex} onClick={() => set(c, true)} />
            ))}
          </div>
        </div>
      )}
    </div>
  )
}

/** A row of ready-made colours, then a “+” that opens the full picker. */
export function Swatches({ label, value, palette, onChange }: { label: string; value: string; palette: string[]; onChange: (c: string) => void }) {
  const current = norm(value)
  const inPalette = palette.some((p) => p === current)
  const [open, setOpen] = useState(false)
  return (
    <div>
      <Label>{label}</Label>
      <div className="flex flex-wrap items-center gap-x-2 gap-y-2.5 pl-1">
        {palette.map((c) => (
          <Dot key={c} color={c} selected={c === current} onClick={() => onChange(c)} />
        ))}
        <Popover.Root open={open} onOpenChange={setOpen}>
          <Popover.Trigger asChild>
            <motion.button
              type="button"
              whileHover={{ scale: 1.14 }}
              whileTap={{ scale: 0.9 }}
              aria-label="Autre couleur"
              title="Autre couleur…"
              className={cx('relative grid h-[34px] w-[34px] place-items-center rounded-full shadow-[inset_0_0_0_1px_rgb(0_0_0/0.14)]', !inPalette && 'ring-2 ring-ink ring-offset-2 ring-offset-panel')}
              style={{ background: inPalette ? 'conic-gradient(from 0deg, #ff4d4d, #ffd24d, #5dff7a, #4dd8ff, #6a5dff, #ff4dd8, #ff4d4d)' : '#' + current }}
            >
              <span className="grid h-[18px] w-[18px] place-items-center rounded-full bg-white/90 text-[15px] font-bold leading-none text-black/70">+</span>
            </motion.button>
          </Popover.Trigger>
          <Popover.Portal>
            <Popover.Content side="bottom" align="start" sideOffset={10} collisionPadding={16} className="pop z-50 rounded-3xl border border-line bg-panel p-4 shadow-card outline-none">
              <Picker value={current} onChange={onChange} onClose={() => setOpen(false)} />
              <Popover.Arrow className="fill-panel" />
            </Popover.Content>
          </Popover.Portal>
        </Popover.Root>
      </div>
    </div>
  )
}
