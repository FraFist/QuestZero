// Amministratore: gli enti clienti (RF-36). Ogni ente ha un nome e sceglie quali corsi offre tra
// quelli comuni; i formatori si assegnano all'ente dalla pagina Formatori. "Apri" sceglie l'ente
// in alto, così Classi, Studenti, Formatori e Report mostrano solo quello.
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useEnte } from '../../lib/ente-context'
import { validateOrgName, type Organization } from '../../lib/ente'
import { createOrganization, deleteOrganization, renameOrganization, setOrganizationCourse } from '../../lib/enteData'
import { loadCourses } from '../../lib/coursesData'
import type { CourseModel } from '../../lib/courses'

type Status = { kind: 'ok' | 'errore'; text: string } | null

export function Enti() {
  const ente = useEnte()
  const navigate = useNavigate()
  const [courses, setCourses] = useState<CourseModel[]>([])
  const [studentsByTrainer, setStudentsByTrainer] = useState<Map<string, number>>(new Map())
  const [status, setStatus] = useState<Status>(null)

  useEffect(() => {
    let current = true
    void Promise.all([loadCourses(), supabase.from('profiles').select('trainer_id').eq('role', 'participant')]).then(
      ([k, st]) => {
        if (!current) return
        setCourses(k.courses)
        const counts = new Map<string, number>()
        for (const s of st.data ?? []) if (s.trainer_id) counts.set(s.trainer_id, (counts.get(s.trainer_id) ?? 0) + 1)
        setStudentsByTrainer(counts)
      },
    )
    return () => {
      current = false
    }
  }, [])

  const trainersOf = (orgId: string) => [...ente.trainerOrgs.entries()].filter(([, o]) => o === orgId).map(([id]) => id)
  const studentsOf = (orgId: string) => trainersOf(orgId).reduce((sum, id) => sum + (studentsByTrainer.get(id) ?? 0), 0)

  async function toggleCourse(org: Organization, courseId: string, offered: boolean) {
    setStatus(null)
    if (!(await setOrganizationCourse(org.id, courseId, offered))) {
      setStatus({ kind: 'errore', text: 'Corso non salvato: riprova.' })
      return
    }
    ente.reload()
  }

  async function remove(org: Organization) {
    setStatus(null)
    if (!(await deleteOrganization(org.id))) {
      setStatus({ kind: 'errore', text: `${org.name} non eliminato: sposta prima i suoi formatori.` })
      return
    }
    if (ente.selected === org.id) ente.setSelected('')
    ente.reload()
    setStatus({ kind: 'ok', text: `Ente ${org.name} eliminato.` })
  }

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Enti</h1>
          <p>
            I contenuti sono gli stessi per tutti; ogni ente sceglie i corsi che offre. I formatori si assegnano all'ente
            dalla pagina Formatori, e studenti e classi seguono il loro formatore.
          </p>
        </div>
      </div>

      <NuovoEnte
        orgs={ente.orgs}
        courses={courses}
        onCreated={(name) => {
          ente.reload()
          setStatus({ kind: 'ok', text: `Ente ${name} creato. Ora assegnagli i formatori dalla pagina Formatori.` })
        }}
      />

      <p className={`stato-modulo${status ? ` ${status.kind}` : ''}`} role="status">
        {status?.text ?? ''}
      </p>

      {ente.orgs.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessun ente</h2>
          <p>Crea il primo ente qui sopra, per esempio Poliba.</p>
        </section>
      ) : (
        <div className="enti-elenco">
          {ente.orgs.map((org) => {
            const trainers = trainersOf(org.id).length
            return (
              <section key={org.id} className="carta ente-carta" aria-labelledby={`ente-${org.id}`}>
                <NomeEnte
                  org={org}
                  orgs={ente.orgs}
                  onSaved={(name) => {
                    ente.reload()
                    setStatus({ kind: 'ok', text: `Nome salvato: ${name}.` })
                  }}
                />
                <p className="muted">
                  {trainers === 1 ? '1 formatore' : `${trainers} formatori`} · {studentsOf(org.id)} studenti
                </p>
                <fieldset className="ente-corsi">
                  <legend>Corsi offerti</legend>
                  {courses.map((c) => (
                    <label key={c.courseId} className="spunta">
                      <input
                        type="checkbox"
                        checked={org.courseIds.includes(c.courseId)}
                        onChange={(e) => void toggleCourse(org, c.courseId, e.target.checked)}
                      />
                      {c.title}
                    </label>
                  ))}
                  {org.courseIds.length === 0 && (
                    <p className="aiuto-tabella">Nessun corso scelto: i formatori dell'ente vedono tutti i corsi.</p>
                  )}
                </fieldset>
                <div className="azioni-carta">
                  <button
                    className="btn btn-primario btn-piccolo"
                    type="button"
                    onClick={() => {
                      ente.setSelected(org.id)
                      void navigate('/')
                    }}
                  >
                    Apri le classi di {org.name}
                  </button>
                  {trainers === 0 && (
                    <button className="btn btn-secondario btn-piccolo" type="button" onClick={() => void remove(org)}>
                      Elimina
                    </button>
                  )}
                </div>
              </section>
            )
          })}
        </div>
      )}
    </>
  )
}

