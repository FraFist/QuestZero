// Cornice delle pagine del formatore e dello studente (DESIGN.md, Layout): menu chiaro a sinistra;
// in fondo Impostazioni e il proprio nome, che apre il pop-up del profilo. Formatore: Classi,
// Calendario, Sessioni, Studenti e Report; sul telefono una barra in basso con cinque voci, Report
// e Impostazioni dentro Profilo (RF-40 per la password). Studente (docs/da-fare-studente.md,
// punto 2): Classi e Calendario; sul telefono Classi, Calendario e Profilo.
import { useEffect, useState } from 'react'
import { Link, Outlet, useLocation } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { initials } from '../../lib/format'
import { useSignedUrls } from '../../lib/immaginiData'
import { Avatar } from './Avatar'
import { isActive, STUDENT_MENU, TRAINER_MENU } from '../../lib/navigation'
import { loadOrganizations } from '../../lib/enteData'
import { countOpenSessions } from '../../lib/openSessions'
import { AvvisoProvider } from './Avviso'
import { FIcona, Simbolo, type FIconName } from './FIcona'
import { Finestra } from './Finestra'
import { DisegniDefs } from './Disegni'
import { Impostazioni } from './Impostazioni'
import { nomeIniziale } from '../../lib/nomeProprio'

const ICONS: Record<string, FIconName> = {
  '/': 'classi',
  '/calendario': 'calendario',
  '/sessioni': 'visore',
  '/studenti': 'studenti',
  '/report': 'report',
}

export function LayoutFormatore() {
  return (
    <AvvisoProvider>
      <Cornice studente={false} />
    </AvvisoProvider>
  )
}

/** La stessa cornice per lo studente. */
export function LayoutStudente() {
  return (
    <AvvisoProvider>
      <Cornice studente />
    </AvvisoProvider>
  )
}

