// Creazione di una sessione VR (RF-11), sul modello dato da Francesco (PDF del 18/12):
// 1. Chi entra: menu della classe (RF-31) e ricerca sulla stessa riga, poi la tabella degli
//    studenti (codice, nome se c'è, classe, ultima sessione) che scorre in verticale nel riquadro;
//    sotto, il link per un ospite senza account (RF-38).
// 2. Situazione (RF-37): carte in una riga, "Casuale" già scelta; con una classe solo quelle del
//    suo corso (RF-39). "Casuale" la estrae il database alla creazione.
// In basso una barra fissa riassume la scelta e crea la sessione; il pulsante è spento finché non
// è stato scelto chi entra. Dopo la creazione la pagina della sessione genera il codice di 6 cifre.
import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import { loadCourses } from '../../lib/coursesData'
import { courseSituationIds, type CourseModel } from '../../lib/courses'
import { membersLabel, type ClassItem } from '../../lib/classes'
import { allowedSituations, situationIcon, situationsOf, type SituationOption } from '../../lib/sessions'
import { formatDayMonth } from '../../lib/format'
import type { IconName } from '../../lib/icons'
import { Icona } from '../../components/Icona'

interface StudentOption {
  id: string
  code: string
  /** Nome e cognome, se indicato: oggi gli studenti si registrano solo con il codice. */
  name: string | null
}

interface ScenarioOption {
  id: string
  label: string
  situations: SituationOption[]
}

