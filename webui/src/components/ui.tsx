import { useEffect, useState, type ReactNode } from 'react'
import { Slider, Switch as RSwitch, Tooltip } from 'radix-ui'
import { motion } from 'motion/react'
import { useThrottled, useThumb } from '../lib/hooks'
import type { CatStyle } from '../lib/types'

export const cx = (...c: (string | false | null | undefined)[]) => c.filter(Boolean).join(' ')

/** A round or pill button. `active` paints it gold. */
export function Btn({ active, className, children, ...p }: React.ButtonHTMLAttributes<HTMLButtonElement> & { active?: boolean }) {
  return (
    <button
      {...p}
      className={cx(
        'inline-flex items-center justify-center gap-2 rounded-full px-4 h-9 font-medium transition-all duration-150 ease-out-soft select-none',
        'active:scale-95 disabled:opacity-40 disabled:active:scale-100',
        active ? 'bg-gold text-gold-ink shadow-sm' : 'bg-card text-ink hover:brightness-95 dark:hover:brightness-125',
        className,
      )}
    >
      {children}
    </button>
  )
}

export function Tip({ label, children }: { label: string; children: ReactNode }) {
  return (
    <Tooltip.Root delayDuration={350}>
      <Tooltip.Trigger asChild>{children}</Tooltip.Trigger>
      <Tooltip.Portal>
        <Tooltip.Content sideOffset={6} className="pop z-50 rounded-lg bg-ink px-2.5 py-1.5 text-xs font-medium text-bg shadow-lg">
          {label}
        </Tooltip.Content>
      </Tooltip.Portal>
    </Tooltip.Root>
  )
}

export function Toggle({ checked, onChange, label, hint, disabled }: { checked: boolean; onChange: (v: boolean) => void; label: string; hint?: string; disabled?: boolean }) {
  return (
    <label className={cx('flex items-start justify-between gap-4 py-2.5', disabled && 'opacity-45')}>
      <span className="min-w-0">
        <span className="block text-[13.5px] font-semibold">{label}</span>
        {hint && <span className="mt-0.5 block text-xs leading-snug text-soft">{hint}</span>}
      </span>
      <Switch checked={checked} onChange={onChange} disabled={disabled} />
    </label>
  )
}

export function Switch({ checked, onChange, disabled, label }: { checked: boolean; onChange: (v: boolean) => void; disabled?: boolean; label?: string }) {
  return (
    <RSwitch.Root
      checked={checked}
      onCheckedChange={onChange}
      disabled={disabled}
      aria-label={label}
      className="relative mt-0.5 h-6 w-11 shrink-0 rounded-full bg-[color-mix(in_srgb,var(--soft)_35%,transparent)] transition-colors duration-200 data-[state=checked]:bg-gold"
    >
      <RSwitch.Thumb asChild>
        <motion.span layout transition={{ type: 'spring', stiffness: 600, damping: 34 }} className={cx('absolute top-[3px] block h-[18px] w-[18px] rounded-full bg-white shadow', checked ? 'right-[3px]' : 'left-[3px]')} />
      </RSwitch.Thumb>
    </RSwitch.Root>
  )
}

export function Section({ title, hint, children }: { title: string; hint?: string; children?: ReactNode }) {
  return (
    <div className="mb-3">
      <h2 className="text-[17px] font-bold tracking-tight">{title}</h2>
      {hint && <p className="mt-0.5 text-[12.5px] text-soft">{hint}</p>}
      {children}
    </div>
  )
}

export const Label = ({ children }: { children: ReactNode }) => <div className="mb-2 mt-4 text-[13px] font-semibold">{children}</div>
export const Divider = () => <div className="my-4 h-px bg-line" />

/** A slider with words at both ends, so you know what each side does. */
export function SliderField({ label, value, min, max, step, left, right, onChange, format }: { label: string; value: number; min: number; max: number; step?: number; left?: string; right?: string; onChange: (v: number) => void; format?: (v: number) => string }) {
  const [v, setV] = useState(value)
  const [drag, setDrag] = useState(false)
  useEffect(() => { if (!drag) setV(value) }, [value, drag])
  const send = useThrottled(onChange, 40)
  return (
    <div className="mb-3">
      <div className="mb-1.5 flex items-baseline justify-between">
        <span className="text-[13px] font-semibold">{label}</span>
        {format && <span className="text-xs tabular-nums text-soft">{format(v)}</span>}
      </div>
      <div className="flex items-center gap-3">
        {left && <span className="w-14 shrink-0 text-[11.5px] text-soft">{left}</span>}
        <Slider.Root
          value={[v]}
          min={min}
          max={max}
          step={step ?? (max - min) / 100}
          onValueChange={([x]) => { setDrag(true); setV(x); send(x) }}
          onValueCommit={([x]) => { onChange(x); setDrag(false) }}
          className="relative flex h-6 flex-1 touch-none items-center"
          aria-label={label}
        >
          <Slider.Track className="relative h-1.5 grow rounded-full bg-[color-mix(in_srgb,var(--soft)_28%,transparent)]">
            <Slider.Range className="absolute h-full rounded-full bg-gold" />
          </Slider.Track>
          <Slider.Thumb className="block h-5 w-5 rounded-full border-2 border-gold bg-white shadow-md transition-transform duration-150 hover:scale-110 focus-visible:scale-110 active:scale-95" />
        </Slider.Root>
        {right && <span className="w-14 shrink-0 text-right text-[11.5px] text-soft">{right}</span>}
      </div>
    </div>
  )
}

/** A choice shown as a picture of your character with that choice applied. */
export function Tile({ label, style, selected, onClick }: { label: string; style: CatStyle; selected: boolean; onClick: () => void }) {
  const src = useThumb(style)
  return (
    <motion.button
      layout
      whileHover={{ y: -2 }}
      whileTap={{ scale: 0.96 }}
      onClick={onClick}
      aria-pressed={selected}
      className={cx(
        'relative flex w-[92px] flex-col items-center rounded-2xl border px-2 pb-2 pt-2.5 transition-colors duration-150',
        selected ? 'border-gold bg-sel shadow-sm' : 'border-line bg-panel hover:bg-field',
      )}
    >
      <div className="h-[70px] w-[70px]">{src ? <img src={src} alt="" className="h-full w-full object-contain" draggable={false} /> : <div className="h-full w-full animate-pulse rounded-xl bg-card" />}</div>
      <span className="mt-1 w-full truncate text-center text-[11.5px] font-semibold">{label}</span>
    </motion.button>
  )
}
