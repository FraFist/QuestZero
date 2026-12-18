// Creazione di una sessione VR (RF-11). Pensata per formatori con molte classi e molti studenti:
// 1. Chi entra: le classi come schede (Tutti · classe A · classe B…) restringono gli studenti ai
//    loro iscritti (RF-31); gli studenti sono chip compatte con lo stato per lo scenario (da fare,
//    da ripetere, completato), con chi deve ancora farlo in cima. L'ospite senza account (RF-38)
//    è una scelta a parte, non uno studente.
// 2. Situazione (RF-37): quelle previste dal corso della classe (RF-39), "Casuale" già scelta;
//    la estrae il database alla creazione.
// In basso una barra fissa riassume la scelta in una riga e crea la sessione; il pulsante resta
// spento e dice cosa manca finché non è stato scelto chi entra.
// Dopo la creazione si passa alla pagina della sessione, che genera subito il codice di 6 cifre.
import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import { loadCourses } from '../../lib/coursesData'
import { courseSituationIds, type CourseModel } from '../../lib/courses'
import { classColor, membersLabel, type ClassItem } from '../../lib/classes'
import {
  STUDENT_STATUS_LABELS,
  allowedSituations,
  situationIcon,
  situationsOf,
  sortByStatus,
  studentStatuses,
  type SituationOption,
  type StudentStatus,
} from '../../lib/sessions'
import type { IconName } from '../../lib/icons'
import { Icona } from '../../components/Icona'

interface Option {
  id: string
  label: string
}

interface ScenarioOption extends Option {
  situations: SituationOption[]
}

type AttemptRow = {
  participant_id: string | null
  scenario_id: string
  ended_at: string | null
  end_reason: string | null
  outcome: string | null
}

