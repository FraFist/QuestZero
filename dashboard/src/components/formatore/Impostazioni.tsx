// Impostazioni del formatore: finestra al centro con profilo, email, password ed ente
// (DESIGN.md, Finestre). La password si cambia davvero, controllando quella attuale (RF-40).
// "Modifica" cambia nome e cognome (punto 6, funzione set_my_name): lo stesso modulo si apre anche
// dalla matita del pop-up del profilo, insieme all'immagine del profilo (punto 7): si sceglie,
// si vede subito nel cerchio e si salva con Salva.
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { AVATAR_MAX_MB, checkImageFile, IMAGE_TYPES } from '../../lib/immagini'
import { removeImage, resizeImage, setMyAvatar, uploadImage } from '../../lib/immaginiData'
import { Avatar } from './Avatar'
import { useReloadProfile } from '../../lib/auth-context'
import { controllaNome, NAME_MAX, type NomeProprio } from '../../lib/nomeProprio'
import { saveMyName } from '../../lib/nomeProprioData'
import { checkPasswordChange, type PasswordField } from '../../lib/password'
import { changePassword } from '../../lib/passwordData'
import { BIO_MAX, controllaContatti, type Contatti } from '../../lib/contatti'
import { loadMyContacts, saveMyContacts } from '../../lib/contattiData'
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
  canEdit = true,
  conFoto = true,
  conContatti = false,
  rows,
  userId,
  avatarPath,
  avatarUrl,
  onSignOut,
}: {
  open: boolean
  onClose: () => void
  name: string
  userId: string
  avatarPath: string | null
  avatarUrl: string | null
  sigla: string
  email: string
  ente: string
  /** "Formatore" o "Amministratore". */
  role: string
  /** Nome e cognome con cui si apre il modulo "Modifica". */
  nome: NomeProprio
  /** Aperta dalla matita del profilo: si parte dal modulo e "Annulla" chiude tutto. */
  editName?: boolean
  /** Nome (e immagine) modificabili qui. */
  canEdit?: boolean
  /** Con l'immagine del profilo (formatore e amministratore); lo studente cambia solo il nome. */
  conFoto?: boolean
  /** Descrizione ed email per i contatti, viste da chi è nelle sue classi (RF-45): solo formatore. */
  conContatti?: boolean
  /** Righe in fondo al posto dell'ente (per lo studente: codice e informativa). */
  rows?: { title: string; text: string; link?: { to: string; label: string } }[]
  onSignOut: () => void
}) {
  const [pw, setPw] = useState(false)
  // Contatti (RF-45): undefined = in caricamento, null = non caricati.
  const [contatti, setContatti] = useState<Contatti | null | undefined>(undefined)
  const [editContatti, setEditContatti] = useState(false)
  useEffect(() => {
    if (!open || !conContatti || !userId) return
    let current = true
    void loadMyContacts(userId).then((c) => {
      if (current) setContatti(c)
    })
    return () => {
      current = false
    }
  }, [open, conContatti, userId])
  // Dalla matita del profilo il modulo è aperto finché la finestra resta aperta.
  const [editing, setEdit] = useState(false)
  const edit = editName || editing
  const close = () => {
    setPw(false)
    setEdit(false)
    setEditContatti(false)
    onClose()
  }
  const endEdit = () => (editName ? close() : setEdit(false))
  return (
    <Finestra open={open} onClose={close} labelledBy="f-imp-tit" closeOnBackdrop={!pw && !edit && !editContatti}>
      {edit ? (
        <ModificaNome nome={nome} onDone={endEdit} sigla={sigla} userId={userId} avatarPath={avatarPath} avatarUrl={avatarUrl} conFoto={conFoto} />
      ) : editContatti && contatti ? (
        <ModificaContatti
          contatti={contatti}
          onSaved={(c) => {
            setContatti(c)
            setEditContatti(false)
          }}
          onCancel={() => setEditContatti(false)}
        />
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
              <Avatar sigla={sigla} url={avatarUrl} />
              <div>
                <strong>{name}</strong>
                <p>{role}</p>
              </div>
            </div>
            {canEdit && (
              <button className="f-btn f-due" type="button" onClick={() => setEdit(true)}>
                Modifica
              </button>
            )}
          </div>
          {conContatti && (
            <div className="f-vo">
              <div>
                <strong>Contatti per i tuoi studenti</strong>
                {contatti === null && <p>Non caricati. Riprova tra poco.</p>}
                {contatti && !contatti.bio && !contatti.email && <p>Una descrizione e un’email, se vuoi farle vedere.</p>}
                {contatti?.bio && <p>{contatti.bio}</p>}
                {contatti?.email && <p>{contatti.email}</p>}
              </div>
              <button className="f-btn f-due" type="button" disabled={!contatti} aria-label="Modifica i contatti" onClick={() => setEditContatti(true)}>
                Modifica
              </button>
            </div>
          )}
          <div className="f-vo">
            <div>
              <strong>{conContatti ? 'Email per entrare' : 'Email'}</strong>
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
          {(rows ?? [{ title: 'Ente', text: ente ? `${ente}, assegnato dall'amministratore` : 'Assegnato dall’amministratore' }]).map((r) => (
            <div className="f-vo" key={r.title}>
              <div>
                <strong>{r.title}</strong>
                <p>{r.text}</p>
              </div>
              {r.link && (
                <Link className="f-btn f-due" to={r.link.to} onClick={close}>
                  {r.link.label}
                </Link>
              )}
            </div>
          ))}
          <button className="f-esci" type="button" onClick={onSignOut}>
            <FIcona name="esci" />
            Esci
          </button>
        </>
      )}
    </Finestra>
  )
}

