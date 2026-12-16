// Pagina iniziale di formatore e amministratore: le classi a carte (RF-31), come in un'aula
// virtuale. Sopra, le sessioni aperte in questo momento (vista della sessione in 1 clic, RNF-8);
// sotto, le sessioni di prova (senza classe). Si aggiorna con Realtime quando cambia una sessione.
// L'amministratore vede tutte le classi dell'ente scelto in alto (RF-36), con il filtro per
// formatore, ma non ne crea (RF-22). Il formatore sceglie tra i corsi offerti dal suo ente.
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { supabase } from '../../lib/supabase'
import { staffLabel } from '../../lib/admin'
import { SESSION_COLUMNS, loadScenarioNames, statusLabel, type SessionRow } from '../../lib/sessions'
import { createClass, loadClasses } from '../../lib/classesData'
import { loadCourses } from '../../lib/coursesData'
import { useEnte } from '../../lib/ente-context'
import { coursesForOrg, trainerInScope } from '../../lib/ente'
import { loadOrganizations } from '../../lib/enteData'
import { courseMeta, type CourseModel } from '../../lib/courses'
import { membersLabel, validateClassName, type ClassItem } from '../../lib/classes'
import { formatDate, formatDateTime } from '../../lib/format'
import type { SessionListItem } from '../../lib/sessionList'
import { ClasseCarta } from '../../components/ClasseCarta'
import { ElencoSessioni } from '../../components/ElencoSessioni'

type Row = SessionRow & { trainer_id: string; trainer: { display_name: string | null } | null }

