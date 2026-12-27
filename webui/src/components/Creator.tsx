import { Crown, Eye, Palette, PawPrint, Ruler, Sparkles, ImagePlus } from 'lucide-react'
import { motion } from 'motion/react'
import { api } from '../lib/bridge'
import { ACCESSORIES, ACCESSORY_COLORS, ANIMALS, CRY, EDGES, EYES, FUR, INNER, PATTERNS, PUPILS } from '../lib/data'
import { useCurrent, useUI } from '../lib/store'
import type { CatStyle } from '../lib/types'
import { Swatches } from './Swatches'
import { Btn, cx, Divider, Label, Section, SliderField, Tile, Toggle } from './ui'

const CATS = [
  { name: 'Espèce', icon: PawPrint },
  { name: 'Pelage', icon: Palette },
  { name: 'Visage', icon: Eye },
  { name: 'Corps', icon: Ruler },
  { name: 'Accessoires', icon: Crown },
  { name: 'Style', icon: Sparkles },
]

export function Rail() {
  const cat = useUI((s) => s.cat)
  const setCat = useUI((s) => s.setCat)
  return (
    <div className="mr-3 flex w-[88px] shrink-0 flex-col gap-1.5" role="tablist" aria-orientation="vertical">
      {CATS.map((c, i) => {
        const on = cat === i
        return (
          <button key={c.name} role="tab" aria-selected={on} onClick={() => setCat(i)} className={cx('relative flex h-[68px] flex-col items-center justify-center gap-1 rounded-2xl transition-colors', on ? 'text-gold-ink' : 'bg-card text-ink hover:brightness-95 dark:hover:brightness-125')}>
            {on && <motion.span layoutId="rail-pill" className="absolute inset-0 rounded-2xl bg-gold shadow-sm" transition={{ type: 'spring', stiffness: 450, damping: 36 }} />}
            <c.icon size={22} className="relative" strokeWidth={2} />
            <span className="relative text-[11.5px] font-semibold">{c.name}</span>
          </button>
        )
      })}
    </div>
  )
}

const edit = api.edit
const Picture = ({ children }: { children: string }) => <p className="rounded-2xl bg-field p-4 text-[13px] leading-relaxed text-soft">{children}</p>

function Species({ s, builtin }: { s: CatStyle; builtin: boolean }) {
  return (
    <>
      <Section title="Quelle espèce ?" hint="C'est elle qui te suivra sur l'écran." />
      <div className="mt-3 flex flex-wrap gap-2">
        {ANIMALS.map((name, i) => (
          <Tile
            key={name}
            label={name}
            selected={s.animal === i}
            style={{ ...s, animal: i, fluff: i === 1 ? 2.4 : s.fluff }}
            onClick={() => edit({ animal: i, word: s.word === CRY[s.animal] ? CRY[i] : s.word, fluff: i === 1 ? 2.4 : s.animal === 1 ? 1 : s.fluff })}
          />
        ))}
      </div>
      {s.animal === 5 && (
        <>
          <Label>Ton emoji</Label>
          <input
            defaultValue={s.emoji}
            maxLength={16}
            onChange={(e) => { const t = [...e.target.value].pop(); if (t) edit({ emoji: t, imageFile: null }) }}
            className="h-12 w-24 rounded-2xl border border-line bg-field text-center text-2xl outline-none focus:border-gold"
            aria-label="Emoji"
          />
          <p className="mt-1.5 text-xs text-soft">Touche Windows + point (.) pour la liste des emojis.</p>
          <Btn className="mt-3" onClick={api.picture}><ImagePlus size={15} /> Utiliser ma propre image…</Btn>
        </>
      )}
      {builtin && <p className="mt-4 text-xs text-soft">Modifie n'importe quoi : une copie à toi est créée, l'original reste intact.</p>}
    </>
  )
}

function Coat({ s }: { s: CatStyle }) {
  if (s.animal === 5) return <><Section title="Le pelage" /><Picture>Les images n'ont pas de pelage. Choisis un chat, un renard, un lapin, un ours ou un chien dans « Espèce ».</Picture></>
  return (
    <>
      <Section title="Le pelage" hint="Choisis le motif puis les couleurs." />
      <Label>Motif</Label>
      <div className="flex flex-wrap gap-2">
        {PATTERNS.map((name, i) => <Tile key={name} label={name} selected={s.pattern === i} style={{ ...s, pattern: i }} onClick={() => edit({ pattern: i })} />)}
      </div>
      <Swatches label="Couleur principale" value={s.fur} palette={FUR} onChange={(c) => edit({ fur: c })} />
      {(s.pattern !== 0 || s.animal === 3) && <Swatches label="Seconde couleur" value={s.fur2} palette={FUR} onChange={(c) => edit({ fur2: c })} />}
      <Swatches label="Intérieur des oreilles" value={s.inner} palette={INNER} onChange={(c) => edit({ inner: c })} />
    </>
  )
}