function NomeEnte({ org, orgs, onSaved }: { org: Organization; orgs: Organization[]; onSaved: (name: string) => void }) {
  const [value, setValue] = useState(org.name)
  const [problem, setProblem] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const changed = value.trim() !== org.name

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    const p = validateOrgName(value, orgs, org.id)
    setProblem(p)
    if (p) return
    setSaving(true)
    const error = await renameOrganization(org.id, value)
    setSaving(false)
    if (error) setProblem(error)
    else onSaved(value.trim())
  }

  return (
    <form className="nome-riga" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id={`ente-${org.id}`} className="sr-only">
        {org.name}
      </h2>
      <label className="sr-only" htmlFor={`nome-ente-${org.id}`}>
        Nome dell'ente
      </label>
      <input
        id={`nome-ente-${org.id}`}
        className="input input-tabella input-titolo"
        value={value}
        maxLength={80}
        onChange={(e) => setValue(e.target.value)}
        aria-invalid={problem ? true : undefined}
        aria-describedby={problem ? `nome-ente-errore-${org.id}` : undefined}
      />
      {changed && (
        <button className="btn btn-secondario btn-piccolo" type="submit" disabled={saving}>
          {saving ? 'Salvataggio…' : 'Salva'}
        </button>
      )}
      {problem && (
        <span id={`nome-ente-errore-${org.id}`} className="errore-campo">
          {problem}
        </span>
      )}
    </form>
  )
}

function NuovoEnte({
  orgs,
  courses,
  onCreated,
}: {
  orgs: Organization[]
  courses: CourseModel[]
  onCreated: (name: string) => void
}) {
  const [name, setName] = useState('')
  const [chosen, setChosen] = useState<string[] | null>(null)
  const [problem, setProblem] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const nameRef = useRef<HTMLInputElement>(null)
  // Di partenza tutti i corsi: l'ente toglie quelli che non offre.
  const selected = chosen ?? courses.map((c) => c.courseId)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    const p = validateOrgName(name, orgs)
    setProblem(p)
    if (p) return nameRef.current?.focus()
    setSending(true)
    const result = await createOrganization(name, selected)
    setSending(false)
    if (result.error) {
      setProblem(result.error)
      if (!result.id) return
    }
    onCreated(name.trim())
    setName('')
    setChosen(null)
  }

  return (
    <section className="carta sezione">
      <h2>Nuovo ente</h2>
      <form className="modulo-griglia" onSubmit={(e) => void onSubmit(e)} noValidate>
        <div className="campo">
          <label htmlFor="nuovo-ente-nome">Nome</label>
          <input
            id="nuovo-ente-nome"
            ref={nameRef}
            className="input"
            value={name}
            maxLength={80}
            placeholder="Poliba"
            onChange={(e) => setName(e.target.value)}
            aria-invalid={problem ? true : undefined}
            aria-describedby={problem ? 'nuovo-ente-errore' : undefined}
          />
          {problem && (
            <span id="nuovo-ente-errore" className="errore-campo">
              {problem}
            </span>
          )}
        </div>
        <fieldset className="ente-corsi">
          <legend>Corsi offerti</legend>
          {courses.map((c) => (
            <label key={c.courseId} className="spunta">
              <input
                type="checkbox"
                checked={selected.includes(c.courseId)}
                onChange={(e) =>
                  setChosen(e.target.checked ? [...selected, c.courseId] : selected.filter((x) => x !== c.courseId))
                }
              />
              {c.title}
            </label>
          ))}
        </fieldset>
        <button className="btn btn-primario" type="submit" disabled={sending}>
          {sending ? 'Creazione…' : 'Crea ente'}
        </button>
      </form>
    </section>
  )
}
