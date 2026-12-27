import { useEffect, useRef, useState } from 'react'
import { Copy, Dices, Trash2, Undo2, Bone } from 'lucide-react'
import { motion } from 'motion/react'
import { api, frameBuffer, onAct, onFrame } from '../lib/bridge'
import { useCurrent, useUI } from '../lib/store'
import { useDebounced } from '../lib/hooks'
import { Btn, cx, Tip } from './ui'

/** The live cat. The Windows app draws every frame; this shows it and lets you turn it by dragging. */
function Preview() {
  const canvas = useRef<HTMLCanvasElement>(null)
  const bones = useUI((s) => s.bones)
  const setBones = useUI((s) => s.setBones)
  const setAct = useUI((s) => s.setAct)
  const [drag, setDrag] = useState(false)
  const last = useRef(0)

  useEffect(() => {
    let busy = false
    // Fast path: the app writes each frame into shared memory and only says "new frame".
    const off2 = document.createElement('canvas'); off2.width = 480; off2.height = 440
    const g2 = off2.getContext('2d')!
    let data: ImageData | null = null, from: ArrayBuffer | null = null
    const img = new Image()
    img.onload = () => {
      const c = canvas.current
      const g = c?.getContext('2d')
      if (c && g) { g.clearRect(0, 0, c.width, c.height); g.drawImage(img, 0, 0, c.width, c.height) }
      busy = false
    }
    img.onerror = () => { busy = false }
    const off = onFrame((b64) => {
      if (b64 === '' && frameBuffer) {
        if (from !== frameBuffer) { from = frameBuffer; data = new ImageData(new Uint8ClampedArray(frameBuffer), 480, 440) }
        const c = canvas.current, g = c?.getContext('2d')
        if (c && g && data) { g2.putImageData(data, 0, 0); g.clearRect(0, 0, c.width, c.height); g.drawImage(off2, 0, 0, c.width, c.height) }
        return
      }
      if (busy) return
      busy = true; img.src = 'data:image/png;base64,' + b64
    })
    const offAct = onAct(setAct)
    return () => { off(); offAct() }
  }, [setAct])

  return (
    <div className="relative overflow-hidden rounded-[28px] border border-line bg-stage shadow-card">
      <div className="pointer-events-none absolute left-1/2 top-[58%] h-40 w-72 -translate-x-1/2 rounded-full bg-gold/25 blur-2xl" />
      <canvas
        ref={canvas}
        width={480}
        height={440}
        aria-label="Aperçu du personnage"
        onPointerDown={(e) => { e.currentTarget.setPointerCapture(e.pointerId); last.current = e.clientX; setDrag(true) }}
        onPointerMove={(e) => { if (!drag) return; api.turn(e.clientX - last.current); last.current = e.clientX }}
        onPointerUp={() => setDrag(false)}
        className={cx('relative mx-auto block h-[266px] w-auto touch-none', drag ? 'cursor-grabbing' : 'cursor-grab')}
      />
      <div className="absolute bottom-3 left-4 text-[11.5px] text-soft">↔ Glisse pour tourner le chat</div>
      <div className="absolute bottom-2.5 right-3">
        <Tip label="Montrer le squelette">
          <Btn active={bones} className="h-8 px-3 text-xs" onClick={() => { setBones(!bones); api.bones(!bones) }}>
            <Bone size={14} /> Squelette
          </Btn>
        </Tip>
      </div>
    </div>
  )
}

function NameField() {
  const cur = useCurrent()!
  const [name, setName] = useState(cur.style.name)
  const id = cur.style.id
  useEffect(() => { setName(cur.style.name) }, [id, cur.style.name])
  const d = useDebounced(name, 250)
  useEffect(() => { if (d !== cur.style.name && d.trim()) api.edit({ name: d }) }, [d]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <input
      value={name}
      maxLength={24}
      onChange={(e) => setName(e.target.value)}
      aria-label="Nom du personnage"
      placeholder="Nom du personnage"
      className="mb-3 h-12 w-full rounded-2xl border border-line bg-panel px-4 text-xl font-bold tracking-tight shadow-card outline-none transition focus:border-gold"
    />
  )
}

export default function Stage({ onDelete }: { onDelete: (id: string) => void }) {
  const app = useUI((s) => s.app)!
  const cur = useCurrent()!
  const act = useUI((s) => s.act)
  const only = app.items.length <= 1
  return (
    <div className="flex w-[470px] shrink-0 flex-col">
      <NameField />
      <Preview />
      <div className="mt-3 flex justify-center gap-1.5">
        <Btn onClick={api.undo} disabled={!app.canUndo}><Undo2 size={15} /> Annuler</Btn>
        <Btn onClick={api.random}><Dices size={15} /> Au hasard</Btn>
        <Btn onClick={api.duplicate}><Copy size={15} /> Dupliquer</Btn>
        <Tip label={only ? 'Il faut garder au moins un personnage' : 'Supprimer ce personnage'}>
          <span>
            <Btn onClick={() => onDelete(cur.style.id)} disabled={only} className="hover:!bg-red-500/90 hover:!text-white">
              <Trash2 size={15} /> Supprimer
            </Btn>
          </span>
        </Tip>
      </div>
      <div className="mb-1.5 mt-4 px-1 text-xs font-semibold text-soft">Fais-le bouger</div>
      <div className="flex flex-wrap gap-1.5">
        {app.acts.map((label, i) => (
          <motion.button
            key={label}
            whileTap={{ scale: 0.93 }}
            onClick={() => api.play(i)}
            className={cx('h-7 rounded-full px-3 text-xs font-medium transition-colors', act === i ? 'bg-gold text-gold-ink' : 'bg-card hover:brightness-95 dark:hover:brightness-125')}
          >
            {label}
          </motion.button>
        ))}
      </div>
    </div>
  )
}