export function Classi() {
  const auth = useAuth()
  const isTrainer = auth.status === 'signed_in' && auth.profile.role === 'trainer'
  const [classes, setClasses] = useState<ClassItem[] | null>(null)
  const [sessions, setSessions] = useState<Row[]>([])
  const [names, setNames] = useState<Map<string, string>>(new Map())
  const [courses, setCourses] = useState<CourseModel[]>([])
  const [trainers, setTrainers] = useState<Map<string, string>>(new Map())
  const [trainerFilter, setTrainerFilter] = useState('')
  const ente = useEnte()
  const { enabled: scoped, selected: orgSel, trainerOrgs } = ente
  const [loadError, setLoadError] = useState(false)
  const [showForm, setShowForm] = useState(false)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    void Promise.all([
      loadClasses(),
      loadScenarioNames(),
      supabase
        .from('sessions')
        .select(`${SESSION_COLUMNS}, trainer_id, trainer:profiles!sessions_trainer_id_fkey(display_name)`)
        .order('created_at', { ascending: false })
        .limit(200),
      isTrainer ? Promise.resolve(null) : supabase.from('profiles').select('id, display_name').eq('role', 'trainer'),
      loadCourses(),
      isTrainer ? loadOrganizations() : Promise.resolve(null),
    ]).then(([c, n, s, t, k, o]) => {
      if (!current) return
      // Il formatore vede solo i corsi offerti dal suo ente (RF-36); la RLS gli mostra solo il suo.
      setCourses(o ? coursesForOrg(k.courses, o.orgs[0]?.courseIds ?? []) : k.courses)
      setClasses(c.classes)
      setLoadError(c.error || Boolean(s.error))
      setNames(n)
      setSessions((s.data ?? []) as unknown as Row[])
      if (t) setTrainers(new Map((t.data ?? []).map((p) => [p.id, staffLabel(p.display_name, p.id)])))
    })
    return () => {
      current = false
    }
  }, [isTrainer, version])

  // Ogni cambio alle sessioni visibili (la RLS filtra anche Realtime) ricarica la pagina.
  useEffect(() => {
    const channel = supabase
      .channel('sessioni-classi')
      .on('postgres_changes', { event: '*', schema: 'public', table: 'sessions' }, () => setVersion((v) => v + 1))
      .subscribe()
    return () => {
      void supabase.removeChannel(channel)
    }
  }, [])

  const byTrainer = (trainerId: string) => ente.inScope(trainerId) && (!trainerFilter || trainerId === trainerFilter)
  const shown = classes?.filter((c) => byTrainer(c.trainer_id)) ?? null
  const active = shown?.filter((c) => !c.archived_at) ?? []
  const archived = shown?.filter((c) => c.archived_at) ?? []
  const open = sessions.filter((s) => s.status !== 'closed' && byTrainer(s.trainer_id))
  const openByClass = (id: string) => open.filter((s) => s.class_id === id).length
  // Stesso elenco finché non cambiano dati o filtro (ElencoSessioni ricarica gli esiti a ogni elenco nuovo).
  const trial = useMemo<SessionListItem[]>(
    () =>
      sessions
        .filter(
          (s) =>
            !s.class_id &&
            (!scoped || trainerInScope(s.trainer_id, orgSel, trainerOrgs)) &&
            (!trainerFilter || s.trainer_id === trainerFilter),
        )
        .map((s) => ({
          id: s.id,
          status: s.status,
          scenarioId: s.scenario_id,
          createdAt: s.created_at,
          participantCode: s.participant?.participant_code ?? 'Studente spostato',
          trainerName: isTrainer ? undefined : staffLabel(s.trainer?.display_name, s.trainer_id),
        })),
    [sessions, trainerFilter, isTrainer, scoped, orgSel, trainerOrgs],
  )
  const trainerOptions = [...trainers.entries()]
    .filter(([id]) => ente.inScope(id) && classes?.some((c) => c.trainer_id === id))
    .sort((a, b) => a[1].localeCompare(b[1], 'it'))
  // Sottotitolo della carta: il corso se c'è (RF-32), altrimenti lo scenario.
  const subtitle = (c: ClassItem) => {
    const course = courses.find((k) => k.courseId === c.course_id)
    return course ? course.title : (names.get(c.scenario_id) ?? c.scenario_id)
  }

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Classi</h1>
          <p>{isTrainer ? 'Entra in una classe per seguire studenti, lezioni, sessioni e risultati.' : 'Le classi di tutti i formatori.'}</p>
        </div>
        <div className="azioni-pagina">
          {!isTrainer && trainerOptions.length > 1 && (
            <div className="campo filtro-classe">
              <label htmlFor="filtro-formatore-classi" className="sr-only">
                Formatore
              </label>
              <select id="filtro-formatore-classi" className="select" value={trainerFilter} onChange={(e) => setTrainerFilter(e.target.value)}>
                <option value="">Tutti i formatori</option>
                {trainerOptions.map(([id, label]) => (
                  <option key={id} value={id}>
                    {label}
                  </option>
                ))}
              </select>
            </div>
          )}
          {isTrainer && (
            <>
              <Link className="btn btn-secondario" to="/sessioni/nuova">
                Sessione di prova
              </Link>
              <button className="btn btn-primario" type="button" onClick={() => setShowForm((v) => !v)} aria-expanded={showForm}>
                Nuova classe
              </button>
            </>
          )}
        </div>
      </div>

      {isTrainer && showForm && <NuovaClasse scenarios={names} courses={courses} onCancel={() => setShowForm(false)} />}

      {loadError && (
        <div className="avviso avviso-errore" role="alert">
          Dati non caricati del tutto: controlla la connessione e ricarica la pagina.
        </div>
      )}

      {open.length > 0 && (
        <section className="sezione">
          <h2>Aperte adesso</h2>
          <div className="elenco-sessioni">
            {open.map((s) => (
              <Link key={s.id} className="carta sessione-carta" to={`/sessioni/${s.id}`}>
                <span className={`esito ${s.status === 'active' ? 'esito-attivo' : 'esito-neutro'}`}>{statusLabel(s.status)}</span>
                <h3 className="codice">{s.participant?.participant_code ?? 'Studente spostato'}</h3>
                <p className="muted">
                  {s.cls ? s.cls.name : 'Sessione di prova'}
                  <br />
                  {!isTrainer && `${staffLabel(s.trainer?.display_name, s.trainer_id)} · `}
                  {formatDateTime(s.created_at)}
                </p>
              </Link>
            ))}
          </div>
        </section>
      )}

      <section className="sezione">
        <h2 className="sr-only">Classi attive</h2>
        {shown === null ? (
          <p className="muted">Caricamento…</p>
        ) : active.length === 0 ? (
          <div className="carta vuoto">
            <h3>Nessuna classe attiva</h3>
            <p>
              {isTrainer
                ? 'Crea la prima con Nuova classe: per esempio il gruppo di un’azienda in un mese.'
                : 'I formatori non hanno ancora creato classi.'}
            </p>
          </div>
        ) : (
          <ul className="elenco-classi">
            {active.map((c) => (
              <li key={c.id}>
                <ClasseCarta id={c.id} to={`/classi/${c.id}`} name={c.name} subtitle={subtitle(c)}>
                  <span>{membersLabel(c.memberIds.length)}</span>
                  {!isTrainer && <span className="muted">{trainers.get(c.trainer_id) ?? 'Formatore'}</span>}
                  {openByClass(c.id) > 0 ? (
                    <span className="esito esito-attivo">
                      {openByClass(c.id)} {openByClass(c.id) === 1 ? 'sessione aperta' : 'sessioni aperte'}
                    </span>
                  ) : (
                    <span className="muted">Dal {formatDate(c.created_at)}</span>
                  )}
                </ClasseCarta>
              </li>
            ))}
          </ul>
        )}
      </section>

      {archived.length > 0 && (
        <details className="sezione archiviate">
          <summary>Classi archiviate ({archived.length})</summary>
          <ul className="elenco-classi">
            {archived.map((c) => (
              <li key={c.id}>
                <ClasseCarta id={c.id} to={`/classi/${c.id}`} name={c.name} subtitle={subtitle(c)} archived>
                  <span>{membersLabel(c.memberIds.length)}</span>
                </ClasseCarta>
              </li>
            ))}
          </ul>
        </details>
      )}

      {trial.length > 0 && (
        <section className="sezione">
          <div>
            <h2>Sessioni di prova</h2>
            <p className="muted">Sessioni senza classe: demo, prove del visore o fatte prima delle classi.</p>
          </div>
          <ElencoSessioni sessions={trial} showTrainer={!isTrainer} scenarioNames={names} />
        </section>
      )}
    </>
  )
}

