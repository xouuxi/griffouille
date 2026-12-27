import { Moon, Sun } from 'lucide-react'
import { motion } from 'motion/react'
import { api } from '../lib/bridge'
import { useCurrent, useUI, type Tab } from '../lib/store'
import { useThumb } from '../lib/hooks'
import { cx, Switch, Tip } from './ui'

const TABS: { id: Tab; label: string }[] = [
  { id: 'create', label: 'Mon personnage' },
  { id: 'react', label: 'Réactions' },
  { id: 'settings', label: 'Réglages' },
]

function ThemeToggle({ dark }: { dark: boolean }) {
  const Item = ({ isDark, children, label }: { isDark: boolean; children: React.ReactNode; label: string }) => (
    <Tip label={label}>
      <button
        onClick={() => api.setting('theme', isDark ? 1 : 0)}
        aria-label={label}
        aria-pressed={dark === isDark}
        className={cx('relative grid h-8 w-9 place-items-center rounded-full transition-colors duration-200', dark === isDark ? 'text-gold-ink' : 'text-soft hover:text-ink')}
      >
        {dark === isDark && <motion.span layoutId="theme-pill" className="absolute inset-0 rounded-full bg-gold shadow-sm" transition={{ type: 'spring', stiffness: 500, damping: 36 }} />}
        <motion.span className="relative" animate={{ rotate: dark === isDark ? 0 : isDark ? -40 : 40, scale: dark === isDark ? 1 : 0.85 }} transition={{ type: 'spring', stiffness: 400, damping: 22 }}>
          {children}
        </motion.span>
      </button>
    </Tip>
  )
  return (
    <div className="flex items-center rounded-full bg-card p-1" role="group" aria-label="Thème">
      <Item isDark={false} label="Mode clair"><Sun size={17} /></Item>
      <Item isDark label="Mode sombre"><Moon size={17} /></Item>
    </div>
  )
}

export default function Header() {
  const app = useUI((s) => s.app)!
  const tab = useUI((s) => s.tab)
  const setTab = useUI((s) => s.setTab)
  const cur = useCurrent()
  const head = useThumb(cur!.style, 'head', 300)
  return (
    <header className="flex items-center gap-4 px-6 pb-2 pt-3">
      <div className="flex items-center gap-3">
        <div className="grid h-10 w-10 place-items-center overflow-hidden rounded-2xl bg-panel shadow-card">{head && <img src={head} alt="" className="h-9 w-9 object-contain" />}</div>
        <span className="text-xl font-extrabold tracking-tight">Griffouille</span>
      </div>
      <nav className="mx-auto flex gap-1 rounded-full bg-card p-1" aria-label="Sections">
        {TABS.map((t) => (
          <button key={t.id} onClick={() => setTab(t.id)} aria-current={tab === t.id} className={cx('relative h-9 rounded-full px-5 text-[13.5px] font-semibold transition-colors', tab === t.id ? 'text-gold-ink' : 'text-soft hover:text-ink')}>
            {tab === t.id && <motion.span layoutId="tab-pill" className="absolute inset-0 rounded-full bg-gold shadow-sm" transition={{ type: 'spring', stiffness: 450, damping: 36 }} />}
            <span className="relative">{t.label}</span>
          </button>
        ))}
      </nav>
      <div className="flex items-center gap-4">
        <ThemeToggle dark={app.dark} />
        <label className="flex items-center gap-2.5 text-[13px] font-semibold">
          <span className="w-[68px] text-right text-soft">{app.settings.enabled ? 'Activé' : 'Désactivé'}</span>
          <Switch checked={app.settings.enabled} onChange={(v) => api.setting('enabled', v)} label="Activer Griffouille" />
        </label>
      </div>
    </header>
  )
}