export function NuovaSessione() {
  const auth = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [students, setStudents] = useState<Option[] | null>(null)
  const [scenarios, setScenarios] = useState<ScenarioOption[] | null>(null)
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [courses, setCourses] = useState<CourseModel[]>([])
  const [attempts, setAttempts] = useState<AttemptRow[]>([])
  const [classId, setClassId] = useState(params.get('classe') ?? '')
  const [guest, setGuest] = useState(false)
  const [studentId, setStudentId] = useState(params.get('studente') ?? '')
  const [search, setSearch] = useState('')
  const [scenarioId, setScenarioId] = useState('')
  // '' = "Casuale"
  const [situationId, setSituationId] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase.from('profiles').select('id, participant_code').eq('role', 'participant').order('participant_code'),
      supabase.from('scenarios_latest').select('scenario_id, name, catalog').order('name'),
      loadClasses(),
      loadCourses(),
      supabase.from('attempt_overview').select('participant_id, scenario_id, ended_at, end_reason, outcome'),
    ]).then(([st, sc, cl, co, at]) => {
      if (!current) return
      setClasses(cl.classes.filter((c) => !c.archived_at))
      setCourses(co.courses)
      setAttempts((at.data ?? []) as AttemptRow[])
      setStudents((st.data ?? []).map((s) => ({ id: s.id, label: s.participant_code ?? s.id })))
      const scen = (sc.data ?? []).map((s) => ({
        id: s.scenario_id,
        label: s.name ?? s.scenario_id,
        situations: situationsOf(s.catalog),
      }))
      setScenarios(scen)
      // Con un solo scenario (l'MVP) è già scelto.
      if (scen.length === 1) setScenarioId(scen[0].id)
    })
    return () => {
      current = false
    }
  }, [])

  if (auth.status !== 'signed_in') return null

  const cls = classes.find((c) => c.id === classId)
  const course = cls?.course_id ? courses.find((c) => c.courseId === cls.course_id) : undefined
  const effectiveScenario = cls ? cls.scenario_id : scenarioId
  const scenario = scenarios?.find((s) => s.id === effectiveScenario)
  const situations = allowedSituations(scenario?.situations ?? [], courseSituationIds(course, effectiveScenario))
  // Con una sola situazione non c'è niente da estrarre: è già quella.
  const chosenSituation = situations.length === 1 ? situations[0] : situations.find((s) => s.id === situationId)

  // Con una classe: solo i suoi iscritti. Stato per lo scenario che faranno, chi deve farlo in cima.
  const statuses = studentStatuses(attempts, effectiveScenario)
  const statusOf = (id: string): StudentStatus => statuses.get(id) ?? 'da-fare'
  const pool = sortByStatus(cls && students ? students.filter((s) => cls.memberIds.includes(s.id)) : (students ?? []), statuses)
  const needle = search.trim().toLowerCase()
  const shown = needle ? pool.filter((s) => s.label.toLowerCase().includes(needle)) : pool
  const todo = pool.filter((s) => statusOf(s.id) === 'da-fare').length
  const student = students?.find((s) => s.id === studentId)

  // Cosa manca per creare la sessione (null = si può creare).
  const missing = !guest && !student ? 'Scegli chi entra nel visore' : !effectiveScenario ? 'Scegli lo scenario' : null
  const situationLabel = chosenSituation ? chosenSituation.label : situations.length > 0 ? 'Situazione casuale' : (scenario?.label ?? '')

  function chooseClass(id: string) {
    setClassId(id)
    setSituationId('')
    setSearch('')
    const c = classes.find((x) => x.id === id)
    if (c && studentId && !c.memberIds.includes(studentId)) setStudentId('')
  }

  function chooseStudent(id: string) {
    setGuest(false)
    setStudentId(id)
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in' || missing) return
    setError(null)
    setSending(true)
    const { data, error } = await supabase
      .from('sessions')
      .insert({
        // null = ospite senza account (RF-38): non entra nella classe né nei risultati.
        participant_id: guest ? null : studentId,
        trainer_id: auth.session.user.id,
        scenario_id: effectiveScenario,
        class_id: cls && !guest ? cls.id : null,
        // null = "Casuale": la estrae il database (RF-37). Per un ospite il database non conosce la
        // classe, quindi "Casuale" tra le situazioni del corso si fa qui.
        situation_id: chosenSituation ? chosenSituation.id : guest && cls ? randomOf(situations) : null,
      })
      .select('id')
      .single()
    setSending(false)
    if (error || !data) {
      setError('Sessione non creata. Controlla le scelte e riprova.')
      return
    }
    navigate(`/sessioni/${data.id}`, { state: { nuova: true } })
  }

  const loading = students === null || scenarios === null

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Nuova sessione VR</h1>
          <p>Scegli chi entra nel visore e la situazione. Poi ricevi il codice di 6 cifre.</p>
        </div>
      </div>

      {loading ? (
        <p className="muted">Caricamento…</p>
      ) : scenarios.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessuno scenario pubblicato</h2>
          <p>L'amministratore deve pubblicare il catalogo dello scenario prima delle sessioni.</p>
        </section>
      ) : (
        <form className="ns-modulo" onSubmit={(e) => void onSubmit(e)} noValidate>
          <Passo numero={1} titolo="Chi entra nel visore">
            {classes.length > 0 && (
              <div className="ns-schede" role="radiogroup" aria-label="Classe">
                <Scheda checked={!cls} onChange={() => chooseClass('')}>
                  Tutti
                </Scheda>
                {classes.map((c) => (
                  <Scheda key={c.id} checked={c.id === classId} onChange={() => chooseClass(c.id)}>
                    <span className="ns-scheda-segno" style={{ backgroundColor: classColor(c.id) }} aria-hidden="true" />
                    {c.name}
                    <span className="ns-scheda-conta" aria-label={membersLabel(c.memberIds.length)}>
                      {c.memberIds.length}
                    </span>
                  </Scheda>
                ))}
              </div>
            )}

            {pool.length > 0 ? (
              <>
                <div className="ns-cerca-riga">
                  <input
                    className="input"
                    type="search"
                    placeholder="Cerca un codice, es. MR-004"
                    aria-label="Cerca uno studente"
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                  />
                  <span className="ns-conteggio">
                    {shown.length === pool.length ? membersLabel(pool.length) : `${shown.length} di ${pool.length}`}
                    {todo > 0 && ` · ${todo} da fare`}
                  </span>
                </div>
                <div className={`ns-chip-griglia${guest ? ' ns-spente' : ''}`} role="radiogroup" aria-label="Studente">
                  {shown.map((s) => {
                    const st = statusOf(s.id)
                    const on = !guest && studentId === s.id
                    return (
                      <label key={s.id} className={`ns-chip${on ? ' scelta-attiva' : ''}`}>
                        <input
                          className="sr-only"
                          type="radio"
                          name="studente"
                          value={s.id}
                          checked={on}
                          onChange={() => chooseStudent(s.id)}
                        />
                        <span className="ns-chip-codice codice">{s.label}</span>
                        <span className={`ns-stato ns-stato-${st}`}>
                          {st === 'completato' && <Icona name="spunta" size={12} />}
                          {STUDENT_STATUS_LABELS[st]}
                        </span>
                      </label>
                    )
                  })}
                  {shown.length === 0 && <p className="aiuto">Nessun codice contiene “{search.trim()}”.</p>}
                </div>
              </>
            ) : (
              <p className="aiuto">
                {cls ? 'Nessuno studente in questa classe: ' : 'Nessuno studente registrato: '}
                <Link className="link" to={cls ? `/classi/${cls.id}/persone` : '/studenti'}>
                  {cls ? 'iscrivili dalla classe' : 'registra uno studente'}
                </Link>
                .
              </p>
            )}

            {guest ? (
              <div className="ns-nota" role="status">
                <Icona name="ospite" size={18} />
                <p>
                  <strong>Entra un ospite senza account.</strong> Va bene per una demo: segui la prova dal vivo, ma non
                  entra in nessuna classe, nei risultati o nei dati xAPI.{' '}
                  <button type="button" className="ns-link" onClick={() => setGuest(false)}>
                    Scegli uno studente
                  </button>
                </p>
              </div>
            ) : (
              <button type="button" className="ns-link ns-link-ospite" onClick={() => setGuest(true)}>
                <Icona name="ospite" size={16} />
                Oppure avvia come ospite, senza account
              </button>
            )}
          </Passo>

          <Passo
            numero={2}
            titolo="Situazione"
            dopo={
              scenario && (
                <span className="ns-scenario">
                  <span className="ns-scenario-nome">{scenario.label}</span>
                  {course && <span className="ns-scenario-corso">dal corso {course.title}</span>}
                </span>
              )
            }
          >
            {!cls && scenarios.length > 1 && (
              <div className="campo ns-campo-scenario">
                <label htmlFor="scenario">Scenario</label>
                <select
                  id="scenario"
                  className="select"
                  value={effectiveScenario}
                  onChange={(e) => {
                    setScenarioId(e.target.value)
                    setSituationId('')
                  }}
                >
                  <option value="">Scegli uno scenario</option>
                  {scenarios.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.label}
                    </option>
                  ))}
                </select>
              </div>
            )}
            {situations.length > 0 && (
              <>
                <p className="ns-sottotitolo">
                  {course && situations.length < (scenario?.situations.length ?? 0) ? 'Solo quelle previste dal corso. ' : ''}
                  Il punto esatto e i dettagli cambiano a ogni tentativo.
                </p>
                <div className="ns-situazioni" role="radiogroup" aria-label="Situazione">
                  {situations.length > 1 && (
                    <Carta checked={!chosenSituation} onChange={() => setSituationId('')}>
                      <span className="ns-icona tono-lavanda" aria-hidden="true">
                        <Icona name="dado" />
                      </span>
                      <span className="ns-testo">
                        <span className="ns-titolo">Casuale</span>
                        <span className="ns-sotto">Una delle {situations.length}: la vedi dopo aver creato la sessione.</span>
                      </span>
                    </Carta>
                  )}
                  {situations.map((s) => {
                    const icon = situationIcon(s.id)
                    return (
                      <Carta key={s.id} checked={s.id === chosenSituation?.id} onChange={() => setSituationId(s.id)}>
                        <span className={`ns-icona ${ICON_TONES[icon]}`} aria-hidden="true">
                          <Icona name={icon} />
                        </span>
                        <span className="ns-testo">
                          <span className="ns-titolo">{s.label}</span>
                          {s.description && <span className="ns-sotto">{s.description}</span>}
                        </span>
                      </Carta>
                    )
                  })}
                </div>
              </>
            )}
          </Passo>

          <div className="ns-barra">
            <p className="ns-barra-testo" role="status">
              {error ? (
                <span className="ns-errore">{error}</span>
              ) : missing ? (
                <span className="ns-manca">{missing}</span>
              ) : (
                <>
                  <strong className={guest ? undefined : 'codice'}>{guest ? 'Ospite' : student?.label}</strong>
                  <span className="ns-barra-sep" aria-hidden="true">
                    ·
                  </span>
                  <span>{situationLabel}</span>
                  {cls && !guest && <span className="ns-barra-classe">{cls.name}</span>}
                </>
              )}
            </p>
            <button className="btn btn-primario" type="submit" disabled={sending || Boolean(missing)}>
              <Icona name="visore" />
              {sending ? 'Creazione…' : 'Genera il codice'}
            </button>
          </div>
        </form>
      )}
    </>
  )
}

