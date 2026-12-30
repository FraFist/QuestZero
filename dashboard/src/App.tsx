// Pagine e permessi: senza login si va a /login; con il login il ruolo (profiles.role)
// decide quale insieme di pagine si vede. I dati restano comunque protetti dalla RLS.
import { useEffect, useSyncExternalStore } from 'react'
import { BrowserRouter, Navigate, Outlet, Route, Routes, useLocation } from 'react-router'
import { AuthProvider } from './lib/AuthProvider'
import { useAuth } from './lib/auth-context'
import { supabase } from './lib/supabase'
import { ascoltaPassword, dimenticaPassword, passwordDaScegliere } from './lib/linkEmail'
import { Layout } from './components/Layout'
import { Classi as FClassi } from './pages/formatore/Classi'
import { Sessioni as FSessioni } from './pages/formatore/Sessioni'
import { Sessione as FSessione } from './pages/formatore/Sessione'
import { NuovaSessione as FNuovaSessione } from './pages/formatore/NuovaSessione'
import { Calendario as FCalendario } from './pages/formatore/Calendario'
import { Studente as FStudente } from './pages/formatore/Studente'
import { Studenti as FStudenti } from './pages/formatore/Studenti'
import { Report as FReport } from './pages/formatore/Report'
import { Classe as FClasse } from './pages/formatore/Classe'
import { LayoutFormatore, LayoutStudente } from './components/formatore/LayoutFormatore'
import { ADMIN_MENU } from './lib/navigation'
import { Login } from './pages/Login'
import { inUscita } from './lib/uscita'
import { Stile } from './pages/Stile'
import { Studente } from './pages/trainer/Studente'
import { ErroriFrequenti } from './pages/trainer/ErroriFrequenti'
import { Riepilogo } from './pages/trainer/Riepilogo'
import { Classi } from './pages/trainer/Classi'
import { ClasseLayout } from './pages/trainer/classe/ClasseLayout'
import { Bacheca } from './pages/trainer/classe/Bacheca'
import { Lezioni } from './pages/trainer/classe/Lezioni'
import { Persone } from './pages/trainer/classe/Persone'
import { Risultati } from './pages/trainer/classe/Risultati'
import { Report } from './pages/trainer/Report'
import { Sessione } from './pages/trainer/Sessione'
import { Sessioni } from './pages/trainer/Sessioni'
import { ImpostaPassword } from './pages/ImpostaPassword'
import { LeMieClassi } from './pages/student/LeMieClassi'
import { Corso } from './pages/student/Corso'
import { CorsoBacheca } from './pages/student/CorsoBacheca'
import { CorsoLezioni } from './pages/student/CorsoLezioni'
import { CorsoPartecipanti } from './pages/student/CorsoPartecipanti'
import { CorsoRisultati } from './pages/student/CorsoRisultati'
import { QuizIngresso } from './pages/student/QuizIngresso'
import { Profilo } from './pages/student/Profilo'
import { Lezione } from './pages/student/Lezione'
import { InformativaPrivacy } from './components/InformativaPrivacy'
import { AdminStudenti } from './pages/admin/AdminStudenti'
import { AdminFormatori } from './pages/admin/AdminFormatori'
import { Enti } from './pages/admin/Enti'
import { EnteProvider } from './lib/EnteProvider'

// Classi a carte come pagina iniziale; ogni classe con Bacheca, Lezioni, Persone e Risultati
// (RF-31), uguale per formatore e amministratore.
const classRoutes = (
  <>
    <Route index element={<Classi />} />
    <Route path="classi" element={<Navigate to="/" replace />} />
    <Route path="classi/:id" element={<ClasseLayout />}>
      <Route index element={<Bacheca />} />
      <Route path="lezioni" element={<Lezioni />} />
      <Route path="persone" element={<Persone />} />
      <Route path="risultati" element={<Risultati />} />
    </Route>
  </>
)

// Report su più classi: riepilogo per l'azienda ed errori frequenti dello scenario.
// I vecchi indirizzi (/riepilogo, /errori) portano alla scheda nuova.
const reportRoutes = (
  <>
    <Route path="report" element={<Report />}>
      <Route index element={<Riepilogo />} />
      <Route path="errori" element={<ErroriFrequenti />} />
    </Route>
    <Route path="riepilogo" element={<RedirectWithSearch to="/report" />} />
    <Route path="errori" element={<Navigate to="/report/errori" replace />} />
  </>
)

