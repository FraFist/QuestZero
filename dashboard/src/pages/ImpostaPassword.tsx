// Dal link di invito (RF-20, RF-21) o di recupero: si sceglie la password, poi si entra nella dashboard.
// Il link ha già aperto una sessione, quindi annullare vuol dire chiuderla: senza scegliere la password non si entra.
// Stessa grafica della pagina di accesso.
import { useEffect, useState, type FormEvent } from 'react'
import { useLocation } from 'react-router'
import { supabase } from '../lib/supabase'
import { dimenticaPassword, type PasswordDaScegliere } from '../lib/linkEmail'
import { validateNewPassword } from '../lib/messages'
import logoBianco from '../assets/questzero-orizzontale-bianco.svg'
import { SimboloAnimato } from '../components/SimboloAnimato'

/** Chiude solo la sessione aperta dal link, su questo dispositivo. App poi mostra il login. */
const annulla = () => void supabase.auth.signOut({ scope: 'local' })

export function ImpostaPassword({ tipo }: { tipo: PasswordDaScegliere }) {
  const invito = tipo === 'invite'
  const { pathname } = useLocation()
  const [password, setPassword] = useState('')
  const [repeat, setRepeat] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)

  // Chi va apposta su /login vuole accedere, non cambiare la password.
  useEffect(() => {
    if (pathname === '/login') annulla()
  }, [pathname])

  // Recupero: "indietro" vale come "Annulla". Per l'invito no: il link funziona una volta sola.
  useEffect(() => {
    if (invito) return
    const stato = window.history.state as { qzPassword?: boolean } | null
    if (!stato?.qzPassword) window.history.pushState({ ...stato, qzPassword: true }, '')
    window.addEventListener('popstate', annulla)
    return () => window.removeEventListener('popstate', annulla)
  }, [invito])

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    const problem = validateNewPassword(password, repeat)
    setError(problem)
    if (problem) return
    setSending(true)
    const { error } = await supabase.auth.updateUser({ password })
    setSending(false)
    if (error) {
      setError(
        error.code === 'weak_password'
          ? 'Password troppo debole: allungala o aggiungi numeri e simboli.'
          : error.code === 'same_password'
            ? 'È la password che usi già: scegline una diversa, oppure annulla.'
            : 'Password non salvata. Riprova tra poco.',
      )
      return
    }
    dimenticaPassword()
  }

  return (
    <div className="accesso">
      <SimboloAnimato className="accesso-rilievo" />
      <div className="accesso-logo">
        <img src={logoBianco} alt="QuestZero" />
      </div>

      <div className="accesso-racconto">
        <p className="accesso-titolo">{invito ? 'Benvenuto in QuestZero.' : 'Sbagliare qui costa zero.'}</p>
        <p className="accesso-sottotitolo">Le emergenze si provano nel visore. I risultati si leggono qui.</p>
      </div>

      <div className="accesso-colonna">
      <main className="accesso-targa">
        <div className="accesso-intesta">
          <h1>{invito ? 'Scegli la password' : 'Scegli la nuova password'}</h1>
          <p>La userai con la tua email per entrare.</p>
        </div>
        <form className="modulo" onSubmit={onSubmit} noValidate>
          <div className="campo">
            <label htmlFor="nuova-password">Nuova password</label>
            <input
              id="nuova-password"
              className="input"
              type="password"
              autoComplete="new-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
            <span className="aiuto">Almeno 8 caratteri.</span>
          </div>
          <div className="campo">
            <label htmlFor="ripeti-password">Ripeti la password</label>
            <input
              id="ripeti-password"
              className="input"
              type="password"
              autoComplete="new-password"
              value={repeat}
              onChange={(e) => setRepeat(e.target.value)}
            />
          </div>
          <button className="btn btn-primario" type="submit" disabled={sending}>
            {sending ? 'Salvataggio…' : 'Salva la password'}
          </button>
          <p className={`stato-modulo${error ? ' errore' : ''}`} role="status">
            {error ?? ''}
          </p>
          <div className="campo">
            <button className="btn btn-secondario" type="button" onClick={annulla}>
              Annulla e torna all'accesso
            </button>
            <span className="aiuto">
              {invito
                ? 'Il link funziona una volta sola: se annulli, per entrare dovrai usare «Password dimenticata?».'
                : 'Se annulli, la password che hai adesso resta valida.'}
            </span>
          </div>
        </form>
      </main>
      </div>
    </div>
  )
}
