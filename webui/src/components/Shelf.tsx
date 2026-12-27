import { AnimatePresence, motion } from 'motion/react'
import { Trash2 } from 'lucide-react'
import { api } from '../lib/bridge'
import { useUI } from '../lib/store'
import { useThumb } from '../lib/hooks'
import type { StyleItem } from '../lib/types'
import { cx } from './ui'

function Card({ item, selected, canDelete, onDelete }: { item: StyleItem; selected: boolean; canDelete: boolean; onDelete: () => void }) {
  const src = useThumb(item.style)
  return (
    <motion.div
      layout
      initial={{ opacity: 0, scale: 0.85 }}
      animate={{ opacity: 1, scale: 1 }}
      exit={{ opacity: 0, scale: 0.8, transition: { duration: 0.18 } }}
      transition={{ type: 'spring', stiffness: 500, damping: 38 }}
      className="group relative shrink-0"
    >
      <button
        onClick={() => api.select(item.style.id)}
        aria-pressed={selected}
        aria-label={item.style.name}
        className={cx('flex w-[84px] flex-col items-center rounded-2xl border px-1.5 pb-1.5 pt-2 transition-colors duration-150 hover:-translate-y-0.5', selected ? 'border-gold bg-sel shadow-sm' : 'border-line bg-panel hover:bg-field')}
      >
        <div className="h-[58px] w-[58px]">{src ? <img src={src} alt="" className="h-full w-full object-contain" draggable={false} /> : <div className="h-full w-full animate-pulse rounded-xl bg-card" />}</div>
        <span className={cx('mt-0.5 w-full truncate text-center text-[11.5px]', selected ? 'font-bold' : 'font-medium')}>{item.style.name}</span>
      </button>
      {canDelete && (
        <button
          onClick={onDelete}
          aria-label={`Supprimer ${item.style.name}`}
          title="Supprimer"
          className="absolute -right-1.5 -top-1.5 grid h-6 w-6 scale-75 place-items-center rounded-full bg-red-500 text-white opacity-0 shadow-md transition-all duration-150 hover:bg-red-600 focus-visible:scale-100 focus-visible:opacity-100 group-hover:scale-100 group-hover:opacity-100"
        >
          <Trash2 size={12} />
        </button>
      )}
    </motion.div>
  )
}

export default function Shelf({ onDelete }: { onDelete: (id: string) => void }) {
  const app = useUI((s) => s.app)!
  return (
    <footer className="px-6 pb-3 pt-1">
      <div className="mb-1.5 flex items-baseline justify-between px-1">
        <h2 className="text-sm font-bold">Mes personnages</h2>
        <span className="text-xs text-soft">{app.items.length} personnage{app.items.length > 1 ? 's' : ''} · survole une carte pour la supprimer</span>
      </div>
      <div className="no-bar flex gap-2 overflow-x-auto scroll-smooth px-1 pb-2 pt-2" onWheel={(e) => { e.currentTarget.scrollLeft += e.deltaY }}>
        <AnimatePresence mode="popLayout" initial={false}>
          {app.items.map((it) => (
            <Card key={it.style.id} item={it} selected={it.style.id === app.selected} canDelete={app.items.length > 1} onDelete={() => onDelete(it.style.id)} />
          ))}
        </AnimatePresence>
      </div>
    </footer>
  )
}
