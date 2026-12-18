// Creazione di una sessione (RF-11), in due passi e un riepilogo a lato. Pensata per formatori
// con molte classi e molti studenti: la classe è un menu, gli studenti tessere con ricerca.
// 1. Chi entra nel visore: la classe (RF-31) restringe l'elenco ai suoi iscritti; in alternativa
//    un ospite senza account (RF-38).
// 2. Simulazione: lo scenario e la situazione (RF-37). Con una classe valgono quelle previste dal
//    corso della classe (RF-39); "Casuale" la estrae il database alla creazione.
// Dopo la creazione si passa alla pagina della sessione, che genera subito il codice di 6 cifre.
import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import { loadCourses } from '../../lib/coursesData'
import { courseSituationIds, type CourseModel } from '../../lib/courses'
import { classColor, membersLabel, type ClassItem } from '../../lib/classes'
import { allowedSituations, situationsOf, type SituationOption } from '../../lib/sessions'
import { Icona } from '../../components/Icona'

interface Option {
  id: string
  label: string
}

interface ScenarioOption extends Option {
  situations: SituationOption[]
}

type Who = 'studente' | 'ospite'

/** Valore della scelta "Ospite" nell'elenco delle persone. */
const GUEST = 'ospite'

export function NuovaSessione() {
  const auth = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [students, setStudents] = useState<Option[] | null>(null)
  const [scenarios, setScenarios] = useState<ScenarioOption[] | null>(null)
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [courses, setCourses] = useState<CourseModel[]>([])
  const [classId, setClassId] = useState(params.get('classe') ?? '')
  const [who, setWho] = useState<Who>('studente')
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
    ]).then(([st, sc, cl, co]) => {
      if (!current) return
      setClasses(cl.classes.filter((c) => !c.archived_at))
      setCourses(co.courses)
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

  const guest = who === 'ospite'
  const cls = classes.find((c) => c.id === classId)
  const course = cls?.course_id ? courses.find((c) => c.courseId === cls.course_id) : undefined
  // Con una classe: solo i suoi iscritti e il suo scenario.
  const pool = cls && students ? students.filter((s) => cls.memberIds.includes(s.id)) : (students ?? [])
  const needle = search.trim().toLowerCase()
  const shown = needle ? pool.filter((s) => s.label.toLowerCase().includes(needle)) : pool
  const student = students?.find((s) => s.id === studentId)
  const effectiveScenario = cls ? cls.scenario_id : scenarioId
  const scenario = scenarios?.find((s) => s.id === effectiveScenario)
  const situations = allowedSituations(scenario?.situations ?? [], courseSituationIds(course, effectiveScenario))
  // Con una sola situazione non c'è niente da estrarre: è già quella.
  const chosenSituation = situations.length === 1 ? situations[0] : situations.find((s) => s.id === situationId)

  function chooseClass(id: string) {
    setClassId(id)
    setSituationId('')
    setSearch('')
    const c = classes.find((x) => x.id === id)
    if (c && studentId && !c.memberIds.includes(studentId)) setStudentId('')
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in') return
    setError(null)
    if (!guest && !studentId) {
      setError('Scegli lo studente, oppure "Ospite" per chi non ha un account.')
      return
    }
    if (!effectiveScenario) {
      setError('Scegli lo scenario.')
      return
    }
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
          <p>Scegli chi entra nel visore e quale simulazione fa. Poi ricevi il codice di 6 cifre.</p>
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
        <form className="ns-griglia" onSubmit={(e) => void onSubmit(e)} noValidate>
          <div className="ns-passi">
            <Passo numero={1} titolo="Chi entra nel visore">
              <div className="campo ns-classe-campo">
                <label htmlFor="classe">Classe</label>
                <div className="ns-select-segno">
                  {cls && (
                    <span className="ns-classe-segno" style={{ backgroundColor: classColor(cls.id) }} aria-hidden="true" />
                  )}
                  <select id="classe" className="select" value={classId} onChange={(e) => chooseClass(e.target.value)}>
                    <option value="">Nessuna classe: tutti i tuoi studenti</option>
                    {classes.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.name} ({membersLabel(c.memberIds.length)})
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <fieldset className="ns-gruppo">
                <legend>{cls ? `Studenti di ${cls.name}` : 'Studente'}</legend>
                {pool.length > 0 && (
                  <div className="ns-cerca-riga">
                    <input
                      className="input ns-cerca"
                      type="search"
                      placeholder="Cerca un codice, es. MR-004"
                      aria-label="Cerca uno studente"
                      value={search}
                      onChange={(e) => setSearch(e.target.value)}
                    />
                    <span className="muted ns-conteggio">
                      {shown.length === pool.length ? membersLabel(pool.length) : `${shown.length} di ${pool.length}`}
                    </span>
                  </div>
                )}
                <div className="ns-persone">
                  <Scelta
                    name="chi"
                    value={GUEST}
                    checked={guest}
                    onChange={() => setWho('ospite')}
                    className="ns-persona ns-ospite"
                  >
                    <span className="avatar ns-avatar-ospite" aria-hidden="true">
                      <Icona name="ospite" size={18} />
                    </span>
                    <span className="ns-testo">
                      <span className="ns-titolo">Ospite</span>
                      <span className="ns-sotto">Senza account</span>
                    </span>
                  </Scelta>
                  {shown.map((s) => (
                    <Scelta
                      key={s.id}
                      name="chi"
                      value={s.id}
                      checked={!guest && studentId === s.id}
                      onChange={() => {
                        setWho('studente')
                        setStudentId(s.id)
                      }}
                      className="ns-persona"
                    >
                      <span className={`avatar ${toneOf(s.label)}`} aria-hidden="true">
                        {s.label.slice(-2)}
                      </span>
                      <span className="ns-titolo codice">{s.label}</span>
                    </Scelta>
                  ))}
                </div>
                {pool.length > 0 && shown.length === 0 && (
                  <p className="aiuto">Nessun codice contiene “{search.trim()}”.</p>
                )}
                {pool.length === 0 && (
                  <p className="aiuto">
                    {cls ? 'Nessuno studente in questa classe: ' : 'Nessuno studente registrato: '}
                    <Link className="link" to={cls ? `/classi/${cls.id}/persone` : '/studenti'}>
                      {cls ? 'iscrivili dalla classe' : 'registra uno studente'}
                    </Link>
                    , oppure fai provare un ospite.
                  </p>
                )}
                {guest && (
                  <p className="ns-nota">
                    Per chi non ha un account, per esempio in una demo. Segui la prova dal vivo e nella pagina della
                    sessione, ma non entra in nessuna classe, nei risultati o nei dati xAPI.
                  </p>
                )}
              </fieldset>
            </Passo>

            <Passo numero={2} titolo="Simulazione">
              {cls || scenarios.length === 1 ? (
                <p className="ns-scenario">
                  <span className="muted">Scenario</span> <strong>{scenario?.label ?? effectiveScenario}</strong>
                  {course && <span className="muted"> · dal corso {course.title}</span>}
                </p>
              ) : (
                <div className="campo">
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
                <fieldset className="ns-gruppo">
                  <legend>Situazione</legend>
                  <div className="ns-situazioni">
                    {situations.length > 1 && (
                      <Scelta
                        name="situazione"
                        value=""
                        checked={!chosenSituation}
                        onChange={() => setSituationId('')}
                        className="ns-situazione"
                      >
                        <span className="ns-icona tono-lavanda" aria-hidden="true">
                          <Icona name="dado" />
                        </span>
                        <span className="ns-testo">
                          <span className="ns-titolo">Casuale</span>
                          <span className="ns-sotto">Una delle {situations.length}: la vedi dopo aver creato la sessione.</span>
                        </span>
                      </Scelta>
                    )}
                    {situations.map((s) => (
                      <Scelta
                        key={s.id}
                        name="situazione"
                        value={s.id}
                        checked={s.id === chosenSituation?.id}
                        onChange={() => setSituationId(s.id)}
                        className="ns-situazione"
                      >
                        <span className="ns-icona tono-pesca" aria-hidden="true">
                          <Icona name="fiamma" />
                        </span>
                        <span className="ns-testo">
                          <span className="ns-titolo">{s.label}</span>
                          {s.description && <span className="ns-sotto">{s.description}</span>}
                        </span>
                      </Scelta>
                    ))}
                  </div>
                  <p className="aiuto">
                    {course && situations.length < (scenario?.situations.length ?? 0)
                      ? 'Solo le situazioni previste dal corso della classe. '
                      : ''}
                    I dettagli cambiano a ogni tentativo.
                  </p>
                </fieldset>
              )}
            </Passo>
          </div>

          <aside className="carta ns-riepilogo" aria-label="Riepilogo">
            <h2>Riepilogo</h2>
            <dl>
              <div>
                <dt>Nel visore</dt>
                <dd className={guest || student ? undefined : 'muted'}>
                  {guest ? 'Ospite senza account' : (student?.label ?? 'Da scegliere')}
                </dd>
              </div>
              <div>
                <dt>Classe</dt>
                <dd>{cls && !guest ? cls.name : 'Nessuna'}</dd>
              </div>
              <div>
                <dt>Simulazione</dt>
                <dd>{chosenSituation ? chosenSituation.label : situations.length > 0 ? 'Casuale' : (scenario?.label ?? '—')}</dd>
              </div>
            </dl>
            <button className="btn btn-primario ns-crea" type="submit" disabled={sending}>
              <Icona name="visore" />
              {sending ? 'Creazione…' : 'Crea e genera il codice'}
            </button>
            <p className={`stato-modulo${error ? ' errore' : ''}`} role="status">
              {error ?? ''}
            </p>
          </aside>
        </form>
      )}
    </>
  )
}