type FotoScelta = { kind: 'keep' } | { kind: 'none' } | { kind: 'new'; blob: Blob; url: string }

function ModificaNome({
  nome,
  onDone,
  sigla,
  userId,
  avatarPath,
  avatarUrl,
  conFoto,
}: {
  nome: NomeProprio
  onDone: () => void
  sigla: string
  userId: string
  avatarPath: string | null
  avatarUrl: string | null
  conFoto: boolean
}) {
  const avvisa = useAvviso()
  const reload = useReloadProfile()
  const [values, setValues] = useState<NomeProprio>(nome)
  // Immagine scelta ma non ancora salvata: si vede subito nel cerchio.
  const [foto, setFoto] = useState<FotoScelta>({ kind: 'keep' })
  const [fotoError, setFotoError] = useState<string | null>(null)
  const draftUrl = foto.kind === 'new' ? foto.url : null
  useEffect(() => {
    if (!draftUrl) return
    return () => URL.revokeObjectURL(draftUrl)
  }, [draftUrl])
  const shownUrl = foto.kind === 'new' ? foto.url : foto.kind === 'none' ? null : avatarUrl
  const hasFoto = foto.kind === 'new' || (foto.kind === 'keep' && Boolean(avatarPath))

  async function onFile(file: File) {
    const bad = checkImageFile(file, AVATAR_MAX_MB)
    setFotoError(bad)
    if (bad) return
    try {
      const blob = await resizeImage(file, 256, true)
      setFoto({ kind: 'new', blob, url: URL.createObjectURL(blob) })
    } catch {
      setFotoError('Questa immagine non si apre: provane un’altra.')
    }
  }

  /** Salva la scelta dell'immagine; false se non riesce. */
  async function saveFoto(): Promise<boolean> {
    if (foto.kind === 'keep') return true
    if (foto.kind === 'none') {
      if (!avatarPath) return true
      if (!(await setMyAvatar(null))) return false
      await removeImage('profili', avatarPath)
      return true
    }
    const path = await uploadImage('profili', userId, foto.blob)
    if (!path) return false
    if (!(await setMyAvatar(path))) {
      await removeImage('profili', path)
      return false
    }
    await removeImage('profili', avatarPath)
    return true
  }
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
    const fotoOk = ok && (await saveFoto())
    if (ok) await reload()
    setSending(false)
    if (!ok) {
      setErrors({ form: 'Nome non salvato. Riprova tra poco.' })
      return
    }
    if (!fotoOk) {
      setFoto({ kind: 'keep' })
      setErrors({ form: 'Nome salvato, immagine no. Riprova tra poco.' })
      return
    }
    avvisa(foto.kind === 'keep' ? 'Nome salvato.' : 'Profilo salvato.')
    onDone()
  }

  const message = errors.firstName ?? errors.lastName ?? errors.form ?? ''
  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-imp-tit">{conFoto ? 'Modifica il profilo' : 'Modifica il nome'}</h2>
      {conFoto && (
        <div className="f-foto-pro">
          <Avatar sigla={sigla} url={shownUrl} big />
          <div>
            <label className="f-btn f-due f-carica">
              <FIcona name="carica" />
              Cambia immagine
              <input
                type="file"
                accept={IMAGE_TYPES.join(',')}
                disabled={sending}
                onChange={(e) => {
                  const f = e.target.files?.[0]
                  e.target.value = ''
                  if (f) void onFile(f)
                }}
              />
            </label>
            {hasFoto && (
              <button className="f-txt" type="button" disabled={sending} onClick={() => setFoto({ kind: 'none' })}>
                Togli l’immagine
              </button>
            )}
            <p className="f-aiu">JPG, PNG o WebP, fino a {AVATAR_MAX_MB} MB.</p>
          </div>
        </div>
      )}
      {fotoError && (
        <p className="f-err" role="alert">
          {fotoError}
        </p>
      )}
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

