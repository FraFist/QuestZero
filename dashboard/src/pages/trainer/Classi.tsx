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
import { SESSION_COLUMNS, loadScenarioNames, loadSituations, participantLabel, statusLabel, type SessionRow, type SituationOption } from '../../lib/sessions'
import { createClass, loadClasses } from '../../lib/classesData'
import { loadCourses, loadMeetings } from '../../lib/coursesData'
import { useEnte } from '../../lib/ente-context'
import { coursesForOrg, trainerInScope } from '../../lib/ente'
import { loadOrganizations } from '../../lib/enteData'
import { courseMeta, meetingKindLabel, splitMeetings, type CourseModel, type Meeting } from '../../lib/courses'
import { membersLabel, validateClassName, type ClassItem } from '../../lib/classes'
import { formatDate, formatDateTime, formatTime, greeting } from '../../lib/format'
import type { SessionListItem } from '../../lib/sessionList'
import { ClasseCarta, PilaAvatar } from '../../components/ClasseCarta'
import { Icona } from '../../components/Icona'
import type { IconName } from '../../lib/icons'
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
  // Codici degli studenti (per gli avatar) e incontri delle classi (agenda a destra).
  const [codes, setCodes] = useState<Map<string, string>>(new Map())
  const [meetings, setMeetings] = useState<Meeting[]>([])
  const [now] = useState(() => new Date())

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
      supabase.from('profiles').select('id, participant_code').eq('role', 'participant'),
    ]).then(([c, n, s, t, k, o, p]) => {
      if (!current) return
      setCodes(new Map((p.data ?? []).map((r) => [r.id, r.participant_code ?? ''])))
      void loadMeetings(c.classes.filter((x) => !x.archived_at).map((x) => x.id)).then((m) => {
        if (current) setMeetings(m)
      })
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
          participantCode: participantLabel(s),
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

  const me = auth.status === 'signed_in' ? auth.profile.display_name : null
  const orgName = ente.enabled ? ente.orgs.find((o) => o.id === ente.selected)?.name : undefined
  const today = now.toLocaleDateString('it-IT', { weekday: 'long', day: 'numeric', month: 'long' })
  const studentsInClasses = new Set(active.flatMap((c) => c.memberIds)).size
  const nextMeetings = splitMeetings(
    meetings.filter((m) => active.some((c) => c.id === m.class_id)),
    now,
  ).next
  const nextMeeting = nextMeetings[0]
  const courseOf = (c: ClassItem) => courses.find((k) => k.courseId === c.course_id)
  const nextOf = (classId: string) => nextMeetings.find((m) => m.class_id === classId)

  return (
    <>
      <div className="benvenuto">
        <div>
          <h1>
            {greeting(now)}
            {me ? `, ${me.split(' ')[0]}` : ''}
          </h1>
          <p>
            {today}
            {orgName ? ` · ${orgName}` : ''}
          </p>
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
                <Icona name="visore" />
                Sessione di prova
              </Link>
              <button className="btn btn-primario" type="button" onClick={() => setShowForm((v) => !v)} aria-expanded={showForm}>
                <Icona name="piu" />
                Nuova classe
              </button>
            </>
          )}
        </div>
      </div>

      <ul className="cifre" aria-label="In breve">
        <Cifra icon="classi" tone="cielo" value={String(active.length)} label={active.length === 1 ? 'classe attiva' : 'classi attive'} />
        <Cifra icon="studenti" tone="menta" value={String(studentsInClasses)} label="studenti nelle classi" />
        <Cifra icon="visore" tone="pesca" value={String(open.length)} label={open.length === 1 ? 'sessione aperta ora' : 'sessioni aperte ora'} />
        <Cifra
          icon="calendario"
          tone="lavanda"
          text
          value={nextMeeting ? formatDayMonth(nextMeeting.starts_at) : 'Nessuno'}
          label="prossimo incontro in aula"
        />
      </ul>

      {isTrainer && showForm && <NuovaClasse scenarios={names} courses={courses} onCancel={() => setShowForm(false)} />}

      {loadError && (
        <div className="avviso avviso-errore" role="alert">
          Dati non caricati del tutto: controlla la connessione e ricarica la pagina.
        </div>
      )}

      <div className="home-griglia">
        <div className="home-principale">
          {open.length > 0 && (
            <section>
              <div className="titolo-sezione">
                <h2>Aperte adesso</h2>
              </div>
              <div className="elenco-sessioni">
                {open.map((s) => (
                  <Link key={s.id} className="carta sessione-carta" to={`/sessioni/${s.id}`}>
                    <span className={`esito ${s.status === 'active' ? 'esito-attivo' : 'esito-neutro'}`}>{statusLabel(s.status)}</span>
                    <h3 className="codice">{participantLabel(s)}</h3>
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

          <section>
            <div className="titolo-sezione">
              <h2>{isTrainer ? 'Le tue classi' : 'Classi'}</h2>
            </div>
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
                {active.map((c) => {
                  const m = nextOf(c.id)
                  return (
                    <li key={c.id}>
                      <ClasseCarta id={c.id} to={`/classi/${c.id}`} name={c.name} subtitle={subtitle(c)} level={courseOf(c)?.level}>
                        <PilaAvatar
                          codes={c.memberIds.map((id) => codes.get(id) ?? '').filter(Boolean)}
                          label={membersLabel(c.memberIds.length)}
                        />
                        {!isTrainer && <span className="muted">{trainers.get(c.trainer_id) ?? 'Formatore'}</span>}
                        {openByClass(c.id) > 0 ? (
                          <span className="esito esito-attivo">
                            {openByClass(c.id)} {openByClass(c.id) === 1 ? 'sessione aperta' : 'sessioni aperte'}
                          </span>
                        ) : (
                          <span className="classe-riga">
                            <Icona name="calendario" size={16} />
                            {m ? `${meetingKindLabel(m.kind)}, ${formatDateTime(m.starts_at)}` : `Dal ${formatDate(c.created_at)}`}
                          </span>
                        )}
                      </ClasseCarta>
                    </li>
                  )
                })}
              </ul>
            )}
          </section>

          {archived.length > 0 && (
            <details className="archiviate">
              <summary>Classi archiviate ({archived.length})</summary>
              <ul className="elenco-classi">
                {archived.map((c) => (
                  <li key={c.id}>
                    <ClasseCarta id={c.id} to={`/classi/${c.id}`} name={c.name} subtitle={subtitle(c)} level={courseOf(c)?.level} archived>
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
        </div>

        <aside className="home-lato">
          <section className="pannello" aria-labelledby="agenda-titolo">
            <h2 id="agenda-titolo">Prossimi incontri</h2>
            {nextMeetings.length === 0 ? (
              <p className="pannello-vuoto">Nessun incontro in programma. Si aggiungono dalla bacheca di una classe: data, luogo e tipo.</p>
            ) : (
              <ul className="agenda">
                {nextMeetings.slice(0, 5).map((m, i) => (
                  <li key={m.id}>
                    <Link to={`/classi/${m.class_id}`}>
                      <span className={`agenda-data tono-${AGENDA_TONES[i % AGENDA_TONES.length]}`}>
                        <span className="agenda-giorno">{new Date(m.starts_at).getDate()}</span>
                        <span className="agenda-mese">{formatMonth(m.starts_at)}</span>
                      </span>
                      <span className="agenda-testo">
                        <span className="agenda-titolo">{meetingKindLabel(m.kind)}</span>
                        <span className="muted">{classes?.find((c) => c.id === m.class_id)?.name}</span>
                        <span className="muted">
                          {formatTime(m.starts_at)} · {m.place}
                        </span>
                      </span>
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </aside>
      </div>
    </>
  )
}

const AGENDA_TONES = ['lavanda', 'menta', 'pesca', 'cielo'] as const

function formatDayMonth(iso: string): string {
  return new Date(iso).toLocaleDateString('it-IT', { day: 'numeric', month: 'short' }).replace('.', '')
}
function formatMonth(iso: string): string {
  return new Date(iso).toLocaleDateString('it-IT', { month: 'short' }).replace('.', '')
}

/** Una cifra in apertura: icona su fondo pastello, valore e cosa conta. */
function Cifra({
  icon,
  tone,
  value,
  label,
  text = false,
}: {
  icon: IconName
  tone: 'cielo' | 'menta' | 'pesca' | 'lavanda' | 'sole'
  value: string
  label: string
  text?: boolean
}) {
  return (
    <li className="cifra">
      <span className={`cifra-icona tono-${tone}`}>
        <Icona name={icon} size={24} />
      </span>
      <span>
        <span className={`cifra-valore${text ? ' testo' : ''}`}>{value}</span>
        <span className="cifra-etichetta">{label}</span>
      </span>
    </li>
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
  const scenarioId = course ? course.scenarioId : chosen.slice('scenario:'.length)
  // Situazioni dello scenario (RF-39): tutte abilitate all'inizio; si tolgono con un clic.
  const [situations, setSituations] = useState<{ scenarioId: string; list: SituationOption[] } | null>(null)
  const [off, setOff] = useState<string[]>([])
  useEffect(() => {
    if (!scenarioId) return
    let current = true
    void loadSituations(scenarioId).then((list) => {
      if (current) setSituations({ scenarioId, list })
    })
    return () => {
      current = false
    }
  }, [scenarioId])
  const situationList = situations?.scenarioId === scenarioId ? situations.list : []
  const enabled = situationList.filter((x) => !off.includes(x.id))

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in') return
    const invalid = validateClassName(name)
    if (invalid || !chosen) {
      setError(invalid ?? 'Scegli il corso.')
      return
    }
    if (situationList.length > 0 && enabled.length === 0) {
      setError('Abilita almeno una situazione.')
      return
    }
    setSending(true)
    // Tutte abilitate = null: valgono anche le situazioni che si aggiungeranno al catalogo.
    const situationIds = enabled.length === situationList.length ? null : enabled.map((x) => x.id)
    const id = await createClass(auth.session.user.id, name, scenarioId, course?.courseId ?? null, situationIds)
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
      {situationList.length > 0 && (
        <fieldset className="ns-gruppo">
          <legend>Situazioni abilitate in questa classe</legend>
          <div className="ns-situazioni">
            {situationList.map((x) => {
              const on = !off.includes(x.id)
              return (
                <label key={x.id} className={`ns-scelta ns-situazione${on ? ' scelta-attiva' : ''}`}>
                  <input
                    className="sr-only"
                    type="checkbox"
                    checked={on}
                    onChange={() => setOff(on ? [...off, x.id] : off.filter((y) => y !== x.id))}
                  />
                  <span className="ns-icona tono-pesca" aria-hidden="true">
                    <Icona name="fiamma" />
                  </span>
                  <span className="ns-testo">
                    <span className="ns-titolo">{x.label}</span>
                    {x.description && <span className="ns-sotto">{x.description}</span>}
                  </span>
                  <span className="ns-spunta" aria-hidden="true">
                    <Icona name="spunta" size={14} />
                  </span>
                </label>
              )
            })}
          </div>
          <p className="aiuto">
            Nelle sessioni della classe si propongono solo queste, e "Casuale" pesca solo tra queste. Con tutte
            abilitate valgono anche quelle che arriveranno in futuro.
          </p>
        </fieldset>
      )}
      {course && (
        <p className="muted descrizione-corso">
          {courseMeta(course)} · {course.lessons.length} lezioni
          {course.entryQuiz.length > 0 && ` · quiz d’ingresso di ${course.entryQuiz.length} domande`}. {course.description}
        </p>
      )}
    </section>
  )
}
