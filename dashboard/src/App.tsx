// Pagine e permessi: senza login si va a /login; con il login il ruolo (profiles.role)
// decide quale insieme di pagine si vede. I dati restano comunque protetti dalla RLS.
import { useState } from 'react'
import { BrowserRouter, Navigate, Outlet, Route, Routes } from 'react-router'
import { AuthProvider } from './lib/AuthProvider'
import { useAuth } from './lib/auth-context'
import { mustSetPassword, supabase } from './lib/supabase'
import { Layout, type MenuItem } from './components/Layout'
import { Login } from './pages/Login'
import { inUscita } from './lib/uscita'
import { Stile } from './pages/Stile'
import { Aula } from './pages/Aula'
import { TrainerHome } from './pages/trainer/Home'
import { Studenti } from './pages/trainer/Studenti'
import { Studente } from './pages/trainer/Studente'
import { ErroriFrequenti } from './pages/trainer/ErroriFrequenti'
import { Riepilogo } from './pages/trainer/Riepilogo'
import { Classi } from './pages/trainer/Classi'
import { Classe } from './pages/trainer/Classe'
import { NuovaSessione } from './pages/trainer/NuovaSessione'
import { Sessione } from './pages/trainer/Sessione'
import { ImpostaPassword } from './pages/ImpostaPassword'
import { MieiRisultati } from './pages/student/MieiRisultati'
import { Studio } from './pages/student/Studio'
import { Lezione } from './pages/student/Lezione'
import { InformativaPrivacy } from './components/InformativaPrivacy'
import { AdminSessioni } from './pages/admin/AdminSessioni'
import { AdminStudenti } from './pages/admin/AdminStudenti'
import { AdminFormatori } from './pages/admin/AdminFormatori'

const TRAINER_MENU: MenuItem[] = [
  { to: '/', label: 'Sessioni' },
  { to: '/classi', label: 'Classi' },
  { to: '/studenti', label: 'Studenti' },
  { to: '/errori', label: 'Errori frequenti' },
  { to: '/riepilogo', label: 'Riepilogo' },
]

// Formazione ibrida: lo studente studia qui prima e dopo il visore (RF-24, RF-25).
const PARTICIPANT_MENU: MenuItem[] = [
  { to: '/', label: 'I miei risultati' },
  { to: '/studio', label: 'Studia' },
]

const ADMIN_MENU: MenuItem[] = [
  { to: '/', label: 'Sessioni' },
  { to: '/classi', label: 'Classi' },
  { to: '/studenti', label: 'Studenti' },
  { to: '/formatori', label: 'Formatori' },
  { to: '/errori', label: 'Errori frequenti' },
  { to: '/riepilogo', label: 'Riepilogo' },
]

function Pages() {
  const auth = useAuth()
  // Arrivati dal link di invito: prima si sceglie la password (RF-20).
  const [needsPassword, setNeedsPassword] = useState(mustSetPassword)

  if (auth.status === 'loading') {
    return <div className="caricamento">Caricamento…</div>
  }

  if (auth.status === 'signed_out') {
    return (
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="*" element={<Navigate to="/login" replace />} />
      </Routes>
    )
  }

  if (auth.status === 'no_profile') {
    return (
      <main className="pagina">
        <h1>Account senza ruolo</h1>
        <div className="avviso avviso-errore" role="alert">
          Il login è riuscito, ma questo account non è registrato come formatore, studente o
          amministratore. Chiedi all'amministratore di assegnarti un ruolo.
        </div>
        <div>
          <button className="btn btn-secondario" type="button" onClick={() => void supabase.auth.signOut()}>
            Esci
          </button>
        </div>
      </main>
    )
  }

  if (needsPassword) return <ImpostaPassword onDone={() => setNeedsPassword(false)} />

  const role = auth.profile.role
  return (
    <Routes>
      <Route path="/login" element={inUscita() ? <Login /> : <Navigate to="/" replace />} />
      {/* Vista per l'aula (RF-28): senza menu, da proiettare. */}
      {(role === 'trainer' || role === 'admin') && <Route path="aula/:id" element={<Aula />} />}
      {role === 'trainer' && (
        <Route element={<Layout menu={TRAINER_MENU} />}>
          <Route index element={<TrainerHome />} />
          <Route path="studenti" element={<Studenti />} />
          <Route path="studenti/:id" element={<Studente />} />
          <Route path="errori" element={<ErroriFrequenti />} />
          <Route path="riepilogo" element={<Riepilogo />} />
          <Route path="classi" element={<Classi />} />
          <Route path="classi/:id" element={<Classe />} />
          <Route path="sessioni/nuova" element={<NuovaSessione />} />
          <Route path="sessioni/:id" element={<Sessione />} />
        </Route>
      )}
      {role === 'participant' && (
        <Route element={<Layout menu={PARTICIPANT_MENU} />}>
          <Route
            element={
              <InformativaPrivacy userId={auth.session.user.id}>
                <Outlet />
              </InformativaPrivacy>
            }
          >
            <Route index element={<MieiRisultati />} />
            <Route path="studio" element={<Studio />} />
            <Route path="studio/:scenarioId/:lessonId" element={<Lezione />} />
          </Route>
        </Route>
      )}
      {role === 'admin' && (
        <Route element={<Layout menu={ADMIN_MENU} />}>
          <Route index element={<AdminSessioni />} />
          <Route path="studenti" element={<AdminStudenti />} />
          <Route path="studenti/:id" element={<Studente />} />
          <Route path="formatori" element={<AdminFormatori />} />
          <Route path="errori" element={<ErroriFrequenti />} />
          <Route path="riepilogo" element={<Riepilogo />} />
          <Route path="classi" element={<Classi />} />
          <Route path="classi/:id" element={<Classe />} />
          <Route path="sessioni/:id" element={<Sessione />} />
        </Route>
      )}
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default function App() {
  // Pagina di confronto delle direzioni grafiche: esiste solo in sviluppo (npm run dev).
  if (import.meta.env.DEV && window.location.pathname === '/stile') return <Stile />
  return (
    <AuthProvider>
      <BrowserRouter>
        <Pages />
      </BrowserRouter>
    </AuthProvider>
  )
}
