import { useEffect, useState } from 'react'
import { AlertDialog, Tooltip } from 'radix-ui'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MotionConfig } from 'motion/react'
import { api, inHost, onState } from './lib/bridge'
import { useUI } from './lib/store'
import Header from './components/Header'
import Stage from './components/Stage'
import Shelf from './components/Shelf'
import { CreatorPanel, Rail } from './components/Creator'
import { ReactPanel, SettingsPanel } from './components/Other'

const queries = new QueryClient()

function ConfirmDelete({ id, onClose }: { id: string | null; onClose: () => void }) {
  const app = useUI((s) => s.app)
  const item = app?.items.find((i) => i.style.id === id)
  return (
    <AlertDialog.Root open={!!id} onOpenChange={(o) => !o && onClose()}>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="fixed inset-0 z-40 bg-black/45 backdrop-blur-[2px] data-[state=open]:animate-[pop-in_0.15s_ease-out]" />
        <AlertDialog.Content className="pop fixed left-1/2 top-1/2 z-50 w-[400px] -translate-x-1/2 -translate-y-1/2 rounded-3xl border border-line bg-panel p-6 shadow-card outline-none">
          <AlertDialog.Title className="text-lg font-bold">Supprimer « {item?.style.name} » ?</AlertDialog.Title>
          <AlertDialog.Description className="mt-2 text-[13px] leading-relaxed text-soft">
            {item?.builtin ? 'C\'est un personnage d\'origine : tu pourras le retrouver dans Réglages › Restaurer les personnages d\'origine.' : 'Ce personnage sera supprimé définitivement.'}
          </AlertDialog.Description>
          <div className="mt-6 flex justify-end gap-2">
            <AlertDialog.Cancel className="h-10 rounded-full bg-card px-5 text-[13.5px] font-semibold transition hover:brightness-95 active:scale-95">Annuler</AlertDialog.Cancel>
            <AlertDialog.Action onClick={() => id && api.remove(id)} className="h-10 rounded-full bg-red-500 px-5 text-[13.5px] font-semibold text-white transition hover:bg-red-600 active:scale-95">Supprimer</AlertDialog.Action>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}

function Shell() {
  const tab = useUI((s) => s.tab)
  const cat = useUI((s) => s.cat)
  const [deleting, setDeleting] = useState<string | null>(null)
  return (
    <div className="flex h-full flex-col">
      <Header />
      <main className="flex min-h-0 flex-1 gap-6 px-6 pb-2 pt-2">
        <Stage onDelete={setDeleting} />
        <div className="flex min-w-0 flex-1">
          {tab === 'create' && <Rail />}
          <div className="scroll-y min-w-0 flex-1 rounded-[28px] border border-line bg-panel p-6 pr-4 shadow-card" key={tab === 'create' ? 'create' + cat : tab}>
            {tab === 'create' ? <CreatorPanel /> : tab === 'react' ? <ReactPanel /> : <SettingsPanel />}
          </div>
        </div>
      </main>
      <Shelf onDelete={setDeleting} />
      <ConfirmDelete id={deleting} onClose={() => setDeleting(null)} />
    </div>
  )
}

export default function App() {
  const app = useUI((s) => s.app)
  const setApp = useUI((s) => s.setApp)
  useEffect(() => {
    const off = onState(setApp)
    api.ready()
    return off
  }, [setApp])
  useEffect(() => { document.documentElement.classList.toggle('dark', !!app?.dark) }, [app?.dark])
  // The accent colour of the computer's own settings, with readable text on top of it.
  const accent = app?.accent
  useEffect(() => {
    const root = document.documentElement.style
    if (!accent || !/^[0-9a-f]{6}$/i.test(accent)) { root.removeProperty('--gold'); root.removeProperty('--gold-ink'); return }
    const [r, g, b] = [0, 2, 4].map((i) => parseInt(accent.slice(i, i + 2), 16))
    root.setProperty('--gold', '#' + accent)
    root.setProperty('--gold-ink', (r * 299 + g * 587 + b * 114) / 1000 > 150 ? '#1d1d1f' : '#ffffff')
  }, [accent])
  if (!app) return <div className="grid h-full place-items-center text-soft">{inHost ? 'Chargement…' : 'Cette page doit être ouverte depuis Griffouille.'}</div>
  return (
    <QueryClientProvider client={queries}>
      <MotionConfig reducedMotion="user">
        <Tooltip.Provider>
          <Shell />
        </Tooltip.Provider>
      </MotionConfig>
    </QueryClientProvider>
  )
}