const ICON_TONES: Partial<Record<IconName, string>> = {
  presa: 'tono-pesca',
  fulmine: 'tono-sole',
  goccia: 'tono-cielo',
  fiamma: 'tono-pesca',
}

function randomOf(list: SituationOption[]): string | null {
  return list.length > 0 ? list[Math.floor(Math.random() * list.length)].id : null
}

function Passo({ numero, titolo, dopo, children }: { numero: number; titolo: string; dopo?: ReactNode; children: ReactNode }) {
  return (
    <section className="carta ns-passo">
      <div className="ns-passo-testa">
        <h2 className="ns-passo-titolo">
          <span className="ns-numero" aria-hidden="true">
            {numero}
          </span>
          {titolo}
        </h2>
        {dopo}
      </div>
      {children}
    </section>
  )
}

/** Scheda di una classe: un radio vero, nascosto, dentro un'etichetta cliccabile. */
function Scheda({ checked, onChange, children }: { checked: boolean; onChange: () => void; children: ReactNode }) {
  return (
    <label className={`ns-scheda${checked ? ' scelta-attiva' : ''}`}>
      <input className="sr-only" type="radio" name="classe" checked={checked} onChange={onChange} />
      {children}
    </label>
  )
}

/** Carta di una situazione, con la spunta quando è scelta. */
function Carta({ checked, onChange, children }: { checked: boolean; onChange: () => void; children: ReactNode }) {
  return (
    <label className={`ns-scelta ns-situazione${checked ? ' scelta-attiva' : ''}`}>
      <input className="sr-only" type="radio" name="situazione" checked={checked} onChange={onChange} />
      {children}
      <span className="ns-spunta" aria-hidden="true">
        <Icona name="spunta" size={14} />
      </span>
    </label>
  )
}
