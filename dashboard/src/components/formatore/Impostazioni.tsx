// Impostazioni del formatore: finestra al centro con profilo, email, password ed ente
// (DESIGN.md, Finestre). La password si cambia davvero, controllando quella attuale (RF-40).
// "Modifica" cambia nome e cognome (punto 6, funzione set_my_name): lo stesso modulo si apre anche
// dalla matita del pop-up del profilo. L'immagine del profilo arriva più avanti (punto 7):
// finché non salva, il pulsante non c'è.
import { useRef, useState, type FormEvent } from 'react'
import { useReloadProfile } from '../../lib/auth-context'
import { controllaNome, NAME_MAX, type NomeProprio } from '../../lib/nomeProprio'
import { saveMyName } from '../../lib/nomeProprioData'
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
  role,
  nome,
  editName,
  onSignOut,
}: {
  open: boolean
  onClose: () => void
  name: string
  sigla: string
  email: string
  ente: string
  /** "Formatore" o "Amministratore". */
  role: string
  /** Nome e cognome con cui si apre il modulo "Modifica". */
  nome: NomeProprio
  /** Aperta dalla matita del profilo: si parte dal modulo e "Annulla" chiude tutto. */
  editName?: boolean
  onSignOut: () => void
}) {
  const [pw, setPw] = useState(false)
  // Dalla matita del profilo il modulo è aperto finché la finestra resta aperta.
  const [editing, setEdit] = useState(false)
  const edit = editName || editing
  const close = () => {
    setPw(false)
    setEdit(false)
    onClose()
  }
  const endEdit = () => (editName ? close() : setEdit(false))
  return (
    <Finestra open={open} onClose={close} labelledBy="f-imp-tit" closeOnBackdrop={!pw && !edit}>
      {edit ? (
        <ModificaNome nome={nome} onDone={endEdit} />
      ) : pw ? (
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
                <p>{role}</p>
              </div>
            </div>
            <button className="f-btn f-due" type="button" onClick={() => setEdit(true)}>
              Modifica
            </button>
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

function ModificaNome({ nome, onDone }: { nome: NomeProprio; onDone: () => void }) {
  const avvisa = useAvviso()
  const reload = useReloadProfile()
  const [values, setValues] = useState<NomeProprio>(nome)
  const [errors, setErrors] = useState<Partial<Record<keyof NomeProprio | 'form', string>>>({})
  const [sending, setSending] = useState(false)
  const first = useRef<HTMLInputElement>(null)
  const last = useRef<HTMLInputElement>(null)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (sending) return
    const problems = controllaNome(values)
    setErrors(problems)
    if (problems.firstName) return first.current?.focus()
    if (problems.lastName) return last.current?.focus()
    setSending(true)
    const ok = await saveMyName(values)
    if (ok) await reload()
    setSending(false)
    if (!ok) {
      setErrors({ form: 'Nome non salvato. Riprova tra poco.' })
      return
    }
    avvisa('Nome salvato.')
    onDone()
  }

  const message = errors.firstName ?? errors.lastName ?? errors.form ?? ''
  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-imp-tit">Modifica il profilo</h2>
      <label>
        Nome
        <input
          ref={first}
          value={values.firstName}
          maxLength={NAME_MAX}
          autoComplete="given-name"
          autoFocus
          aria-invalid={errors.firstName ? true : undefined}
          onChange={(e) => setValues({ ...values, firstName: e.target.value })}
        />
      </label>
      <label>
        Cognome
        <input
          ref={last}
          value={values.lastName}
          maxLength={NAME_MAX}
          autoComplete="family-name"
          aria-invalid={errors.lastName ? true : undefined}
          onChange={(e) => setValues({ ...values, lastName: e.target.value })}
        />
      </label>
      <p className="f-err" role="alert">
        {message}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Salvataggio…' : 'Salva'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onDone}>
          Annulla
        </button>
      </div>
    </form>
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