const TONI = ['tono-lavanda', 'tono-menta', 'tono-pesca', 'tono-cielo']

/** Colore dell'avatar legato al codice, così non cambia quando si filtra l'elenco. */
function toneOf(label: string): string {
  let n = 0
  for (const ch of label) n = (n * 31 + ch.charCodeAt(0)) >>> 0
  return TONI[n % TONI.length]
}

function randomOf(list: SituationOption[]): string | null {
  return list.length > 0 ? list[Math.floor(Math.random() * list.length)].id : null
}

function Passo({ numero, titolo, children }: { numero: number; titolo: string; children: ReactNode }) {
  return (
    <section className="carta ns-passo">
      <h2 className="ns-passo-titolo">
        <span className="ns-numero" aria-hidden="true">
          {numero}
        </span>
        {titolo}
      </h2>
      {children}
    </section>
  )
}

/** Scelta a carta: un radio vero, nascosto, dentro un'etichetta cliccabile. */
function Scelta({
  name,
  value,
  checked,
  onChange,
  className,
  children,
}: {
  name: string
  value: string
  checked: boolean
  onChange: () => void
  className: string
  children: ReactNode
}) {
  return (
    <label className={`ns-scelta ${className}${checked ? ' scelta-attiva' : ''}`}>
      <input className="sr-only" type="radio" name={name} value={value} checked={checked} onChange={onChange} />
      {children}
      <span className="ns-spunta" aria-hidden="true">
        <Icona name="spunta" size={14} />
      </span>
    </label>
  )
}
