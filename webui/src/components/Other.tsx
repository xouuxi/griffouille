import { ToggleGroup } from 'radix-ui'
import { RotateCcw, Volleyball } from 'lucide-react'
import { api } from '../lib/bridge'
import { TYPING_MODES } from '../lib/data'
import { useUI } from '../lib/store'
import { Btn, Divider, Label, Section, SliderField, Toggle } from './ui'

export function ReactPanel() {
  const app = useUI((s) => s.app!)
  const set = app.settings
  return (
    <>
      <Section title="Réactions" hint="Choisis comment le chat réagit à ce que tu fais sur l'ordinateur." />
      <Label>Jouer avec lui</Label>
      <Btn onClick={api.yarn} disabled={!set.enabled}><Volleyball size={15} /> {app.yarn ? 'Ranger la pelote de laine' : 'Lancer une pelote de laine'}</Btn>
      <p className="mt-2 text-xs text-soft">Une pelote apparaît sur l'écran : attrape-la avec la souris pour la lancer, ou laisse le chat la pousser.</p>
      <Divider />
      <Label>Quand j'écris au clavier</Label>
      <ToggleGroup.Root
        type="single"
        value={String(set.typingMode)}
        onValueChange={(v) => v && api.setting('typingMode', Number(v))}
        className="inline-flex rounded-2xl bg-card p-1"
        aria-label="Comportement à la frappe"
      >
        {TYPING_MODES.map((m) => (
          <ToggleGroup.Item key={m.value} value={String(m.value)} className="h-9 rounded-xl px-4 text-[13px] font-semibold transition-colors data-[state=on]:bg-gold data-[state=on]:text-gold-ink data-[state=on]:shadow-sm">
            {m.label}
          </ToggleGroup.Item>
        ))}
      </ToggleGroup.Root>
      <p className="mt-2 text-xs text-soft">Le chat ne lit jamais tes touches : il sait seulement que tu tapes.</p>
      <Divider />
      <Toggle label="Chargement" hint="Le sablier apparaît au-dessus de sa tête, puis il saute de joie quand c'est fini." checked={set.reactLoading} onChange={(v) => api.setting('reactLoading', v)} />
      <Toggle label="Pages d'erreur (404…)" hint="Si la fenêtre active affiche une erreur 404, 403, 500 ou « site inaccessible », il est triste et le dit." checked={set.reactErrors} onChange={(v) => api.setting('reactErrors', v)} />
      <Divider />
      <Toggle label="Bulles de dialogue" hint="Il parle dans une bulle : erreurs, chargement terminé, sieste." checked={set.speech} onChange={(v) => api.setting('speech', v)} />
      <Toggle label="Sauts" hint="Double-clic ou page chargée : il bondit." checked={set.jumps} onChange={(v) => api.setting('jumps', v)} />
      <Toggle label="Siestes quand je suis parti" hint="Sans activité, il s'assoit puis s'endort." checked={set.naps} onChange={(v) => api.setting('naps', v)} />
      <Divider />
      <Label>Il réagit aussi à</Label>
      <ul className="grid grid-cols-2 gap-x-6 gap-y-1.5 text-[12.5px] text-soft">
        {['Clic : une tape de patte', 'Glisser : il tire à deux pattes', 'Molette : il roule', 'Touches de volume : il miaule', 'Secousse douce : il ronronne', 'Secousse forte : il a le tournis', 'Souris immobile : assis, puis endormi'].map((t) => <li key={t}>{t}</li>)}
      </ul>
    </>
  )
}

export function SettingsPanel() {
  const app = useUI((s) => s.app!)
  const set = app.settings
  return (
    <>
      <Section title="Réglages" />
      <div className="mt-3" />
      <SliderField label="Taille du chat" value={set.size} min={36} max={150} left="Minuscule" right="Géant" format={(v) => Math.round(v) + ' %'} onChange={(v) => api.setting('size', v)} />
      <SliderField label="Opacité du chat" value={set.opacity} min={0.3} max={1} format={(v) => Math.round(v * 100) + ' %'} onChange={(v) => api.setting('opacity', v)} />
      <Divider />
      <Toggle label="Cacher la flèche normale" hint="Le chat prend la place de la flèche de la souris." checked={set.hidePointer} onChange={(v) => api.setting('hidePointer', v)} />
      <Toggle label="Un point là où tu cliques" hint="Un petit point marque la position exacte du clic." disabled={!set.hidePointer} checked={set.showDot} onChange={(v) => api.setting('showDot', v)} />
      <div className={set.hidePointer && set.showDot ? '' : 'pointer-events-none opacity-40'}>
        <SliderField label="Taille du point" value={set.dotSize} min={40} max={300} left="Minuscule" right="Énorme" format={(v) => Math.round(v) + ' %'} onChange={(v) => api.setting('dotSize', v)} />
      </div>
      <Divider />
      <Toggle label="Bruitages" checked={set.sounds} onChange={(v) => api.setting('sounds', v)} />
      <div className={set.sounds ? '' : 'pointer-events-none opacity-40'}>
        <SliderField label="Volume" value={set.soundVolume} min={0.05} max={1} format={(v) => Math.round(v * 100) + ' %'} onChange={(v) => api.setting('soundVolume', v)} />
      </div>
      <Divider />
      <Toggle label="Lancer au démarrage de Windows" checked={app.atLogin} onChange={(v) => api.login(v)} />
      <Divider />
      <Label>Personnages</Label>
      <p className="mb-2 text-xs text-soft">{app.hiddenCount > 0 ? `${app.hiddenCount} personnage${app.hiddenCount > 1 ? 's' : ''} d'origine supprimé${app.hiddenCount > 1 ? 's' : ''}.` : 'Tous les personnages d\'origine sont là.'}</p>
      <Btn onClick={api.restore} disabled={app.hiddenCount === 0}><RotateCcw size={15} /> Restaurer les personnages d'origine</Btn>
      <p className="mt-6 text-xs text-soft">Ctrl + Alt + Shift + C active ou coupe le chat depuis n'importe où.</p>
    </>
  )
}