function ModificaContatti({ contatti, onSaved, onCancel }: { contatti: Contatti; onSaved: (c: Contatti) => void; onCancel: () => void }) {
  const avvisa = useAvviso()
  const [values, setValues] = useState<Contatti>(contatti)
  const [errors, setErrors] = useState<Partial<Record<keyof Contatti | 'form', string>>>({})
  const [sending, setSending] = useState(false)
  const bio = useRef<HTMLTextAreaElement>(null)
  const email = useRef<HTMLInputElement>(null)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (sending) return
    const problems = controllaContatti(values)
    setErrors(problems)
    if (problems.bio) return bio.current?.focus()
    if (problems.email) return email.current?.focus()
    setSending(true)
    const ok = await saveMyContacts(values)
    setSending(false)
    if (!ok) return setErrors({ form: 'Contatti non salvati. Riprova tra poco.' })
    avvisa('Contatti salvati.')
    onSaved({ bio: values.bio.trim(), email: values.email.trim() })
  }

  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-imp-tit">Contatti per i tuoi studenti</h2>
      <p className="f-gr">Li vede chi è nelle tue classi, nella scheda Partecipanti. Sono facoltativi.</p>
      <label>
        Descrizione
        <textarea
          ref={bio}
          rows={4}
          value={values.bio}
          maxLength={BIO_MAX}
          autoFocus
          aria-invalid={errors.bio ? true : undefined}
          onChange={(e) => setValues({ ...values, bio: e.target.value })}
        />
        <small>
          {values.bio.length} caratteri su {BIO_MAX}
        </small>
      </label>
      <label>
        Email per i contatti
        <input
          ref={email}
          type="email"
          value={values.email}
          autoComplete="off"
          aria-invalid={errors.email ? true : undefined}
          onChange={(e) => setValues({ ...values, email: e.target.value })}
        />
        <small>Può essere diversa da quella con cui entri, che resta privata.</small>
      </label>
      <p className="f-err" role="alert">
        {errors.bio ?? errors.email ?? errors.form ?? ''}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Salvataggio…' : 'Salva'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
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
