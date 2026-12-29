// Creazione di una sessione VR (RF-11), sul modello dato da Francesco (PDF del 18/12), con
// l'aspetto nuovo di anteprime/definitive/nuova-sessione.html (la struttura non cambia):
// 1. Chi entra: menu della classe (RF-31) e ricerca sulla stessa riga, poi la tabella degli
//    studenti (codice, nome se c'è, classe, ultima sessione) che scorre in verticale nel riquadro;
//    sotto, il link per un ospite senza account (RF-38).
// 2. Situazione (RF-37): carte in una riga, "Casuale" già scelta; con una classe solo quelle del
//    suo corso (RF-39). "Casuale" la estrae il database alla creazione.
// 3. Come gioca (RF-49): con la guida o da solo. La guida è già scelta per chi non ha mai fatto una
//    prova; una scelta fatta a mano non cambia più da sola.
// In basso una barra fissa riassume la scelta e crea la sessione; il pulsante è spento finché non
// è stato scelto chi entra. Dopo la creazione la pagina della sessione genera il codice di 6 cifre.
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { tutteLeRighe } from '../../lib/righe'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import { loadCourses } from '../../lib/coursesData'
import { courseSituationIds, type CourseModel } from '../../lib/courses'
import type { ClassItem } from '../../lib/classes'
import { allowedSituations, classeDellaSessione, situationsOf, type SituationOption } from '../../lib/sessions'
import { relDay } from '../../lib/quando'
import { nomeCompleto } from '../../lib/nomi'
import { matchesWords, plural } from '../../lib/cerca'
import { guidaConsigliata } from '../../lib/guida'
import { situationLook } from '../../lib/tinte'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'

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
  // Chi ha già iniziato almeno una prova nel visore.
  const [provati, setProvati] = useState<Set<string>>(new Set())
  // null = nessuna scelta a mano: vale quella consigliata.
  const [guida, setGuida] = useState<boolean | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const [now] = useState(() => new Date())
  const menuClasse = useRef<HTMLSelectElement>(null)

  // Solo i propri studenti e le classi di cui si è il formatore principale: nelle classi di un
  // collega le sessioni le avvia lui (RF-46, RF-22).
  const me = auth.status === 'signed_in' ? auth.session.user.id : ''
  useEffect(() => {
    if (!me) return
    let current = true
    void Promise.all([
      supabase.from('profiles').select('id, participant_code, first_name, last_name').eq('role', 'participant').eq('trainer_id', me).order('participant_code'),
      supabase.from('scenarios_latest').select('scenario_id, name, catalog').order('name'),
      loadClasses(),
      loadCourses(),
      tutteLeRighe((da, fino) =>
        supabase
          .from('sessions')
          .select('participant_id, created_at, attempts(id)')
          .not('participant_id', 'is', null)
          .order('created_at', { ascending: false })
          .order('id')
          .range(da, fino),
      ),
    ]).then(([st, sc, cl, co, se]) => {
      if (!current) return
      setClasses(cl.classes.filter((c) => !c.archived_at && c.trainer_id === me))
      setCourses(co.courses)
      const last = new Map<string, string>()
      for (const r of se.data) if (r.participant_id && !last.has(r.participant_id)) last.set(r.participant_id, r.created_at)
      setLastSession(last)
      setProvati(new Set(se.data.flatMap((r) => (r.participant_id && r.attempts.length > 0 ? [r.participant_id] : []))))
      setStudents((st.data ?? []).map((s) => ({ id: s.id, code: s.participant_code ?? s.id, name: nomeCompleto({ firstName: s.first_name, lastName: s.last_name }) })))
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
  }, [me])

  if (auth.status !== 'signed_in') return null

  // Classe scelta nel filtro: decide chi si vede nella tabella.
  const filtro = classes.find((c) => c.id === classId)
  // Classe della sessione: anche con "Tutte le classi" la prova entra nei risultati della classe
  // dello studente (RF-31). Se è in più classi la sceglie il formatore dal menu.
  const { cls, scegli } = classeDellaSessione(classes, classId, guest ? '' : studentId)
  const course = cls?.course_id ? courses.find((c) => c.courseId === cls.course_id) : undefined
  const effectiveScenario = cls ? cls.scenario_id : scenarioId
  const scenario = scenarios?.find((s) => s.id === effectiveScenario)
  const situations = allowedSituations(scenario?.situations ?? [], courseSituationIds(course, effectiveScenario))
  // Con una sola situazione non c'è niente da estrarre: è già quella.
  const chosenSituation = situations.length === 1 ? situations[0] : situations.find((s) => s.id === situationId)

  // Con una classe solo i suoi iscritti; la ricerca guarda codice e nome.
  const pool = filtro && students ? students.filter((s) => filtro.memberIds.includes(s.id)) : (students ?? [])
  // Prima chi non ha mai fatto una sessione, poi per nome (o codice).
  const sorted = [...pool].sort(
    (a, b) =>
      Number(lastSession.has(a.id)) - Number(lastSession.has(b.id)) ||
      (a.name ?? a.code).localeCompare(b.name ?? b.code, 'it'),
  )
  const shown = sorted.filter((s) => matchesWords(`${s.name ?? ''} ${s.code}`, search))
  // La colonna del nome compare solo se qualcuno ce l'ha.
  const withNames = pool.some((s) => s.name)
  const classesOf = (id: string) =>
    classes
      .filter((c) => c.memberIds.includes(id))
      .map((c) => c.name)
      .join(', ')
  const student = students?.find((s) => s.id === studentId)

  const conGuida = guida ?? guidaConsigliata({ guest, studentId: student ? studentId : '' }, provati)

  // Cosa manca per creare la sessione (null = si può creare).
  const missing = !guest && !student ? 'Scegli chi entra nel visore' : scegli ? 'Scegli la classe' : !effectiveScenario ? 'Scegli l\'ambiente' : null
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
        guided: conGuida === true,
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
    <div className="f-dentro f-ns">
      <div className="f-box">
        <div className="f-capo">
          <div>
            <h1 className="f-h1">Nuova sessione VR</h1>
            <p>Scegli chi entra nel visore e lo scenario. Poi ricevi il codice di 6 cifre.</p>
          </div>
        </div>

        {loading ? (
          <p className="f-gr" style={{ marginTop: 32 }}>
            Caricamento…
          </p>
        ) : scenarios.length === 0 ? (
          <div className="f-vuoto">
            <strong>Nessuno scenario pubblicato</strong>
            L’amministratore deve pubblicare il catalogo dello scenario prima delle sessioni.
          </div>
        ) : (
          <form onSubmit={(e) => void onSubmit(e)} noValidate>
            <section className="f-passo">
              <div className="f-passo-t">
                <h2>1 · Chi entra nel visore</h2>
              </div>
              <div className="f-filtri" role="search">
                <label>
                  Classe
                  <select ref={menuClasse} className="f-campo" value={classId} onChange={(e) => chooseClass(e.target.value)}>
                    <option value="">Tutte le classi</option>
                    {classes.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.name}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Cerca
                  <input
                    className="f-campo"
                    type="search"
                    placeholder={withNames ? 'Nome, cognome o codice' : 'Codice, es. MR-004'}
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                    onKeyDown={(e) => {
                      // Invio nella ricerca: se resta una persona sola la sceglie.
                      if (e.key !== 'Enter') return
                      e.preventDefault()
                      if (shown.length === 1) chooseStudent(shown[0].id)
                    }}
                  />
                </label>
                <span className="f-conta" role="status">
                  {shown.length === pool.length ? plural(pool.length, 'studente', 'studenti') : `${shown.length} di ${pool.length}`}
                </span>
              </div>

              {pool.length === 0 ? (
                <p className="f-gr">
                  {filtro ? 'Nessuno studente in questa classe: ' : 'Nessuno studente registrato: '}
                  <Link className="f-link" to={filtro ? `/classi/${filtro.id}/partecipanti` : '/studenti'}>
                    {filtro ? 'iscrivili dalla classe' : 'registra uno studente'}
                  </Link>
                  .
                </p>
              ) : (
                <div className="f-tabw">
                  <div className={`f-tab${guest ? ' f-off' : ''}`} tabIndex={0} role="region" aria-label="Studenti">
                    <table>
                      <thead>
                        <tr>
                          <th className="f-r" aria-label="Scelta" />
                          <th className="f-c">{withNames ? 'Nome e cognome' : 'Codice'}</th>
                          {withNames && <th className="f-p">Codice</th>}
                          <th className="f-k">Classe</th>
                          <th className="f-u">Ultima sessione</th>
                        </tr>
                      </thead>
                      <tbody>
                        {shown.map((s) => {
                          const on = !guest && studentId === s.id
                          const last = lastSession.get(s.id)
                          const inClasses = classesOf(s.id)
                          return (
                            <tr key={s.id} className={on ? 'f-riga-s f-si' : 'f-riga-s'} onClick={() => chooseStudent(s.id)}>
                              <td className="f-r">
                                <input
                                  type="radio"
                                  name="studente"
                                  value={s.id}
                                  checked={on}
                                  onChange={() => chooseStudent(s.id)}
                                  aria-label={s.name ? `${s.name}, ${s.code}` : s.code}
                                />
                              </td>
                              <td className="f-c">{withNames ? (s.name ?? s.code) : s.code}</td>
                              {withNames && <td className="f-p">{s.code}</td>}
                              <td className={inClasses ? 'f-k' : 'f-k f-gr'}>{inClasses || 'Nessuna'}</td>
                              <td className={last ? 'f-u' : 'f-u f-gr'}>{last ? cap(relDay(last, now)) : 'Mai'}</td>
                            </tr>
                          )
                        })}
                        {shown.length === 0 && (
                          <tr>
                            <td colSpan={withNames ? 5 : 4} className="f-zero">
                              Nessuno studente corrisponde a “{search.trim()}”.
                            </td>
                          </tr>
                        )}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}

              <div className="f-osp">
                {guest ? (
                  <p>
                    <strong>Entra un ospite senza account.</strong> Va bene per una demo: segui la prova dal vivo, ma non entra
                    in nessuna classe né nei risultati.{' '}
                    <button type="button" onClick={() => setGuest(false)}>
                      Scegli uno studente
                    </button>
                  </p>
                ) : (
                  <button type="button" onClick={() => setGuest(true)}>
                    Oppure avvia come ospite
                  </button>
                )}
              </div>
            </section>

            <section className="f-passo">
              <div className="f-passo-t">
                <div>
                  <h2>2 · Scenario</h2>
                  <p>Il punto esatto e i dettagli cambiano a ogni tentativo.</p>
                </div>
                {scenario && <span>{scenario.label}</span>}
              </div>
              {!cls && scenarios.length > 1 && (
                <div className="f-filtri">
                  <label>
                    Ambiente
                    <select
                      className="f-campo"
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
                  </label>
                </div>
              )}
              {situations.length > 0 ? (
                <div className="f-scen" role="radiogroup" aria-label="Scenario">
                  {situations.length > 1 && (
                    <Carta id={null} checked={!chosenSituation} onChange={() => setSituationId('')} title="Casuale">
                      Uno dei {situations.length === 2 ? 'due' : situations.length}, lo scopri dopo aver creato la sessione.
                    </Carta>
                  )}
                  {situations.map((s) => (
                    <Carta key={s.id} id={s.id} checked={s.id === chosenSituation?.id} onChange={() => setSituationId(s.id)} title={s.label}>
                      {s.description}
                    </Carta>
                  ))}
                </div>
              ) : (
                scenario && (
                  <div className="f-scen">
                    <Carta id="" checked onChange={() => undefined} title={scenario.label}>
                      Il visore sceglie i dettagli a ogni tentativo.
                    </Carta>
                  </div>
                )
              )}
              {course && situations.length < (scenario?.situations.length ?? 0) && (
                <p className="f-corso">Solo gli scenari previsti dal corso {course.title}.</p>
              )}
            </section>

            <section className="f-passo">
              <div className="f-passo-t">
                <div>
                  <h2>3 · Come gioca</h2>
                  <p>Per chi non ha mai fatto una prova la guida è già scelta.</p>
                </div>
              </div>
              <div className="f-gio" role="radiogroup" aria-label="Come gioca">
                <label>
                  <input type="radio" name="guida" checked={conGuida === true} onChange={() => setGuida(true)} />
                  <span>
                    <strong>Con la guida</strong>
                    Un cartello alla volta dice cosa fare e perché. È un allenamento: non ha esito e non conta nei risultati.
                  </span>
                </label>
                <label>
                  <input type="radio" name="guida" checked={conGuida === false} onChange={() => setGuida(false)} />
                  <span>
                    <strong>Da solo</strong>
                    Nessun aiuto durante la prova. Alla fine c’è l’esito, che conta nei risultati.
                  </span>
                </label>
              </div>
            </section>

            <div className="f-fondo">
              <p role="status">
                {error ? (
                  <span className="f-errp">{error}</span>
                ) : scegli && student ? (
                  <>
                    <strong>{student.name ?? student.code}</strong>
                    <span className="f-gr"> è in più classi. </span>
                    <button className="f-txt" type="button" onClick={() => menuClasse.current?.focus()}>
                      Scegli quale nel menu Classe
                    </button>
                  </>
                ) : missing ? (
                  <span className="f-gr">{missing}</span>
                ) : (
                  <>
                    <strong>{guest ? 'Ospite' : (student?.name ?? student?.code)}</strong>
                    {cls && !guest && <span className="f-gr">, {cls.name}</span>}
                    <span className="f-gr">, {situationLabel.charAt(0).toLowerCase() + situationLabel.slice(1)}{conGuida ? ', con la guida' : ''}</span>
                  </>
                )}
              </p>
              <button className="f-btn" type="submit" disabled={sending || Boolean(missing)}>
                {sending ? 'Creazione…' : 'Genera il codice'}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  )
}

const cap = (s: string) => s.charAt(0).toUpperCase() + s.slice(1)

function randomOf(list: SituationOption[]): string | null {
  return list.length > 0 ? list[Math.floor(Math.random() * list.length)].id : null
}

/** Una carta dello scenario: copertina con il disegno, spunta quando è scelta. id null = "Casuale". */
function Carta({
  id,
  checked,
  onChange,
  title,
  children,
}: {
  id: string | null
  checked: boolean
  onChange: () => void
  title: string
  children?: ReactNode
}) {
  return (
    <label className="f-sc">
      <input type="radio" name="scenario" checked={checked} onChange={onChange} />
      <Copertina aspetto={situationLook(id)}>
        <span className="f-spunta" aria-hidden="true">
          <FIcona name="spunta" />
        </span>
      </Copertina>
      <strong>{title}</strong>
      {children && <span>{children}</span>}
    </label>
  )
}
