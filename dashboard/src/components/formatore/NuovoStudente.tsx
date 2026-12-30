// Pop-up "Nuovo studente" (RF-20), usato dalla pagina Studenti e dalla scheda Partecipanti della classe.
import { useRef, useState, type FormEvent } from 'react'
import { addMember } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { NAME_MAX, registerStudent, validateStudentForm, type StudentFormErrors } from '../../lib/students'

/** Pop-up "Nuovo studente" (RF-20): nome, cognome, codice, classe facoltativa, email e password facoltative. */
export function NuovoStudente({
  classes,
  defaultClass,
  onCancel,
  onDone,
}: {
  classes: Pick<ClassItem, 'id' | 'name'>[]
  defaultClass: string
  onCancel: () => void
  onDone: (code: string, message: string) => void
}) {
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [code, setCode] = useState('')
  const [classId, setClassId] = useState(defaultClass)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<StudentFormErrors>({})
  const [failure, setFailure] = useState('')
  const [sending, setSending] = useState(false)
  const refs = {
    firstName: useRef<HTMLInputElement>(null),
    lastName: useRef<HTMLInputElement>(null),
    participantCode: useRef<HTMLInputElement>(null),
    email: useRef<HTMLInputElement>(null),
    password: useRef<HTMLInputElement>(null),
  }
  const withEmail = email.trim() !== ''

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setFailure('')
    const found = validateStudentForm(code, email, withEmail ? password : '', { firstName, lastName })
    setErrors(found)
    const firstBad = (['firstName', 'lastName', 'participantCode', 'email', 'password'] as const).find((k) => found[k])
    if (firstBad) return refs[firstBad].current?.focus()

    setSending(true)
    const result = await registerStudent(code, email, { password: withEmail ? password : '', firstName, lastName })
    if (!result.ok) {
      setSending(false)
      if (result.field) {
        setErrors({ [result.field]: result.message })
        refs[result.field].current?.focus()
      } else setFailure(result.message)
      return
    }
    // La classe si assegna dopo la registrazione: se non riesce lo diciamo, lo studente c'è già.
    const inClass = classId ? await addMember(classId, result.participantId) : true
    setSending(false)
    const who = `${firstName.trim()} ${lastName.trim()}`
    const base = withEmail && !password ? `${who} riceverà un'email per scegliere la password.` : `${who} aggiunto.`
    onDone(
      result.participantCode,
      inClass ? base : `${who} aggiunto, ma non è entrato nella classe: aggiungilo dalla pagina della classe.`,
    )
  }

  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-nst-tit">Nuovo studente</h2>
      <div className="f-due2">
        <label>
          Nome
          <input
            ref={refs.firstName}
            value={firstName}
            maxLength={NAME_MAX}
            autoComplete="off"
            autoFocus
            aria-invalid={Boolean(errors.firstName)}
            onChange={(e) => setFirstName(e.target.value)}
          />
        </label>
        <label>
          Cognome
          <input
            ref={refs.lastName}
            value={lastName}
            maxLength={NAME_MAX}
            autoComplete="off"
            aria-invalid={Boolean(errors.lastName)}
            onChange={(e) => setLastName(e.target.value)}
          />
        </label>
      </div>
      <div className="f-due2">
        <label>
          Codice
          <input
            ref={refs.participantCode}
            value={code}
            maxLength={32}
            autoComplete="off"
            spellCheck={false}
            placeholder="P-0042"
            aria-invalid={Boolean(errors.participantCode)}
            onChange={(e) => setCode(e.target.value)}
          />
        </label>
        <label>
          Classe (facoltativa)
          <select value={classId} onChange={(e) => setClassId(e.target.value)}>
            <option value="">Nessuna</option>
            {classes.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </label>
      </div>
      <label>
        Email (facoltativa)
        <input
          ref={refs.email}
          type="email"
          value={email}
          autoComplete="off"
          aria-invalid={Boolean(errors.email)}
          onChange={(e) => setEmail(e.target.value)}
        />
      </label>
      {withEmail ? (
        <label>
          Password iniziale (facoltativa)
          <input
            ref={refs.password}
            value={password}
            autoComplete="new-password"
            spellCheck={false}
            aria-invalid={Boolean(errors.password)}
            onChange={(e) => setPassword(e.target.value)}
          />
          <small>Senza password riceve un&apos;email per sceglierla. Con la password, comunicagliela tu.</small>
        </label>
      ) : (
        <p className="f-aiu">
          Con l&apos;email lo studente può entrare e vedere lezioni e risultati. Senza, puoi comunque avviare le sue sessioni.
        </p>
      )}
      <p className="f-err" role="alert">
        {errors.firstName ?? errors.lastName ?? errors.participantCode ?? errors.email ?? errors.password ?? failure}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Aggiunta…' : 'Aggiungi studente'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
    </form>
  )
}