function NuovaClasse({
  scenarios,
  courses,
  onCancel,
}: {
  scenarios: Map<string, string>
  courses: CourseModel[]
  onCancel: () => void
}) {
  const auth = useAuth()
  const navigate = useNavigate()
  const [name, setName] = useState('')
  // "corso:<id>" oppure "scenario:<id>" (classe senza corso, solo lo scenario).
  const [choice, setChoice] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const first = courses[0] ? `corso:${courses[0].courseId}` : [...scenarios.keys()][0] ? `scenario:${[...scenarios.keys()][0]}` : ''
  const chosen = choice || first
  const course = chosen.startsWith('corso:') ? courses.find((c) => `corso:${c.courseId}` === chosen) : undefined

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in') return
    const invalid = validateClassName(name)
    if (invalid || !chosen) {
      setError(invalid ?? 'Scegli il corso.')
      return
    }
    const scenarioId = course ? course.scenarioId : chosen.slice('scenario:'.length)
    setSending(true)
    const id = await createClass(auth.session.user.id, name, scenarioId, course?.courseId ?? null)
    setSending(false)
    if (!id) {
      setError('Classe non creata. Riprova tra poco.')
      return
    }
    navigate(`/classi/${id}/persone`)
  }

  return (
    <section className="carta sezione">
      <div>
        <h2>Nuova classe</h2>
        <p className="muted">Ad esempio il gruppo di un'azienda in un mese. Il corso non si cambia dopo.</p>
      </div>
      <form className="modulo-riga" onSubmit={(e) => void onSubmit(e)} noValidate>
        <div className="campo">
          <label htmlFor="classe-nome">Nome</label>
          <input
            id="classe-nome"
            className="input"
            value={name}
            maxLength={80}
            autoFocus
            placeholder="Magazzino Rossi, gennaio"
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? 'classe-errore' : undefined}
            onChange={(e) => setName(e.target.value)}
          />
          {error && (
            <span id="classe-errore" className="errore-campo">
              {error}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="classe-corso">Corso</label>
          <select id="classe-corso" className="select" value={chosen} onChange={(e) => setChoice(e.target.value)}>
            {courses.length > 0 && (
              <optgroup label="Corsi">
                {courses.map((c) => (
                  <option key={c.courseId} value={`corso:${c.courseId}`}>
                    {c.title}
                  </option>
                ))}
              </optgroup>
            )}
            <optgroup label="Solo lo scenario, senza corso">
              {[...scenarios.entries()].map(([id, label]) => (
                <option key={id} value={`scenario:${id}`}>
                  {label}
                </option>
              ))}
            </optgroup>
          </select>
        </div>
        <div className="azioni-modulo">
          <button className="btn btn-secondario" type="button" onClick={onCancel}>
            Annulla
          </button>
          <button className="btn btn-primario" type="submit" disabled={sending}>
            {sending ? 'Creazione…' : 'Crea classe'}
          </button>
        </div>
      </form>
      {course && (
        <p className="muted descrizione-corso">
          {courseMeta(course)} · {course.lessons.length} lezioni
          {course.entryQuiz.length > 0 && ` · quiz d’ingresso di ${course.entryQuiz.length} domande`}. {course.description}
        </p>
      )}
    </section>
  )
}
