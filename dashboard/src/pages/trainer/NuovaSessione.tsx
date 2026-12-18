// Creazione di una sessione (RF-11), in due passi e un riepilogo a lato. Pensata per formatori
// con molte classi e molti studenti: la classe è un menu, gli studenti un elenco con ricerca.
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
import { membersLabel, type ClassItem } from '../../lib/classes'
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
              <div className="ns-riga-campi">
                <div className="campo">
                  <label htmlFor="classe">Classe</label>
                  <select id="classe" className="select" value={classId} onChange={(e) => chooseClass(e.target.value)}>
                    <option value="">Nessuna classe: tutti i tuoi studenti</option>
                    {classes.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.name} ({membersLabel(c.memberIds.length)})
                      </option>
                    ))}
                  </select>
                </div>
                <fieldset className="ns-interruttore">
                  <legend className="sr-only">Chi entra</legend>
                  <label className={who === 'studente' ? 'attivo' : undefined}>
                    <input className="sr-only" type="radio" name="chi" checked={who === 'studente'} onChange={() => setWho('studente')} />
                    Studente
                  </label>
                  <label className={guest ? 'attivo' : undefined}>
                    <input className="sr-only" type="radio" name="chi" checked={guest} onChange={() => setWho('ospite')} />
                    Ospite senza account
                  </label>
                </fieldset>
              </div>

              {guest ? (
                <p className="ns-nota">
                  Per chi non ha un account, per esempio in una demo. Segui la prova dal vivo e nella pagina della
                  sessione, ma non entra in nessuna classe, nei risultati o nei dati xAPI.
                </p>
              ) : pool.length === 0 ? (
                <p className="muted">
                  {cls ? 'Nessuno studente in questa classe. ' : 'Nessuno studente registrato. '}
                  <Link className="link" to={cls ? `/classi/${cls.id}/persone` : '/studenti'}>
                    {cls ? 'Iscrivili dalla classe' : 'Registra uno studente'}
                  </Link>
                  , oppure scegli Ospite.
                </p>
              ) : (
                <div className="ns-elenco-blocco">
                  <div className="ns-elenco-testa">
                    <input
                      className="input"
                      type="search"
                      placeholder="Cerca un codice"
                      aria-label="Cerca uno studente"
                      value={search}
                      onChange={(e) => setSearch(e.target.value)}
                    />
                    <span className="muted ns-conteggio">
                      {shown.length === pool.length ? membersLabel(pool.length) : `${shown.length} di ${pool.length}`}
                    </span>
                  </div>
                  <div className="ns-elenco" role="radiogroup" aria-label="Studente">
                    {shown.map((s) => (
                      <label key={s.id} className={`ns-voce${studentId === s.id ? ' scelta-attiva' : ''}`}>
                        <input type="radio" name="studente" value={s.id} checked={studentId === s.id} onChange={() => setStudentId(s.id)} />
                        <span className="codice">{s.label}</span>
                      </label>
                    ))}
                    {shown.length === 0 && <p className="muted ns-vuoto">Nessun codice contiene “{search.trim()}”.</p>}
                  </div>
                </div>
              )}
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
                  <div className="ns-elenco ns-elenco-alto">
                    {situations.length > 1 && (
                      <label className={`ns-voce ns-voce-lunga${!chosenSituation ? ' scelta-attiva' : ''}`}>
                        <input type="radio" name="situazione" checked={!chosenSituation} onChange={() => setSituationId('')} />
                        <span>
                          <span className="ns-titolo">Casuale</span>
                          <span className="ns-sotto">Una delle {situations.length}: la vedi dopo aver creato la sessione.</span>
                        </span>
                      </label>
                    )}
                    {situations.map((s) => (
                      <label key={s.id} className={`ns-voce ns-voce-lunga${s.id === chosenSituation?.id ? ' scelta-attiva' : ''}`}>
                        <input type="radio" name="situazione" checked={s.id === chosenSituation?.id} onChange={() => setSituationId(s.id)} />
                        <span>
                          <span className="ns-titolo">{s.label}</span>
                          {s.description && <span className="ns-sotto">{s.description}</span>}
                        </span>
                      </label>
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
