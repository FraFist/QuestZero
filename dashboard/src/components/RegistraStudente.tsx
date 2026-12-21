// Modulo per registrare uno studente (RF-20). Lo usa il formatore (lo studente è suo) e
// l'amministratore, che sceglie il formatore (RF-35). Con email e password iniziale l'account è
// subito attivo; con la sola email parte l'invito; senza email si creano solo le sessioni.
import { useRef, useState, type FormEvent } from 'react'
import { NAME_MAX, registerStudent, validateStudentForm, type StudentFormErrors } from '../lib/students'
import { suggestPassword } from '../lib/accounts'

export function RegistraStudente({
  onRegistered,
  trainers,
}: {
  onRegistered: () => void
  /** Solo per l'amministratore: i formatori tra cui scegliere. */
  trainers?: { id: string; label: string }[]
}) {
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [code, setCode] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [trainerId, setTrainerId] = useState('')
  const [errors, setErrors] = useState<StudentFormErrors & { trainer?: string }>({})
  const [status, setStatus] = useState<{ kind: 'ok' | 'errore'; text: string } | null>(null)
  const [sending, setSending] = useState(false)
  const firstRef = useRef<HTMLInputElement>(null)
  const lastRef = useRef<HTMLInputElement>(null)
  const codeRef = useRef<HTMLInputElement>(null)
  const emailRef = useRef<HTMLInputElement>(null)
  const passwordRef = useRef<HTMLInputElement>(null)
  const chosenTrainer = trainerId || trainers?.[0]?.id || ''

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setStatus(null)
    const found: StudentFormErrors & { trainer?: string } = validateStudentForm(code, email, password, { firstName, lastName })
    if (trainers && !chosenTrainer) found.trainer = 'Prima crea un formatore.'
    setErrors(found)
    if (found.firstName) return firstRef.current?.focus()
    if (found.lastName) return lastRef.current?.focus()
    if (found.participantCode) return codeRef.current?.focus()
    if (found.email) return emailRef.current?.focus()
    if (found.password) return passwordRef.current?.focus()
    if (found.trainer) return

    setSending(true)
    const result = await registerStudent(code, email, { password, trainerId: trainers ? chosenTrainer : undefined, firstName, lastName })
    setSending(false)

    if (!result.ok) {
      if (result.field) {
        setErrors({ [result.field]: result.message })
        ;(result.field === 'participantCode' ? codeRef : emailRef).current?.focus()
      } else {
        setStatus({ kind: 'errore', text: result.message })
      }
      return
    }

    setStatus({
      kind: 'ok',
      text:
        email.trim() && password
          ? `Studente ${result.participantCode} registrato. Entra con ${email.trim()} e la password ${password}: comunicagliela.`
          : result.invited
            ? `Studente ${result.participantCode} registrato. Riceverà un'email per scegliere la password.`
            : `Studente ${result.participantCode} registrato. Puoi creare subito la sua sessione.`,
    })
    setFirstName('')
    setLastName('')
    setCode('')
    setEmail('')
    setPassword('')
    setErrors({})
    onRegistered()
  }

  return (
    <section className="carta sezione">
      <div>
        <h2>Registra uno studente</h2>
        <p className="muted">
          Con email e password lo studente entra subito e vede lezioni e risultati. Con la sola email riceve un invito. Senza
          email puoi comunque creare le sue sessioni.
        </p>
      </div>
      <form className="modulo-griglia" onSubmit={onSubmit} noValidate>
        <div className="campo">
          <label htmlFor="nome-studente">Nome</label>
          <input
            id="nome-studente"
            ref={firstRef}
            className="input"
            autoComplete="off"
            maxLength={NAME_MAX}
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            aria-invalid={errors.firstName ? true : undefined}
            aria-describedby={errors.firstName ? 'nome-errore' : undefined}
          />
          {errors.firstName && (
            <span id="nome-errore" className="errore-campo">
              {errors.firstName}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="cognome-studente">Cognome</label>
          <input
            id="cognome-studente"
            ref={lastRef}
            className="input"
            autoComplete="off"
            maxLength={NAME_MAX}
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            aria-invalid={errors.lastName ? true : undefined}
            aria-describedby={errors.lastName ? 'cognome-errore' : undefined}
          />
          {errors.lastName && (
            <span id="cognome-errore" className="errore-campo">
              {errors.lastName}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="codice">Codice studente</label>
          <input
            id="codice"
            ref={codeRef}
            className="input codice"
            autoComplete="off"
            spellCheck={false}
            placeholder="P-0042"
            value={code}
            onChange={(e) => setCode(e.target.value)}
            aria-invalid={errors.participantCode ? true : undefined}
            aria-describedby={errors.participantCode ? 'codice-errore' : undefined}
          />
          {errors.participantCode && (
            <span id="codice-errore" className="errore-campo">
              {errors.participantCode}
            </span>
          )}
        </div>
        {trainers && (
          <div className="campo">
            <label htmlFor="formatore-studente">Formatore</label>
            <select id="formatore-studente" className="select" value={chosenTrainer} onChange={(e) => setTrainerId(e.target.value)}>
              {trainers.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.label}
                </option>
              ))}
            </select>
            {errors.trainer && <span className="errore-campo">{errors.trainer}</span>}
          </div>
        )}
        <div className="campo">
          <label htmlFor="email-studente">Email (facoltativa)</label>
          <input
            id="email-studente"
            ref={emailRef}
            className="input"
            type="email"
            autoComplete="off"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            aria-invalid={errors.email ? true : undefined}
            aria-describedby={errors.email ? 'email-errore' : undefined}
          />
          {errors.email && (
            <span id="email-errore" className="errore-campo">
              {errors.email}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="password-studente">Password iniziale (facoltativa)</label>
          <div className="input-con-azione">
            <input
              id="password-studente"
              ref={passwordRef}
              className="input"
              autoComplete="new-password"
              spellCheck={false}
              value={password}
              disabled={!email.trim()}
              placeholder={email.trim() ? 'Almeno 8 caratteri' : 'Serve l’email'}
              onChange={(e) => setPassword(e.target.value)}
              aria-invalid={errors.password ? true : undefined}
              aria-describedby={errors.password ? 'password-errore' : undefined}
            />
            <button className="btn btn-secondario btn-piccolo" type="button" disabled={!email.trim()} onClick={() => setPassword(suggestPassword())}>
              Proponi
            </button>
          </div>
          {errors.password && (
            <span id="password-errore" className="errore-campo">
              {errors.password}
            </span>
          )}
        </div>
        <button className="btn btn-primario" type="submit" disabled={sending}>
          {sending ? 'Registrazione…' : 'Registra studente'}
        </button>
      </form>
      <p className={`stato-modulo${status ? ` ${status.kind}` : ''}`} role="status">
        {status?.text ?? ''}
      </p>
    </section>
  )
}