export function NuovaSessione() {
  const auth = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [students, setStudents] = useState<StudentOption[] | null>(null)
  const [scenarios, setScenarios] = useState<ScenarioOption[] | null>(null)
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [courses, setCourses] = useState<CourseModel[]>([])
  // Data dell'ultima sessione di ogni studente.
  const [lastSession, setLastSession] = useState<Map<string, string>>(new Map())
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
      supabase.from('profiles').select('id, participant_code, display_name').eq('role', 'participant').order('participant_code'),
      supabase.from('scenarios_latest').select('scenario_id, name, catalog').order('name'),
      loadClasses(),
      loadCourses(),
      supabase
        .from('sessions')
        .select('participant_id, created_at')
        .not('participant_id', 'is', null)
        .order('created_at', { ascending: false })
        .limit(2000),
    ]).then(([st, sc, cl, co, se]) => {
      if (!current) return
      setClasses(cl.classes.filter((c) => !c.archived_at))
      setCourses(co.courses)
      const last = new Map<string, string>()
      for (const r of se.data ?? []) if (r.participant_id && !last.has(r.participant_id)) last.set(r.participant_id, r.created_at)
      setLastSession(last)
      setStudents((st.data ?? []).map((s) => ({ id: s.id, code: s.participant_code ?? s.id, name: s.display_name })))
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

  // Con una classe solo i suoi iscritti; la ricerca guarda codice e nome.
  const pool = cls && students ? students.filter((s) => cls.memberIds.includes(s.id)) : (students ?? [])
  const needle = search.trim().toLowerCase()
  const shown = needle
    ? pool.filter((s) => s.code.toLowerCase().includes(needle) || (s.name ?? '').toLowerCase().includes(needle))
    : pool
  // La colonna del nome compare solo se qualcuno ce l'ha.
  const withNames = pool.some((s) => s.name)
  const classesOf = (id: string) =>
    classes
      .filter((c) => c.memberIds.includes(id))
      .map((c) => c.name)
      .join(', ')
  const student = students?.find((s) => s.id === studentId)

  // Cosa manca per creare la sessione (null = si può creare).
  const missing = !guest && !student ? 'Scegli chi entra nel visore' : !effectiveScenario ? 'Scegli l\'ambiente' : null
  const situationLabel = chosenSituation ? chosenSituation.label : situations.length > 0 ? 'Scenario casuale' : (scenario?.label ?? '')

  function chooseClass(id: string) {
    setClassId(id)
    setSituationId('')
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
    <div className="ns">
      <div className="pagina-testa">
        <div>
          <h1>Nuova sessione VR</h1>
          <p>Scegli chi entra nel visore e lo scenario. Poi ricevi il codice di 6 cifre.</p>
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
          <Passo titolo="1 · Chi entra nel visore">
            <div className="ns-filtri">
              <div className="campo">
                <label htmlFor="ns-classe">Classe</label>
                <select id="ns-classe" className="select" value={classId} onChange={(e) => chooseClass(e.target.value)}>
                  <option value="">Tutte le classi</option>
                  {classes.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="campo ns-cerca">
                <label htmlFor="ns-cerca">Cerca</label>
                <input
                  id="ns-cerca"
                  className="input"
                  type="search"
                  placeholder={withNames ? 'Nome, cognome o codice' : 'Codice, es. MR-004'}
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              </div>
              <span className="ns-conteggio">
                {shown.length === pool.length ? membersLabel(pool.length) : `${shown.length} di ${pool.length}`}
              </span>
            </div>

            {pool.length === 0 ? (
              <p className="aiuto">
                {cls ? 'Nessuno studente in questa classe: ' : 'Nessuno studente registrato: '}
                <Link className="link" to={cls ? `/classi/${cls.id}/persone` : '/studenti'}>
                  {cls ? 'iscrivili dalla classe' : 'registra uno studente'}
                </Link>
                .
              </p>
            ) : (
              <div className={`ns-tabella${guest ? ' ns-spenta' : ''}`}>
                <table>
                  <thead>
                    <tr>
                      <th scope="col" className="ns-col-scelta">
                        <span className="sr-only">Scelta</span>
                      </th>
                      <th scope="col" className="ns-col-codice">
                        Codice
                      </th>
                      {withNames && <th scope="col">Nome e cognome</th>}
                      <th scope="col" className="ns-col-classe">
                        Classe
                      </th>
                      <th scope="col" className="ns-col-data">
                        Ultima sessione
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {shown.map((s) => {
                      const on = !guest && studentId === s.id
                      const last = lastSession.get(s.id)
                      const inClasses = classesOf(s.id)
                      return (
                        <tr key={s.id} className={on ? 'scelta-attiva' : undefined} onClick={() => chooseStudent(s.id)}>
                          <td className="ns-col-scelta">
                            <input
                              type="radio"
                              name="studente"
                              value={s.id}
                              checked={on}
                              onChange={() => chooseStudent(s.id)}
                              aria-label={s.name ? `${s.code}, ${s.name}` : s.code}
                            />
                          </td>
                          <td className="ns-col-codice codice">{s.code}</td>
                          {withNames && <td>{s.name ?? <span className="muted">—</span>}</td>}
                          <td className={inClasses ? 'ns-col-classe' : 'ns-col-classe muted'}>{inClasses || 'Nessuna'}</td>
                          <td className="ns-col-data">{last ? formatDayMonth(last) : <span className="muted">—</span>}</td>
                        </tr>
                      )
                    })}
                    {shown.length === 0 && (
                      <tr>
                        <td colSpan={withNames ? 5 : 4} className="ns-vuoto">
                          Nessuno studente corrisponde a “{search.trim()}”.
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            )}

            <div className="ns-ospite">
              {guest ? (
                <p className="ns-nota">
                  <strong>Entra un ospite senza account.</strong> Va bene per una demo: segui la prova dal vivo, ma non
                  entra in nessuna classe, nei risultati o nei dati xAPI.{' '}
                  <button type="button" className="ns-link" onClick={() => setGuest(false)}>
                    Scegli uno studente
                  </button>
                </p>
              ) : (
                <button type="button" className="ns-link" onClick={() => setGuest(true)}>
                  Oppure avvia come ospite
                </button>
              )}
            </div>
          </Passo>

          <Passo
            titolo="2 · Scenario"
            sotto="Il punto esatto e i dettagli cambiano a ogni tentativo."
            dopo={scenario && <span className="ns-scenario" title="Ambiente">{scenario.label}</span>}
          >
            {!cls && scenarios.length > 1 && (
              <div className="campo ns-campo-scenario">
                <label htmlFor="ns-scenario">Ambiente</label>
                <select
                  id="ns-scenario"
                  className="select"
                  value={effectiveScenario}
                  onChange={(e) => {
                    setScenarioId(e.target.value)
                    setSituationId('')
                  }}
                >
                  <option value="">Scegli un ambiente</option>
                  {scenarios.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.label}
                    </option>
                  ))}
                </select>
              </div>
            )}
            {situations.length > 0 && (
              <div className="ns-situazioni" role="radiogroup" aria-label="Scenario">
                {situations.length > 1 && (
                  <Carta checked={!chosenSituation} onChange={() => setSituationId('')}>
                    <span className="ns-icona tono-lavanda" aria-hidden="true">
                      <Icona name="dado" size={18} />
                    </span>
                    <span className="ns-testo">
                      <span className="ns-titolo">Casuale</span>
                      <span className="ns-sotto">
                        Uno dei {situations.length === 2 ? 'due' : situations.length}, lo scopri dopo aver creato la
                        sessione.
                      </span>
                    </span>
                  </Carta>
                )}
                {situations.map((s) => {
                  const icon = situationIcon(s.id)
                  return (
                    <Carta key={s.id} checked={s.id === chosenSituation?.id} onChange={() => setSituationId(s.id)}>
                      <span className={`ns-icona ${ICON_TONES[icon]}`} aria-hidden="true">
                        <Icona name={icon} size={18} />
                      </span>
                      <span className="ns-testo">
                        <span className="ns-titolo">{s.label}</span>
                        {s.description && <span className="ns-sotto">{s.description}</span>}
                      </span>
                    </Carta>
                  )
                })}
              </div>
            )}
            {course && situations.length < (scenario?.situations.length ?? 0) && (
              <p className="ns-sottotitolo">Solo gli scenari previsti dal corso {course.title}.</p>
            )}
          </Passo>

          <div className="ns-barra">
            <p className="ns-barra-testo" role="status">
              {error ? (
                <span className="ns-errore">{error}</span>
              ) : missing ? (
                <span className="muted">{missing}</span>
              ) : (
                <>
                  <strong>{guest ? 'Ospite' : student?.code}</strong>
                  <span className="muted"> · {situationLabel}</span>
                </>
              )}
            </p>
            <button className="btn btn-primario" type="submit" disabled={sending || Boolean(missing)}>
              {sending ? 'Creazione…' : 'Genera il codice'}
            </button>
          </div>
        </form>
      )}
    </div>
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

function Passo({ titolo, sotto, dopo, children }: { titolo: string; sotto?: string; dopo?: ReactNode; children: ReactNode }) {
  return (
    <section className="carta ns-passo">
      <div className="ns-passo-testa">
        <div>
          <h2 className="ns-passo-titolo">{titolo}</h2>
          {sotto && <p className="ns-sottotitolo">{sotto}</p>}
        </div>
        {dopo}
      </div>
      {children}
    </section>
  )
}

/** Carta di una situazione: un radio vero, nascosto, dentro un'etichetta cliccabile. */
function Carta({ checked, onChange, children }: { checked: boolean; onChange: () => void; children: ReactNode }) {
  return (
    <label className={`ns-scelta${checked ? ' scelta-attiva' : ''}`}>
      <input className="sr-only" type="radio" name="situazione" checked={checked} onChange={onChange} />
      {children}
    </label>
  )
}