function Face({ s }: { s: CatStyle }) {
  if (s.animal === 5) return <><Section title="Le visage" /><Picture>Les images n'ont pas de visage à régler.</Picture></>
  return (
    <>
      <Section title="Le visage" hint="Les yeux font tout le charme." />
      <Swatches label="Couleur des yeux" value={s.eye} palette={EYES} onChange={(c) => edit({ eye: c })} />
      <Swatches label="Couleur des pupilles" value={s.pupil} palette={PUPILS} onChange={(c) => edit({ pupil: c })} />
      <div className="mt-4" />
      <SliderField label="Taille des yeux" value={s.eyeSize} min={0.6} max={1.4} left="Petits" right="Grands" onChange={(v) => edit({ eyeSize: v })} />
      <SliderField label="Taille des pupilles" value={s.pupilSize} min={0.3} max={0.95} left="Fines" right="Rondes" onChange={(v) => edit({ pupilSize: v })} />
      {[0, 2, 3].includes(s.animal) && (<><Divider /><Toggle label="Un petit nez" checked={s.nose} onChange={(v) => edit({ nose: v })} /></>)}
    </>
  )
}

function Body({ s }: { s: CatStyle }) {
  return (
    <>
      <Section title="Le corps" hint="Joue avec les proportions." />
      <div className="mt-3" />
      {s.animal !== 5 && (
        <>
          <SliderField label="Corps" value={s.chub} min={0.8} max={1.35} left="Mince" right="Rond" onChange={(v) => edit({ chub: v })} />
          <SliderField label="Tête" value={s.head} min={0.8} max={1.25} left="Petite" right="Grosse" onChange={(v) => edit({ head: v })} />
          <SliderField label="Oreilles" value={s.ears} min={0.5} max={1.5} left="Courtes" right="Longues" onChange={(v) => edit({ ears: v })} />
          <SliderField label="Queue" value={s.tail} min={0.4} max={1.3} left="Courte" right="Longue" onChange={(v) => edit({ tail: v })} />
          {s.animal !== 2 && s.animal !== 3 && <SliderField label="Queue touffue" value={s.fluff} min={0.8} max={3} left="Lisse" right="Pompon" onChange={(v) => edit({ fluff: v })} />}
        </>
      )}
      {s.animal === 5 && <Picture>Les images n'ont pas de proportions à régler. Pour changer sa taille à l'écran, va dans Réglages.</Picture>}
      <p className="mt-4 text-xs text-soft">La taille du chat à l'écran se règle dans Réglages.</p>
    </>
  )
}

function Accessories({ s }: { s: CatStyle }) {
  if (s.animal === 5) return <><Section title="Accessoires" /><Picture>Les images ne portent pas d'accessoire.</Picture></>
  const gold = (i: number, c: string) => (i === 4 && c === 'D8392F' ? 'E5B437' : c)
  return (
    <>
      <Section title="Accessoires" hint="Un petit plus pour le style." />
      <div className="mt-3 flex flex-wrap gap-2">
        {ACCESSORIES.map((name, i) => (
          <Tile key={name} label={name} selected={s.accessory === i} style={{ ...s, accessory: i, accessoryColor: gold(i, s.accessoryColor) }} onClick={() => edit({ accessory: i, accessoryColor: gold(i, s.accessoryColor) })} />
        ))}
      </div>
      {s.accessory !== 0 && <Swatches label="Couleur de l'accessoire" value={s.accessoryColor} palette={ACCESSORY_COLORS} onChange={(c) => edit({ accessoryColor: c })} />}
    </>
  )
}

function StyleTab({ s }: { s: CatStyle }) {
  return (
    <>
      <Section title="Le style" hint="Le contour autour du chat, et ce qu'il dit." />
      <Swatches label="Couleur du contour" value={s.outline} palette={EDGES} onChange={(c) => edit({ outline: c })} />
      <div className="mt-4" />
      <SliderField label="Épaisseur du contour" value={s.outlineWidth} min={0} max={2} left="Aucun" right="Épais" onChange={(v) => edit({ outlineWidth: v })} />
      <Divider />
      <Label>Son petit cri</Label>
      <input defaultValue={s.word} key={s.id} maxLength={10} onChange={(e) => edit({ word: e.target.value })} aria-label="Cri" className="h-11 w-48 rounded-2xl border border-line bg-field px-4 font-semibold outline-none focus:border-gold" />
      <Swatches label="Couleur des cœurs et des étoiles" value={s.accent} palette={EYES} onChange={(c) => edit({ accent: c })} />
    </>
  )
}

export function CreatorPanel() {
  const cat = useUI((s) => s.cat)
  const cur = useCurrent()!
  const s = cur.style
  const body = [<Species s={s} builtin={cur.builtin} />, <Coat s={s} />, <Face s={s} />, <Body s={s} />, <Accessories s={s} />, <StyleTab s={s} />][cat]
  return (
    <motion.div key={cat} initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.18, ease: 'easeOut' }}>
      {body}
    </motion.div>
  )
}