/** Redirect che conserva i parametri (es. /riepilogo?classe=… → /report?classe=…). */
function RedirectWithSearch({ to }: { to: string }) {
  const { search } = useLocation()
  return <Navigate to={`${to}${search}`} replace />
}

function Pages() {
  const auth = useAuth()
  // Arrivati dal link di invito o di recupero: prima si sceglie la password (RF-20).
  const daScegliere = useSyncExternalStore(ascoltaPassword, passwordDaScegliere)

  // Sessione chiusa (anche con "Annulla"): il link non vale più e si torna al login normale.
  useEffect(() => {
    if (auth.status === 'signed_out') dimenticaPassword()
  }, [auth.status])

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

  if (auth.status === 'error') {
    return (
      <main className="pagina">
        <h1>Profilo non caricato</h1>
        <div className="avviso avviso-errore" role="alert">
          Il server non risponde: controlla la connessione e riprova.
        </div>
        <div>
          <button className="btn btn-primario" type="button" onClick={() => window.location.reload()}>
            Riprova
          </button>{' '}
          <button className="btn btn-secondario" type="button" onClick={() => void supabase.auth.signOut()}>
            Esci
          </button>
        </div>
      </main>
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

  if (daScegliere) return <ImpostaPassword tipo={daScegliere} />

  const role = auth.profile.role
  return (
    <Routes>
      <Route path="/login" element={inUscita() ? <Login /> : <Navigate to="/" replace />} />
      {role === 'trainer' && (
        <Route element={<LayoutFormatore />}>
          <Route index element={<FClassi />} />
          <Route path="sessioni" element={<FSessioni />} />
          <Route path="calendario" element={<FCalendario />} />
          <Route path="studenti" element={<FStudenti />} />
          <Route path="sessioni/nuova" element={<FNuovaSessione />} />
          <Route path="sessioni/:id" element={<FSessione />} />
          <Route path="classi" element={<Navigate to="/" replace />} />
          <Route path="classi/:id" element={<FClasse />} />
          <Route path="classi/:id/:scheda" element={<FClasse />} />
          <Route path="studenti/:id" element={<FStudente />} />
          <Route path="report" element={<FReport />} />
          <Route path="report/errori" element={<Navigate to="/report" replace />} />
          <Route path="riepilogo" element={<RedirectWithSearch to="/report" />} />
          <Route path="errori" element={<Navigate to="/report" replace />} />
        </Route>
      )}
      {role === 'participant' && (
        <Route element={<LayoutStudente />}>
          <Route
            element={
              <InformativaPrivacy userId={auth.session.user.id}>
                <Outlet />
              </InformativaPrivacy>
            }
          >
            <Route index element={<LeMieClassi />} />
            <Route path="calendario" element={<FCalendario soloLettura />} />
            {/* Il corso: una classe (RF-31) o uno scenario fatto fuori dalle classi. */}
            {['classi/:id', 'percorso/:scenarioId'].map((path) => (
              <Route key={path} path={path} element={<Corso />}>
                <Route index element={<CorsoBacheca />} />
                <Route path="lezioni" element={<CorsoLezioni />} />
                <Route path="partecipanti" element={<CorsoPartecipanti />} />
                <Route path="risultati" element={<CorsoRisultati />} />
                <Route path="quiz" element={<QuizIngresso />} />
              </Route>
            ))}
            <Route path="studio/:scenarioId/:lessonId" element={<Lezione />} />
            <Route path="profilo" element={<Profilo />} />
          </Route>
        </Route>
      )}
      {role === 'admin' && (
        <Route
          element={
            <EnteProvider>
              <Layout menu={ADMIN_MENU} />
            </EnteProvider>
          }
        >
          {classRoutes}
          <Route path="studenti" element={<AdminStudenti />} />
          <Route path="studenti/:id" element={<Studente />} />
          <Route path="formatori" element={<AdminFormatori />} />
          <Route path="enti" element={<Enti />} />
          {reportRoutes}
          <Route path="sessioni" element={<Sessioni />} />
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