function Cornice({ studente }: { studente: boolean }) {
  const auth = useAuth()
  const { pathname } = useLocation()
  const [pop, setPop] = useState(false)
  const [settings, setSettings] = useState(false)
  // Impostazioni aperte dalla matita del profilo, direttamente sul modulo del nome (punto 6).
  const [editName, setEditName] = useState(false)
  const [ente, setEnte] = useState<string | null | undefined>(undefined)
  const [open, setOpen] = useState(0)
  // Lo studente vede il nome del suo formatore (migrazione 23).
  const [formatore, setFormatore] = useState<string | null>(null)

  const profile = auth.status === 'signed_in' ? auth.profile : null
  const email = auth.status === 'signed_in' ? (auth.session.user.email ?? '') : ''
  // Lo studente ha nome e cognome (migrazione 17) o, finché manca, il codice.
  const studentName = [profile?.first_name, profile?.last_name].filter(Boolean).join(' ')
  const code = profile?.participant_code ?? ''
  const name = studente ? studentName || code || 'Studente' : profile?.display_name?.trim() || 'Formatore'
  const sigla = initials(name)
  // Immagine del profilo (punto 7): link firmato, perché lo spazio file è privato.
  const avatarPath = profile?.avatar_path ?? null
  const avatarUrl = useSignedUrls('profili', [avatarPath]).get(avatarPath ?? '') ?? null

  // L'ente lo assegna l'amministratore; la RLS fa vedere al formatore solo il proprio (RF-36).
  useEffect(() => {
    if (studente) return
    let current = true
    void loadOrganizations().then(({ orgs, error }) => {
      if (current) setEnte(error ? undefined : (orgs[0]?.name ?? null))
    })
    return () => {
      current = false
    }
  }, [studente])

  const trainerId = studente ? (profile?.trainer_id ?? null) : null
  useEffect(() => {
    if (!trainerId) return
    let current = true
    void supabase
      .from('profiles')
      .select('display_name')
      .eq('id', trainerId)
      .maybeSingle()
      .then(({ data }) => {
        if (current) setFormatore(data?.display_name?.trim() || null)
      })
    return () => {
      current = false
    }
  }, [trainerId])

  // Sessioni aperte nel tondino blu del menu: si ricontano a ogni cambio di pagina e quando
  // una sessione cambia (Realtime).
  useEffect(() => {
    if (studente) return
    let current = true
    const load = () =>
      void countOpenSessions().then((n) => {
        if (current) setOpen(n)
      })
    load()
    const channel = supabase
      .channel('menu-sessioni-aperte')
      .on('postgres_changes', { event: '*', schema: 'public', table: 'sessions' }, load)
      .subscribe()
    return () => {
      current = false
      void supabase.removeChannel(channel)
    }
  }, [pathname, studente])

  const openSettings = () => {
    setPop(false)
    setSettings(true)
  }
  const signOut = () => {
    setPop(false)
    setSettings(false)
    void supabase.auth.signOut()
  }
  const enteText = ente === undefined ? '' : (ente ?? 'Nessun ente')

  return (
    <div className="fo f-app">
      <aside className="f-lato">
        <Link to="/" className="f-logo" aria-label="QuestZero, le tue classi">
          <Simbolo />
          QuestZero
        </Link>
        <nav aria-label="Menu principale">
          {(studente ? STUDENT_MENU : TRAINER_MENU).map((item) => (
            <Link
              key={item.to}
              to={item.to}
              className={item.to === '/report' ? 'f-pc' : undefined}
              aria-current={isActive(item, pathname) ? 'page' : undefined}
            >
              <FIcona name={ICONS[item.to] ?? 'classi'} />
              {item.label}
              {item.to === '/sessioni' && open > 0 && (
                <span className="f-n" title={open === 1 ? '1 sessione aperta' : `${open} sessioni aperte`}>
                  {open}
                  <span className="f-nv">{open === 1 ? ' sessione aperta' : ' sessioni aperte'}</span>
                </span>
              )}
            </Link>
          ))}
        </nav>
        <button className="f-imp f-pc" type="button" aria-haspopup="dialog" onClick={openSettings}>
          <FIcona name="impostazioni" />
          Impostazioni
        </button>
        <button
          className="f-prof"
          type="button"
          aria-haspopup="dialog"
          aria-expanded={pop}
          aria-label={`Profilo, ${name}`}
          onClick={() => setPop(true)}
        >
          <Avatar sigla={sigla} url={avatarUrl} />
          <span className="f-nm">{name}</span>
          <span className="f-tl" aria-hidden="true">
            Profilo
          </span>
        </button>
      </aside>

      <DisegniDefs />
      <main className="f-main">
        <Outlet />
      </main>

      <Finestra open={pop} onClose={() => setPop(false)} className="f-pop" labelledBy="f-pop-nome">
        <button
          className="f-kpen"
          type="button"
          aria-label="Modifica il profilo"
          title="Modifica il profilo"
          onClick={() => {
            setPop(false)
            setEditName(true)
            setSettings(true)
          }}
        >
          <FIcona name="matita" />
        </button>
        <Avatar sigla={sigla} url={avatarUrl} big />
        <h2 id="f-pop-nome">{name}</h2>
        {email && <p>{email}</p>}
        <p>{studente ? (code ? `Studente, codice ${code}` : 'Studente') : enteText ? `Formatore, ${enteText}` : 'Formatore'}</p>
        <div className="f-tel">
          {!studente && (
            <Link to="/report" onClick={() => setPop(false)}>
              <FIcona name="report" />
              Report
            </Link>
          )}
          <button type="button" onClick={openSettings}>
            <FIcona name="impostazioni" />
            Impostazioni
          </button>
        </div>
        <button className="f-esci" type="button" onClick={signOut}>
          <FIcona name="esci" />
          Esci
        </button>
      </Finestra>

      <Impostazioni
        open={settings}
        onClose={() => {
          setSettings(false)
          setEditName(false)
        }}
        role={studente ? 'Studente' : 'Formatore'}
        conFoto={!studente}
        conContatti={!studente}
        rows={
          studente
            ? [
                ...(formatore ? [{ title: 'Formatore', text: formatore }] : []),
                { title: 'Codice', text: code ? `${code}, usato nel visore e nei risultati` : 'Nessun codice' },
                { title: 'Informativa privacy', text: 'Quella che hai accettato, da rileggere quando vuoi', link: { to: '/profilo', label: 'Leggi' } },
              ]
            : undefined
        }
        nome={profile ? nomeIniziale(profile) : { firstName: '', lastName: '' }}
        editName={editName}
        userId={profile?.id ?? ''}
        avatarPath={avatarPath}
        avatarUrl={avatarUrl}
        name={name}
        sigla={sigla}
        email={email}
        ente={enteText}
        onSignOut={signOut}
      />
    </div>
  )
}
