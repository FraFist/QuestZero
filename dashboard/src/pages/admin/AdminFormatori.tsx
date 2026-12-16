// Amministratore: formatori e amministratori, con nome e ruolo (RF-22). Qui l'amministratore
// crea anche i loro account (RF-35, Edge Function create-staff) e sceglie l'ente di ogni
// formatore (RF-36). La scelta dell'ente in alto filtra i formatori.
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { roleChangeBlock, validateStaffName, type StaffRole } from '../../lib/admin'
import { createStaff, suggestPassword, validateStaffForm, type StaffFormErrors } from '../../lib/accounts'
import { useEnte } from '../../lib/ente-context'
import { ALL_ORGS, NO_ORG, trainerInScope, type Organization } from '../../lib/ente'
import { setTrainerOrganization } from '../../lib/enteData'

interface Person {
  id: string
  role: StaffRole
  display_name: string | null
  organization_id: string | null
  students: number
}

export function AdminFormatori() {
  const auth = useAuth()
  const selfId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const ente = useEnte()
  const [people, setPeople] = useState<Person[] | null>(null)
  const [loadError, setLoadError] = useState(false)
  const [status, setStatus] = useState<{ kind: 'ok' | 'errore'; text: string } | null>(null)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase.from('profiles').select('id, role, display_name, organization_id').in('role', ['trainer', 'admin']),
      supabase.from('profiles').select('trainer_id').eq('role', 'participant'),
    ]).then(([staff, studs]) => {
      if (!current) return
      setLoadError(Boolean(staff.error || studs.error))
      const counts = new Map<string, number>()
      for (const s of studs.data ?? []) if (s.trainer_id) counts.set(s.trainer_id, (counts.get(s.trainer_id) ?? 0) + 1)
      setPeople(
        (staff.data ?? [])
          .map((p) => ({
            id: p.id,
            role: p.role as StaffRole,
            display_name: p.display_name,
            organization_id: p.organization_id,
            students: counts.get(p.id) ?? 0,
          }))
          .sort((a, b) => (a.role === b.role ? (a.display_name ?? '').localeCompare(b.display_name ?? '', 'it') : a.role === 'trainer' ? -1 : 1)),
      )
    })
    return () => {
      current = false
    }
  }, [version])

  function update(id: string, change: Partial<Person>) {
    setPeople((list) => list?.map((p) => (p.id === id ? { ...p, ...change } : p)) ?? null)
  }

  async function changeRole(person: Person, role: StaffRole) {
    setStatus(null)
    // L'amministratore sta sopra agli enti: passando ad amministratore perde l'ente (RF-36).
    const change = role === 'admin' ? { role, organization_id: null } : { role }
    const { error } = await supabase.from('profiles').update(change).eq('id', person.id)
    if (error) {
      setStatus({ kind: 'errore', text: 'Ruolo non cambiato: riprova.' })
      return
    }
    update(person.id, change)
    ente.reload()
    setStatus({ kind: 'ok', text: `${person.display_name ?? 'Utente'} ora è ${role === 'admin' ? 'amministratore' : 'formatore'}.` })
  }

  async function changeOrg(person: Person, orgId: string | null) {
    setStatus(null)
    if (!(await setTrainerOrganization(person.id, orgId))) {
      setStatus({ kind: 'errore', text: 'Ente non cambiato: riprova.' })
      return
    }
    update(person.id, { organization_id: orgId })
    ente.reload()
    const org = ente.orgs.find((o) => o.id === orgId)?.name
    setStatus({
      kind: 'ok',
      text: `${person.display_name ?? 'Il formatore'} ${org ? `ora è nell'ente ${org}` : 'ora è senza ente'}, con i suoi studenti e le sue classi.`,
    })
  }

  // Il filtro dell'ente vale per i formatori; gli amministratori si vedono sempre.
  const shown =
    people?.filter((p) => p.role === 'admin' || trainerInScope(p.id, ente.selected, new Map([[p.id, p.organization_id]]))) ?? null
  const defaultOrg = ente.selected !== ALL_ORGS && ente.selected !== NO_ORG ? ente.selected : null

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Formatori</h1>
          <p>Crea gli account di formatori e amministratori, dai loro un nome e scegli ruolo ed ente.</p>
        </div>
      </div>

      <NuovoAccount
        key={defaultOrg ?? 'nessuno'}
        orgs={ente.orgs}
        defaultOrg={defaultOrg}
        onCreated={() => {
          setVersion((v) => v + 1)
          ente.reload()
        }}
      />

      {loadError && (
        <div className="avviso avviso-errore" role="alert">
          Elenco non caricato: controlla la connessione e ricarica la pagina.
        </div>
      )}
      <p className={`stato-modulo${status ? ` ${status.kind}` : ''}`} role="status">
        {status?.text ?? ''}
      </p>

      {shown === null ? (
        <p className="muted">Caricamento…</p>
      ) : (
        <div className="tabella-contenitore">
          <table className="tabella tabella-carte">
            <thead>
              <tr>
                <th scope="col">Nome</th>
                <th scope="col">Ruolo</th>
                <th scope="col">Ente</th>
                <th scope="col" className="num">Studenti</th>
              </tr>
            </thead>
            <tbody>
              {shown.map((p) => {
                const block = roleChangeBlock(p, selfId, p.students)
                return (
                  <tr key={p.id}>
                    <td>
                      <NomeModificabile
                        person={p}
                        onSaved={(name) => {
                          update(p.id, { display_name: name })
                          setStatus({ kind: 'ok', text: `Nome salvato: ${name}.` })
                        }}
                        onError={() => setStatus({ kind: 'errore', text: 'Nome non salvato: riprova.' })}
                      />
                    </td>
                    <td data-label="Ruolo">
                      <label className="sr-only" htmlFor={`ruolo-${p.id}`}>
                        Ruolo di {p.display_name ?? 'questo utente'}
                      </label>
                      <select
                        id={`ruolo-${p.id}`}
                        className="select select-tabella"
                        value={p.role}
                        disabled={block !== null}
                        aria-describedby={block ? `blocco-${p.id}` : undefined}
                        onChange={(e) => void changeRole(p, e.target.value as StaffRole)}
                      >
                        <option value="trainer">Formatore</option>
                        <option value="admin">Amministratore</option>
                      </select>
                      {block && (
                        <span id={`blocco-${p.id}`} className="aiuto-tabella">
                          {block}
                        </span>
                      )}
                    </td>
                    <td data-label="Ente">
                      {p.role === 'trainer' ? (
                        <SceltaEnte person={p} orgs={ente.orgs} onChange={(orgId) => void changeOrg(p, orgId)} />
                      ) : (
                        <span className="muted">Tutti</span>
                      )}
                    </td>
                    <td data-label="Studenti" className="num">{p.role === 'trainer' ? p.students : '—'}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

    </>
  )
}

function SceltaEnte({
  person,
  orgs,
  onChange,
}: {
  person: Person
  orgs: Organization[]
  onChange: (orgId: string | null) => void
}) {
  return (
    <>
      <label className="sr-only" htmlFor={`ente-${person.id}`}>
        Ente di {person.display_name ?? 'questo formatore'}
      </label>
      <select
        id={`ente-${person.id}`}
        className="select select-tabella"
        value={person.organization_id ?? ''}
        onChange={(e) => onChange(e.target.value || null)}
      >
        <option value="">Senza ente</option>
        {orgs.map((o) => (
          <option key={o.id} value={o.id}>
            {o.name}
          </option>
        ))}
      </select>
    </>
  )
}

function NomeModificabile({
  person,
  onSaved,
  onError,
}: {
  person: Person
  onSaved: (name: string) => void
  onError: () => void
}) {
  const [value, setValue] = useState(person.display_name ?? '')
  const [problem, setProblem] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const changed = value.trim() !== (person.display_name ?? '')

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    const p = validateStaffName(value)
    setProblem(p)
    if (p) return
    setSaving(true)
    const name = value.trim()
    const { error } = await supabase.from('profiles').update({ display_name: name }).eq('id', person.id)
    setSaving(false)
    if (error) onError()
    else onSaved(name)
  }

  return (
    <form className="nome-riga" onSubmit={onSubmit} noValidate>
      <label className="sr-only" htmlFor={`nome-${person.id}`}>
        Nome
      </label>
      <input
        id={`nome-${person.id}`}
        className="input input-tabella"
        value={value}
        placeholder="Senza nome"
        onChange={(e) => setValue(e.target.value)}
        aria-invalid={problem ? true : undefined}
        aria-describedby={problem ? `nome-errore-${person.id}` : undefined}
      />
      {changed && (
        <button className="btn btn-secondario btn-piccolo" type="submit" disabled={saving}>
          {saving ? 'Salvataggio…' : 'Salva'}
        </button>
      )}
      {problem && (
        <span id={`nome-errore-${person.id}`} className="errore-campo">
          {problem}
        </span>
      )}
    </form>
  )
}

function NuovoAccount({
  orgs,
  defaultOrg,
  onCreated,
}: {
  orgs: Organization[]
  defaultOrg: string | null
  onCreated: () => void
}) {
  const [orgId, setOrgId] = useState(defaultOrg ?? '')
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState(() => suggestPassword())
  const [role, setRole] = useState<StaffRole>('trainer')
  const [errors, setErrors] = useState<StaffFormErrors>({})
  const [status, setStatus] = useState<{ kind: 'ok' | 'errore'; text: string } | null>(null)
  const [sending, setSending] = useState(false)
  const nameRef = useRef<HTMLInputElement>(null)
  const emailRef = useRef<HTMLInputElement>(null)
  const passwordRef = useRef<HTMLInputElement>(null)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setStatus(null)
    const found = validateStaffForm(name, email, password)
    setErrors(found)
    if (found.name) return nameRef.current?.focus()
    if (found.email) return emailRef.current?.focus()
    if (found.password) return passwordRef.current?.focus()
    setSending(true)
    const result = await createStaff({ name, email, password, role, organizationId: orgId || null })
    setSending(false)
    if (!result.ok) {
      if (result.field) {
        setErrors({ [result.field]: result.message })
        emailRef.current?.focus()
      } else setStatus({ kind: 'errore', text: result.message })
      return
    }
    const who = role === 'admin' ? 'Amministratore' : 'Formatore'
    setStatus({
      kind: 'ok',
      text: result.invited
        ? `${who} ${name.trim()} creato: riceverà un'email per scegliere la password.`
        : `${who} ${name.trim()} creato. Entra con ${email.trim()} e la password ${password}: comunicagliela, potrà cambiarla.`,
    })
    setName('')
    setEmail('')
    setPassword(suggestPassword())
    setErrors({})
    onCreated()
  }

  return (
    <section className="carta sezione">
      <div>
        <h2>Nuovo account</h2>
        <p className="muted">
          Con la password iniziale l'account è subito attivo: comunicala tu alla persona. Se cancelli la password parte
          invece un'email d'invito (serve il servizio di posta configurato).
        </p>
      </div>
      <form className="modulo-griglia" onSubmit={(e) => void onSubmit(e)} noValidate>
        <div className="campo">
          <label htmlFor="nuovo-nome">Nome</label>
          <input
            id="nuovo-nome"
            ref={nameRef}
            className="input"
            value={name}
            maxLength={80}
            placeholder="Anna Bianchi"
            onChange={(e) => setName(e.target.value)}
            aria-invalid={errors.name ? true : undefined}
            aria-describedby={errors.name ? 'nuovo-nome-errore' : undefined}
          />
          {errors.name && (
            <span id="nuovo-nome-errore" className="errore-campo">
              {errors.name}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="nuovo-email">Email</label>
          <input
            id="nuovo-email"
            ref={emailRef}
            className="input"
            type="email"
            autoComplete="off"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            aria-invalid={errors.email ? true : undefined}
            aria-describedby={errors.email ? 'nuovo-email-errore' : undefined}
          />
          {errors.email && (
            <span id="nuovo-email-errore" className="errore-campo">
              {errors.email}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="nuovo-password">Password iniziale</label>
          <div className="input-con-azione">
            <input
              id="nuovo-password"
              ref={passwordRef}
              className="input"
              autoComplete="new-password"
              spellCheck={false}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              aria-invalid={errors.password ? true : undefined}
              aria-describedby={errors.password ? 'nuovo-password-errore' : undefined}
            />
            <button className="btn btn-secondario btn-piccolo" type="button" onClick={() => setPassword(suggestPassword())}>
              Nuova
            </button>
          </div>
          {errors.password && (
            <span id="nuovo-password-errore" className="errore-campo">
              {errors.password}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="nuovo-ruolo">Ruolo</label>
          <select id="nuovo-ruolo" className="select" value={role} onChange={(e) => setRole(e.target.value as StaffRole)}>
            <option value="trainer">Formatore</option>
            <option value="admin">Amministratore</option>
          </select>
        </div>
        {role === 'trainer' && (
          <div className="campo">
            <label htmlFor="nuovo-ente">Ente</label>
            <select id="nuovo-ente" className="select" value={orgId} onChange={(e) => setOrgId(e.target.value)}>
              <option value="">Senza ente</option>
              {orgs.map((o) => (
                <option key={o.id} value={o.id}>
                  {o.name}
                </option>
              ))}
            </select>
          </div>
        )}
        <button className="btn btn-primario" type="submit" disabled={sending}>
          {sending ? 'Creazione…' : 'Crea account'}
        </button>
      </form>
      <p className={`stato-modulo${status ? ` ${status.kind}` : ''}`} role="status">
        {status?.text ?? ''}
      </p>
    </section>
  )
}
