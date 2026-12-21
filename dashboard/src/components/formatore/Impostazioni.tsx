// Impostazioni del formatore: finestra al centro con profilo, email, password ed ente
// (DESIGN.md, Finestre). La password si cambia davvero, controllando quella attuale (RF-40).
// Nome e immagine del profilo si modificano più avanti (punti 6 e 7 di docs/da-fare.md):
// finché non salvano, i pulsanti non ci sono.
import { useRef, useState, type FormEvent } from 'react'
import { checkPasswordChange, type PasswordField } from '../../lib/password'
import { changePassword } from '../../lib/passwordData'
import { FIcona } from './FIcona'
import { Finestra } from './Finestra'
import { useAvviso } from './avviso-context'

export function Impostazioni({
  open,
  onClose,
  name,
  sigla,
  email,
  ente,
  onSignOut,
}: {
  open: boolean
  onClose: () => void
  name: string
  sigla: string
  email: string
  ente: string
  onSignOut: () => void
}) {
  const [pw, setPw] = useState(false)
  const close = () => {
    setPw(false)
    onClose()
  }
  return (
    <Finestra open={open} onClose={close} labelledBy="f-imp-tit" closeOnBackdrop={!pw}>
      {pw ? (
        <CambiaPassword email={email} onDone={() => setPw(false)} />
      ) : (
        <>
          <div className="f-fc">
            <h2 id="f-imp-tit">Impostazioni</h2>
            <button className="f-chi" type="button" aria-label="Chiudi" title="Chiudi" onClick={close}>
              <FIcona name="chiudi" />
            </button>
          </div>
          <div className="f-vo">
            <div className="f-pe">
              <span className="f-av" aria-hidden="true">
                {sigla}
              </span>
              <div>
                <strong>{name}</strong>
                <p>Formatore</p>
              </div>
            </div>
          </div>
          <div className="f-vo">
            <div>
              <strong>Email</strong>
              <p>{email || 'Nessuna email'}</p>
            </div>
          </div>
          <div className="f-vo">
            <div>
              <strong>Password</strong>
              <p>Cambiala se qualcun altro la conosce.</p>
            </div>
            <button className="f-btn f-due" type="button" onClick={() => setPw(true)} disabled={!email}>
              Cambia
            </button>
          </div>
          <div className="f-vo">
            <div>
              <strong>Ente</strong>
              <p>{ente ? `${ente}, assegnato dall'amministratore` : 'Assegnato dall’amministratore'}</p>
            </div>
          </div>
          <button className="f-esci" type="button" onClick={onSignOut}>
            <FIcona name="esci" />
            Esci
          </button>
        </>
      )}
    </Finestra>
  )
}

function CambiaPassword({ email, onDone }: { email: string; onDone: () => void }) {
  const avvisa = useAvviso()
  const [values, setValues] = useState({ current: '', next: '', repeat: '' })
  const [error, setError] = useState<{ field: PasswordField; message: string } | null>(null)
  const [sending, setSending] = useState(false)
  const refs = {
    current: useRef<HTMLInputElement>(null),
    next: useRef<HTMLInputElement>(null),
    repeat: useRef<HTMLInputElement>(null),
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (sending) return
    const problem = checkPasswordChange(values.current, values.next, values.repeat)
    if (problem) {
      setError(problem)
      refs[problem.field].current?.focus()
      return
    }
    setSending(true)
    const result = await changePassword(email, values.current, values.next)
    setSending(false)
    if (result) {
      setError(result)
      refs[result.field].current?.focus()
      return
    }
    avvisa('Password cambiata.')
    onDone()
  }

  const field = (key: PasswordField, label: string, autoComplete: string, help?: string) => (
    <label>
      {label}
      <input
        ref={refs[key]}
        type="password"
        autoComplete={autoComplete}
        autoFocus={key === 'current'}
        value={values[key]}
        aria-invalid={error?.field === key}
        aria-describedby={help ? `f-pw-${key}-aiuto` : undefined}
        onChange={(e) => setValues({ ...values, [key]: e.target.value })}
      />
      {help && <small id={`f-pw-${key}-aiuto`}>{help}</small>}
    </label>
  )

  return (
    <form className="f-form" onSubmit={onSubmit} noValidate>
      <h2 id="f-imp-tit">Cambia password</h2>
      {field('current', 'Password attuale', 'current-password')}
      {field('next', 'Nuova password', 'new-password', 'Almeno 8 caratteri.')}
      {field('repeat', 'Ripeti la nuova password', 'new-password')}
      <p className="f-err" role="alert">
        {error?.message ?? ''}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Salvataggio…' : 'Salva la password'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onDone}>
          Annulla
        </button>
      </div>
    </form>
  )
}
