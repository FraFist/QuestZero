// Pagina di una classe del formatore (RF-31), sul modello di anteprime/definitive/classe.html:
// banner con la tinta della classe, quattro schede (Bacheca, Lezioni, Partecipanti, Risultati) e le
// azioni della classe. Il formatore principale fa tutto; un collega
// aggiunto alla classe gestisce incontri, annunci e risultati (RF-46, RLS, RF-22); l'amministratore usa
// ancora la pagina di prima. Niente avanzamento nelle lezioni (punto 8): il quiz d'ingresso resta.
// Una classe archiviata si elimina dai tre puntini, con una conferma (punto 2). Il pennello sul
// banner cambia colore e disegno (punto 4). Annunci e foto arrivano nei passi successivi: fino ad
// allora i loro pulsanti non ci sono.
import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { tutteLeRighe } from '../../lib/righe'
import { useAuth } from '../../lib/auth-context'
import { addMember, addTrainer, deleteClass, loadBrowserBuild, loadTrainerCandidates, removeMember, removeTrainer, saveClassLook, setArchived, setBrowserTraining } from '../../lib/classesData'
import { loadScenarioNames } from '../../lib/sessions'
import { loadMaterials } from '../../lib/studyData'
import { PHASE_LABELS, PHASE_ORDER, type StudyMaterial } from '../../lib/study'
import { leggiIncontri, leggiQuiz, loadCourses } from '../../lib/coursesData'
import {
  materialForCourse,
  meetingKindLabel,
  splitMeetings,
  weakTopics,
  type CourseModel,
  type EntryQuizRow,
  type Meeting,
} from '../../lib/courses'
import type { AttemptError, AttemptOverview } from '../../lib/results'
import { trainerFeed } from '../../lib/bacheca'
import { isLive } from '../../lib/elencoSessioni'
import { fraseRisultati, risultatiClasse } from '../../lib/paginaClasse'
import { buildReport, frasePeriodo, istantiDel } from '../../lib/reportFormatore'
import { daSolo } from '../../lib/guida'
import { attemptsCsv, downloadText } from '../../lib/csv'
import { buildGroupSummary } from '../../lib/riepilogo'
import { matchesWords, plural } from '../../lib/cerca'
import { confrontaPersone, etichetta, nomeCompleto, personaDa, testoRicerca, type Persona } from '../../lib/nomi'
import { clock, dayKey, longDate, whenAt } from '../../lib/quando'
import { DISEGNI, lookOf, TINTE, tintVars, type Aspetto } from '../../lib/tinte'
import { SceltaAspetto, SceltaImmagine } from '../../components/formatore/SceltaAspetto'
import { checkImageFile, clampPosition, COVER_MAX_MB } from '../../lib/immagini'
import { removeImage, resizeImage, setClassCover, setCoverPosition, uploadImage, useSignedUrls } from '../../lib/immaginiData'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'
import { Menu } from '../../components/formatore/Menu'
import { useAvviso } from '../../components/formatore/avviso-context'
import { Annunci, DataTile } from '../../components/formatore/Annunci'
import { loadPosts } from '../../lib/annunciData'
import { loadClassPeople, loadErrori } from '../../lib/studentData'
import { persone, type Persona as PersonaClasse } from '../../lib/partecipanti'
import { NuovoStudente } from '../../components/formatore/NuovoStudente'
import { ProfiloPersona, RigaPersona } from '../../components/formatore/Persone'
import type { Annuncio } from '../../lib/annunci'

const SCHEDE = [
  { id: '', label: 'Bacheca' },
  { id: 'lezioni', label: 'Lezioni' },
  { id: 'partecipanti', label: 'Partecipanti' },
  { id: 'risultati', label: 'Risultati' },
] as const
type Scheda = (typeof SCHEDE)[number]['id']

interface Iscritto extends Persona {
  id: string
  addedAt: string
}

interface Dati {
  cls: {
    id: string
    name: string
    scenario_id: string
    course_id: string | null
    trainer_id: string
    archived_at: string | null
    browser_training: boolean
    created_at: string
    cover_tint: number
    cover_drawing: number
    cover_image: string | null
    cover_position: number
  }
  scenarioName: string
  members: Iscritto[]
  /** Formatori della classe, il principale per primo (RF-46); null se non caricati. */
  trainers: PersonaClasse[] | null
  /** Studenti del formatore non ancora iscritti. */
  others: (Persona & { id: string })[]
  course: CourseModel | null
  material: StudyMaterial | null
  /** Indirizzo della versione browser dello scenario (RF-47); null se non c'è ancora. */
  browserUrl: string | null
  meetings: Meeting[]
  /** Incontri o quiz d'ingresso non arrivati: non è come non averne. */
  meetingsError: boolean
  quizError: boolean
  /** Annunci della bacheca (RF-42). */
  posts: Annuncio[] | null
  entryQuiz: EntryQuizRow[]
  attempts: AttemptOverview[]
  errors: AttemptError[]
  /** Prove o errori non arrivati tutti: i risultati non sono affidabili. */
  incompleti: boolean
  sessions: { id: string; status: string; createdAt: string; startedAt: string | null; lastActivityAt: string; participantId: string | null; participantCode: string }[]
}

export function Classe() {
  const { id = '', scheda = '' } = useParams()
  const auth = useAuth()
  const me = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [dati, setDati] = useState<Dati | null | undefined>(undefined)
  // La classe non è arrivata per un problema di rete: diverso da "non esiste".
  const [nonCaricata, setNonCaricata] = useState(false)
  const [version, setVersion] = useState(0)
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  useEffect(() => {
    let current = true
    void (async () => {
      const cls = await supabase
        .from('classes')
        .select('id, name, scenario_id, course_id, trainer_id, archived_at, browser_training, created_at, cover_tint, cover_drawing, cover_image, cover_position, class_members(participant_id, added_at)')
        .eq('id', id)
        .maybeSingle()
      if (!cls.data) {
        if (current) {
          setNonCaricata(Boolean(cls.error))
          setDati(null)
        }
        return
      }
      const memberIds = (cls.data.class_members ?? []).map((m) => m.participant_id)
      const addedAt = new Map((cls.data.class_members ?? []).map((m) => [m.participant_id, m.added_at]))
      const [students, names, materials, attempts, sessions, courses, meetings, quiz, posts, people, browserUrl] = await Promise.all([
        tutteLeRighe((da, fino) =>
          supabase.from('profiles').select('id, participant_code, first_name, last_name, trainer_id').eq('role', 'participant').order('id').range(da, fino),
        ),
        loadScenarioNames(),
        loadMaterials(),
        tutteLeRighe((da, fino) =>
          supabase.from('attempt_overview').select('*').eq('class_id', id).order('started_at').order('attempt_id').range(da, fino),
        ),
        tutteLeRighe((da, fino) =>
          supabase
            .from('sessions')
            .select(
              'id, status, created_at, started_at, last_activity_at, participant_id, participant:profiles!sessions_participant_id_fkey(participant_code, first_name, last_name)',
            )
            .eq('class_id', id)
            .order('created_at', { ascending: false })
            .order('id')
            .range(da, fino),
        ),
        loadCourses(),
        leggiIncontri([id]),
        leggiQuiz(memberIds),
        loadPosts(id),
        loadClassPeople(id),
        loadBrowserBuild(cls.data.scenario_id),
      ])
      const errors = await loadErrori(attempts.data.map((a) => a.attempt_id))
      if (!current) return
      const { class_members: _m, ...plain } = cls.data
      const course = courses.courses.find((c) => c.courseId === plain.course_id) ?? null
      const material = materials.materials.find((m) => m.scenarioId === plain.scenario_id) ?? null
      const all = students.data
        .map((s) => ({ id: s.id, ...personaDa(s), trainerId: s.trainer_id }))
        .sort(confrontaPersone)
      setDati({
        cls: plain,
        scenarioName: names.get(plain.scenario_id) ?? plain.scenario_id,
        members: all
          .filter((s) => memberIds.includes(s.id))
          .map((s) => ({ id: s.id, code: s.code, firstName: s.firstName, lastName: s.lastName, addedAt: addedAt.get(s.id) ?? plain.created_at })),
        // Si iscrivono solo gli studenti del formatore della classe (controllo anche nel database).
        others: all
          .filter((s) => !memberIds.includes(s.id) && s.trainerId === plain.trainer_id)
          .map((s) => ({ id: s.id, code: s.code, firstName: s.firstName, lastName: s.lastName })),
        trainers: people ? persone(people).filter((p) => p.kind === 'trainer') : null,
        course,
        material: material ? materialForCourse(material, course) : null,
        browserUrl,
        meetings: meetings.data,
        meetingsError: meetings.error,
        quizError: quiz.error,
        posts,
        entryQuiz: course ? quiz.data.filter((q) => q.course_id === course.courseId) : [],
        attempts: attempts.data,
        errors: errors.data,
        incompleti: attempts.error || errors.error,
        sessions: sessions.data.map((s) => ({
          id: s.id,
          status: s.status,
          createdAt: s.created_at,
          startedAt: s.started_at,
          lastActivityAt: s.last_activity_at,
          participantId: s.participant_id,
          participantCode: s.participant ? etichetta(personaDa(s.participant)) : 'Ospite',
        })),
      })
    })()
    return () => {
      current = false
    }
  }, [id, version])

  if (scheda === 'persone' || scheda === 'studenti') return <Navigate to={`/classi/${id}/partecipanti`} replace />
  if (!SCHEDE.some((s) => s.id === scheda)) return <Navigate to={`/classi/${id}`} replace />
  if (dati === undefined) {
    return (
      <div className="f-dentro">
        <p className="f-gr">Caricamento…</p>
      </div>
    )
  }
  if (dati === null) {
    return (
      <div className="f-dentro">
        <div className="f-nul">
          <strong>{nonCaricata ? 'Classe non caricata' : 'Classe non trovata'}</strong>
          <p>{nonCaricata ? 'Controlla la connessione e ricarica la pagina.' : 'Non esiste, oppure è una classe di un altro formatore.'}</p>
          <Link className="f-btn f-due" to="/" style={{ marginTop: 16 }}>
            Torna alle classi
          </Link>
        </div>
      </div>
    )
  }
  return <Pagina dati={dati} scheda={scheda as Scheda} canEdit={dati.cls.trainer_id === me} me={me} reload={reload} />
}

/** canEdit = formatore principale. Un collega (RF-46) scrive nella bacheca ma non cambia la classe. */
function Pagina({ dati, scheda, canEdit, me, reload }: { dati: Dati; scheda: Scheda; canEdit: boolean; me: string; reload: () => void }) {
  const { cls } = dati
  const avviso = useAvviso()
  const navigate = useNavigate()
  // Aspetto mostrato: cambia subito al clic sul pennello, poi si salva (punto 4).
  const [look, setLook] = useState<Aspetto>(() => lookOf(cls))
  const [pen, setPen] = useState(false)
  // Immagine propria del banner (punto 5): percorso e posizione salvati, link firmato per vederla.
  const [cover, setCover] = useState({ path: cls.cover_image, pos: cls.cover_position })
  const [coverBusy, setCoverBusy] = useState(false)
  const [coverError, setCoverError] = useState<string | null>(null)
  const coverUrl = useSignedUrls('copertine', [cover.path]).get(cover.path ?? '')
  const posTimer = useRef<number | undefined>(undefined)
  // Con l'immagine i pulsanti tornano blu (DESIGN.md, Tinte delle classi).
  const tinta = TINTE[cover.path ? 0 : look.tinta]
  const archived = Boolean(cls.archived_at)
  const attiva = canEdit && !archived
  const [conferma, setConferma] = useState(false)
  const [elimina, setElimina] = useState(false)
  const [eliminando, setEliminando] = useState(false)
  const [errore, setErrore] = useState<string | null>(null)

  async function onCoverFile(file: File) {
    const bad = checkImageFile(file, COVER_MAX_MB)
    setCoverError(bad)
    if (bad) return
    setCoverBusy(true)
    let path: string | null = null
    try {
      path = await uploadImage('copertine', cls.id, await resizeImage(file, 1600))
    } catch {
      path = null
    }
    const ok = path !== null && (await setClassCover(cls.id, path, 50))
    setCoverBusy(false)
    if (!ok) {
      await removeImage('copertine', path)
      setCoverError('Immagine non caricata. Riprova tra poco.')
      return
    }
    await removeImage('copertine', cover.path)
    setCover({ path, pos: 50 })
  }

  async function removeCover() {
    const old = cover.path
    if (!old) return true
    setCoverBusy(true)
    const ok = await setClassCover(cls.id, null, 50)
    setCoverBusy(false)
    if (!ok) {
      setCoverError('Immagine non tolta. Riprova tra poco.')
      return false
    }
    await removeImage('copertine', old)
    setCover({ path: null, pos: 50 })
    return true
  }

  function moveCover(n: number) {
    const pos = clampPosition(n)
    setCover((c) => ({ ...c, pos }))
    window.clearTimeout(posTimer.current)
    posTimer.current = window.setTimeout(() => void setCoverPosition(cls.id, pos), 400)
  }

  async function changeLook(next: Aspetto) {
    // Scegliere colore o disegno toglie l'immagine, come nell'anteprima.
    if (cover.path && !(await removeCover())) return
    const before = look
    setLook(next)
    setErrore(null)
    if (!(await saveClassLook(cls.id, next))) {
      setLook(before)
      setErrore('Colore e disegno non salvati. Riprova tra poco.')
    }
  }

  useEffect(() => {
    if (!pen) return
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setPen(false)
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [pen])

  async function remove() {
    setEliminando(true)
    const ok = await deleteClass(cls.id)
    setEliminando(false)
    setElimina(false)
    if (!ok) {
      setErrore('Classe non eliminata. Riprova tra poco.')
      return
    }
    avviso('Classe eliminata.')
    navigate('/', { replace: true })
  }

  async function archive(value: boolean) {
    setErrore(null)
    if (await setArchived(cls.id, value)) {
      setConferma(false)
      avviso(value ? 'Classe archiviata.' : 'Classe riattivata.')
      reload()
    } else setErrore(value ? 'Classe non archiviata. Riprova tra poco.' : 'Classe non riattivata. Riprova tra poco.')
  }

  const style = {
    ...tintVars(look.tinta),
    '--tema': tinta.piena,
    '--su': tinta.testo,
    '--x': tinta.testo,
  } as CSSProperties

  return (
    <div className="f-dentro f-classe" style={style}>
      <Link className="f-torna" to="/">
        <FIcona name="indietro" size={18} />
        Classi
      </Link>
      <div className="f-testa-box">
        <div className={cover.path ? 'f-testa f-con-foto' : 'f-testa'}>
          {cover.path ? (
            <>
              {coverUrl && <img className="f-foto" alt="" src={coverUrl} style={{ objectPosition: `50% ${cover.pos}%` }} />}
              <div className="f-velo" />
            </>
          ) : (
            <svg viewBox="0 0 120 100" aria-hidden="true" focusable="false">
              <title>{DISEGNI[Number(look.disegno.slice(1))]}</title>
              <use href={`#${look.disegno}`} />
            </svg>
          )}
          <div className="f-nome">
            <h1>{cls.name}</h1>
            <p>{dati.course?.title ?? dati.scenarioName}</p>
          </div>
          {canEdit && (
            <button
              className="f-pen"
              type="button"
              aria-label="Modifica il banner"
              title="Modifica il banner"
              aria-expanded={pen}
              aria-controls="f-ban"
              onClick={() => setPen(!pen)}
            >
              <FIcona name="pennello" />
            </button>
          )}
        </div>
        {pen && (
          <div className="f-ban" id="f-ban">
            <SceltaAspetto aspetto={look} onChange={(a) => void changeLook(a)} conImmagine={Boolean(cover.path)} />
            <SceltaImmagine
              hasImage={Boolean(cover.path)}
              position={cover.pos}
              busy={coverBusy}
              error={coverError}
              onFile={(f) => void onCoverFile(f)}
              onPosition={moveCover}
              onRemove={() => void removeCover()}
            />
            <button className="f-btn" type="button" onClick={() => setPen(false)}>
              Fatto
            </button>
          </div>
        )}
      </div>

      <div className="f-sotto1">
        <nav className="f-schede" aria-label="Sezioni della classe">
          {SCHEDE.map((s) => (
            <Link key={s.id} to={s.id ? `/classi/${cls.id}/${s.id}` : `/classi/${cls.id}`} aria-current={s.id === scheda ? 'page' : undefined}>
              {s.label}
            </Link>
          ))}
        </nav>
        {canEdit && (
          <div className="f-az">
            {archived ? (
              <button className="f-btn" type="button" onClick={() => void archive(false)}>
                Riattiva classe
              </button>
            ) : (
              <button className="f-btn" type="button" onClick={() => navigate(`/sessioni/nuova?classe=${cls.id}`)}>
                <FIcona name="visore" />
                Avvia sessione VR
              </button>
            )}
            <Menu label="Altre azioni" className="f-grande">
              {archived ? (
                <button type="button" className="f-rosso" onClick={() => setElimina(true)}>
                  Elimina classe
                </button>
              ) : (
                <button type="button" onClick={() => setConferma(true)}>
                  Archivia classe
                </button>
              )}
            </Menu>
          </div>
        )}
      </div>
      {errore && (
        <p className="f-errp" role="alert">
          {errore}
        </p>
      )}
      {archived && (
        <p className="f-arcn">
          <FIcona name="archivio" />
          <span>
            Classe archiviata il {longDate(cls.archived_at!)}. Puoi ancora consultarla;{' '}
            {canEdit
              ? 'per avviare sessioni o aggiungere studenti, incontri e annunci, riattivala.'
              : 'per aggiungere incontri e annunci deve riattivarla il formatore principale.'}
          </span>
        </p>
      )}

      {scheda === '' && <Bacheca dati={dati} attiva={!archived} canEdit reload={reload} />}
      {scheda === 'lezioni' && <Lezioni dati={dati} consiglia={!archived} attiva={attiva} reload={reload} />}
      {scheda === 'partecipanti' && <Partecipanti dati={dati} canEdit={canEdit} attiva={attiva} me={me} reload={reload} />}
      {scheda === 'risultati' && <Risultati dati={dati} />}

      <Finestra open={elimina} onClose={() => setElimina(false)} labelledBy="f-eli-tit">
        <div className="f-form">
          <h2 id="f-eli-tit">Eliminare {cls.name}?</h2>
          <p className="f-gr">
            Spariscono la bacheca, gli incontri e l'elenco degli iscritti. Gli studenti e le loro sessioni restano. Non si può annullare.
          </p>
          <div className="f-pie">
            <button className="f-btn f-per" type="button" disabled={eliminando} onClick={() => void remove()}>
              {eliminando ? 'Eliminazione…' : 'Elimina la classe'}
            </button>
            <button className="f-btn f-due" type="button" onClick={() => setElimina(false)}>
              Annulla
            </button>
          </div>
        </div>
      </Finestra>
      <Finestra open={conferma} onClose={() => setConferma(false)} labelledBy="f-arc-tit">
        <div className="f-form">
          <h2 id="f-arc-tit">Archiviare la classe?</h2>
          <p className="f-gr">
            Si fa quando il corso è finito. La classe resta consultabile tra le classi archiviate, con studenti e risultati, e si può riattivare.
          </p>
          <div className="f-pie">
            <button className="f-btn" type="button" onClick={() => void archive(true)}>
              Archivia
            </button>
            <button className="f-btn f-due" type="button" onClick={() => setConferma(false)}>
              Annulla
            </button>
          </div>
        </div>
      </Finestra>
    </div>
  )
}

function Bacheca({ dati, attiva, canEdit, reload }: { dati: Dati; attiva: boolean; canEdit: boolean; reload: () => void }) {
  const { cls } = dati
  const navigate = useNavigate()
  const location = useLocation()
  // Lezione da consigliare, arrivata da "Consiglia in bacheca" nella scheda Lezioni.
  const [consiglia] = useState<string | null>(() => (location.state as { consiglia?: string } | null)?.consiglia ?? null)
  useEffect(() => {
    if (consiglia) navigate(location.pathname, { replace: true, state: null })
  }, [consiglia, navigate, location.pathname])
  const [now] = useState(() => new Date())
  const next = splitMeetings(dati.meetings, now).next
  const feed = useMemo(
    () =>
      trainerFeed({
        members: dati.members.map((m) => ({ participantId: m.id, code: etichetta(m), addedAt: m.addedAt })),
        sessions: dati.sessions.map((s) => ({ id: s.id, createdAt: s.createdAt, participantCode: s.participantCode })),
        // Nel testo delle attività lo studente si chiama per nome, se ce l'ha (punto 1).
        attempts: dati.attempts.map((a) => {
          const m = dati.members.find((x) => x.id === a.participant_id)
          return m ? { ...a, participant_code: etichetta(m) } : a
        }),
      }).slice(0, 30),
    [dati],
  )

  return (
    <div className="f-bac">
      <section>
        <h2>Prossimi incontri</h2>
        <ul className="f-inc">
          {dati.meetingsError ? (
            <li className="f-errp" role="alert">Incontri non caricati: controlla la connessione e ricarica la pagina.</li>
          ) : next.length === 0 ? (
            <li className="f-gr">Nessun incontro in programma.</li>
          ) : (
            next.slice(0, 5).map((m) => (
              <li key={m.id}>
                <DataTile iso={m.starts_at} />
                <div>
                  <strong>{meetingKindLabel(m.kind)}</strong>
                  <p>
                    {clock(m.starts_at)}, {m.place}
                  </p>
                  {m.note && <p className="f-nota">{m.note}</p>}
                </div>
              </li>
            ))
          )}
        </ul>
        {next.length > 5 && (
          <Link className="f-txt" to="/calendario">
            Tutti gli incontri nel Calendario
          </Link>
        )}
      </section>

      <section>
        <h2 className="f-nv">Annunci</h2>
        <Annunci
          classId={cls.id}
          posts={dati.posts}
          meetings={dati.meetings}
          lessons={(dati.material?.lessons ?? []).map((l) => ({ id: l.id, title: l.title }))}
          canWrite={attiva && canEdit}
          canDelete={canEdit}
          consiglia={consiglia}
          onChanged={reload}
        />
        <h2 className="f-att-tit">Attività degli studenti</h2>
        {feed.length === 0 ? (
          <p className="f-gr">Ancora niente: le iscrizioni, le sessioni e le simulazioni compariranno qui.</p>
        ) : (
          <ol className="f-att">
            {feed.map((f) => {
              const body = (
                <>
                  <span className={`f-pt f-pt-${f.tone}`} aria-hidden="true" />
                  <span className="f-att-t">
                    <span>{f.text}</span>
                    {f.detail && <small>{f.detail}</small>}
                  </span>
                  <time dateTime={f.at}>{whenAt(f.at, now)}</time>
                </>
              )
              return <li key={f.key}>{f.link ? <Link to={f.link}>{body}</Link> : <div>{body}</div>}</li>
            })}
          </ol>
        )}
      </section>
    </div>
  )
}

/** Chi c'è nella classe (RF-44, RF-46): formatori e studenti. Niente esiti, stanno in Risultati. */
function Partecipanti({ dati, canEdit, attiva, me, reload }: { dati: Dati; canEdit: boolean; attiva: boolean; me: string; reload: () => void }) {
  const { cls } = dati
  const avviso = useAvviso()
  const navigate = useNavigate()
  const [now] = useState(() => new Date())
  const [cerca, setCerca] = useState('')
  const [aggiungi, setAggiungi] = useState<'studente' | 'formatore' | null>(null)
  const [scelto, setScelto] = useState('')
  const [colleghi, setColleghi] = useState<{ id: string; name: string }[] | null | undefined>(undefined)
  const [nuovo, setNuovo] = useState(false)
  const [aperta, setAperta] = useState<PersonaClasse | null>(null)
  const [togli, setTogli] = useState<{ kind: 'studente' | 'formatore'; id: string; name: string } | null>(null)
  const [errore, setErrore] = useState<string | null>(null)
  const live = new Map(
    dati.sessions
      .filter((s) => s.participantId && isLive({ status: s.status, last_activity_at: s.lastActivityAt }, now.getTime()))
      .map((s) => [s.participantId, s.id]),
  )
  const shown = dati.members.filter((m) => matchesWords(testoRicerca(m), cerca))
  const trainers = dati.trainers ?? []
  const principale = trainers.find((t) => t.principale)?.name

  function apri(kind: 'studente' | 'formatore') {
    setErrore(null)
    setScelto('')
    setAggiungi((v) => (v === kind ? null : kind))
    if (kind === 'formatore') void loadTrainerCandidates(cls.id).then(setColleghi)
  }

  async function add() {
    if (!scelto || !aggiungi) return
    setErrore(null)
    const formatore = aggiungi === 'formatore'
    if (!(formatore ? await addTrainer(cls.id, scelto) : await addMember(cls.id, scelto))) {
      setErrore(`${formatore ? 'Formatore' : 'Studente'} non aggiunto. Riprova tra poco.`)
      return
    }
    const student = dati.others.find((s) => s.id === scelto)
    const who = formatore ? colleghi?.find((c) => c.id === scelto)?.name : student && etichetta(student)
    if (formatore) setAggiungi(null)
    setScelto('')
    avviso(`Nella classe ora c’è anche ${who ?? 'la persona scelta'}.`)
    reload()
  }

  async function remove() {
    if (!togli) return
    setErrore(null)
    const esco = togli.id === me
    const ok = togli.kind === 'formatore' ? await removeTrainer(cls.id, togli.id) : await removeMember(cls.id, togli.id)
    setTogli(null)
    if (!ok) {
      setErrore('Modifica non salvata. Riprova tra poco.')
      return
    }
    setAggiungi(null)
    avviso(esco ? `Non fai più parte di ${cls.name}.` : `${togli.name} non è più nella classe.`)
    if (esco) navigate('/', { replace: true })
    else reload()
  }

  const personaStudente = (m: Iscritto): PersonaClasse => ({
    kind: 'student',
    name: etichetta(m),
    senzaNome: !nomeCompleto(m),
    isMe: false,
    bio: null,
    contactEmail: null,
    ente: null,
    id: m.id,
    principale: false,
  })

  const scegli = (label: string, empty: string, options: { id: string; label: string }[], altro?: ReactNode) => (
    <div className="f-aggiungi">
      <select className="f-campo" aria-label={label} value={scelto} onChange={(e) => setScelto(e.target.value)}>
        <option value="">{empty}</option>
        {options.map((o) => (
          <option key={o.id} value={o.id}>
            {o.label}
          </option>
        ))}
      </select>
      <button className="f-btn" type="button" disabled={!scelto} onClick={() => void add()}>
        Aggiungi
      </button>
      {altro}
    </div>
  )
  const nuovoStudente = (
    <button className="f-btn f-due" type="button" onClick={() => setNuovo(true)}>
      Crea un nuovo studente
    </button>
  )

  return (
    <div className="f-gn">
      {errore && (
        <p className="f-errp" role="alert">
          {errore}
        </p>
      )}
      {!canEdit && (
        <p className="f-gr f-gn-pr">Solo {principale ? `${principale}, formatore principale,` : 'il formatore principale'} può aggiungere o togliere persone da questa classe.</p>
      )}
      <section className="f-gn-g" aria-labelledby="f-gn-fo">
        <div className="f-gn-h">
          <h2 id="f-gn-fo">
            Formatori<span>{trainers.length || ''}</span>
          </h2>
          {attiva && (
            <button className="f-btn f-due" type="button" aria-expanded={aggiungi === 'formatore'} onClick={() => apri('formatore')}>
              Aggiungi formatore
            </button>
          )}
        </div>
        {aggiungi === 'formatore' &&
          attiva &&
          (colleghi === undefined ? (
            <p className="f-gr f-gn-av">Caricamento…</p>
          ) : colleghi === null ? (
            <p className="f-gr f-gn-av">Elenco dei colleghi non caricato. Riprova tra poco.</p>
          ) : colleghi.length === 0 ? (
            <p className="f-gr f-gn-av">Nel tuo ente non ci sono altri formatori da aggiungere.</p>
          ) : (
            <>
              <p className="f-gr f-gn-av">Potrà gestire incontri e annunci e vedere i risultati di questa classe. Studenti, sessioni VR e archivio restano a te.</p>
              {scegli('Formatore da aggiungere', 'Scegli chi aggiungere', colleghi.map((c) => ({ id: c.id, label: c.name })))}
            </>
          ))}
        {dati.trainers === null ? (
          <p className="f-gr f-gn-av">Formatori non caricati. Ricarica la pagina.</p>
        ) : (
          <ul>
            {trainers.map((p, i) => (
              <RigaPersona key={p.id ?? i} p={p} sotto={p.principale && trainers.length > 1 ? 'Formatore principale' : undefined} onOpen={() => setAperta(p)}>
                {!p.principale && p.id && (canEdit || p.id === me) && (
                  <button
                    className="f-gn-x"
                    type="button"
                    aria-label={p.id === me ? 'Esci dalla classe' : `Togli ${p.name} dalla classe`}
                    onClick={() => setTogli({ kind: 'formatore', id: p.id!, name: p.name })}
                  >
                    {p.id === me ? 'Esci' : 'Togli'}
                  </button>
                )}
              </RigaPersona>
            ))}
          </ul>
        )}
      </section>

      <section className="f-gn-g" aria-labelledby="f-gn-st">
        <div className="f-gn-h">
          <h2 id="f-gn-st">
            Studenti<span>{dati.members.length}</span>
          </h2>
          <div className="f-gn-z">
            {dati.members.length > 8 && (
              <label className="f-cerca">
                <FIcona name="cerca" />
                <input type="search" value={cerca} placeholder="Nome, cognome o codice" aria-label="Cerca uno studente" onChange={(e) => setCerca(e.target.value)} />
              </label>
            )}
            {attiva && (
              <button className="f-btn f-due" type="button" aria-expanded={aggiungi === 'studente'} onClick={() => apri('studente')}>
                Aggiungi studente
              </button>
            )}
          </div>
        </div>
        {aggiungi === 'studente' &&
          attiva &&
          (dati.others.length === 0 ? (
            <div className="f-aggiungi">
              <p className="f-gr">{dati.members.length === 0 ? 'Non hai ancora studenti.' : 'Tutti i tuoi studenti sono già in questa classe.'}</p>
              {nuovoStudente}
            </div>
          ) : (
            scegli(
              'Studente da aggiungere',
              'Scegli uno studente',
              dati.others.map((s) => ({ id: s.id, label: nomeCompleto(s) ? `${nomeCompleto(s)}, ${s.code}` : s.code })),
              nuovoStudente,
            )
          ))}
        {dati.members.length === 0 ? (
          <div className="f-nul">
            <strong>Nessuno studente</strong>
            <p>{attiva ? 'Usa "Aggiungi studente". Uno studente può stare in più classi.' : 'Nessuno è iscritto a questa classe.'}</p>
          </div>
        ) : (
          <ul>
            {shown.map((m) => {
              const sessionId = live.get(m.id)
              return (
                <RigaPersona key={m.id} p={personaStudente(m)} sotto={nomeCompleto(m) ? m.code : undefined} onOpen={() => setAperta(personaStudente(m))}>
                  <Menu label={`Azioni per ${etichetta(m)}`}>
                    {sessionId ? (
                      <button type="button" onClick={() => navigate(`/sessioni/${sessionId}`)}>
                        Guarda dal vivo
                      </button>
                    ) : (
                      attiva && (
                        <button type="button" onClick={() => navigate(`/sessioni/nuova?classe=${cls.id}&studente=${m.id}`)}>
                          Avvia sessione VR
                        </button>
                      )
                    )}
                    <button type="button" onClick={() => navigate(`/studenti/${m.id}`)}>
                      Apri scheda
                    </button>
                  </Menu>
                  {canEdit && (
                    <button
                      className="f-gn-x"
                      type="button"
                      aria-label={`Togli ${etichetta(m)} dalla classe`}
                      onClick={() => setTogli({ kind: 'studente', id: m.id, name: etichetta(m) })}
                    >
                      Togli
                    </button>
                  )}
                </RigaPersona>
              )
            })}
            {shown.length === 0 && <li className="f-gn-no">Nessuno studente con questo nome o codice.</li>}
          </ul>
        )}
      </section>

      <ProfiloPersona p={aperta} onClose={() => setAperta(null)}>
        {aperta?.kind === 'student' && aperta.id && (
          <Link className="f-btn" to={`/studenti/${aperta.id}`}>
            Apri la scheda dello studente
          </Link>
        )}
      </ProfiloPersona>

      <Finestra open={nuovo} onClose={() => setNuovo(false)} labelledBy="f-nst-tit" closeOnBackdrop={false}>
        {nuovo && (
          <NuovoStudente
            classes={[cls]}
            defaultClass={cls.id}
            onCancel={() => setNuovo(false)}
            onDone={(_code, message) => {
              setNuovo(false)
              avviso(message)
              reload()
            }}
          />
        )}
      </Finestra>

      <Finestra open={togli !== null} onClose={() => setTogli(null)} labelledBy="f-tog-tit">
        {togli && (
          <div className="f-form">
            <h2 id="f-tog-tit">{togli.id === me ? 'Uscire dalla classe?' : `Togliere ${togli.name} dalla classe?`}</h2>
            <p className="f-gr">
              {togli.kind === 'studente'
                ? 'Lo studente resta tra i tuoi studenti, con le sue prove. Puoi aggiungerlo di nuovo quando vuoi.'
                : togli.id === me
                  ? 'Non vedrai più la classe. Annunci e incontri che hai aggiunto restano. Per rientrare deve aggiungerti il formatore principale.'
                  : 'Non vedrà più la classe e i suoi risultati. Annunci e incontri che ha aggiunto restano.'}
            </p>
            <div className="f-pie">
              <button className="f-btn f-per" type="button" onClick={() => void remove()}>
                {togli.id === me ? 'Esci dalla classe' : 'Togli dalla classe'}
              </button>
              <button className="f-btn f-due" type="button" onClick={() => setTogli(null)}>
                Annulla
              </button>
            </div>
          </div>
        )}
      </Finestra>
    </div>
  )
}

/** Interruttore dell'allenamento da casa (RF-47): solo se la versione browser dello scenario esiste. */
function Allenamento({ dati, attiva, reload }: { dati: Dati; attiva: boolean; reload: () => void }) {
  const { cls, browserUrl } = dati
  const avviso = useAvviso()
  const [on, setOn] = useState(cls.browser_training)
  const [busy, setBusy] = useState(false)
  const [errore, setErrore] = useState(false)
  if (!browserUrl) return null

  async function change(next: boolean) {
    setBusy(true)
    setErrore(false)
    setOn(next)
    const ok = await setBrowserTraining(cls.id, next)
    setBusy(false)
    if (!ok) {
      setOn(!next)
      setErrore(true)
      return
    }
    avviso(next ? 'Allenamento acceso per la classe.' : 'Allenamento spento per la classe.')
    reload()
  }

  return (
    <div className="f-alb">
      <div>
        <h2 id="f-alb-t">Allenamento da casa</h2>
        <p>
          Lo scenario nel browser, quante volte si vuole. Non è una prova: non ha esito e non entra nei risultati.{' '}
          <a className="f-link" href={browserUrl} target="_blank" rel="noopener noreferrer">
            Provalo
          </a>
        </p>
        {errore && (
          <p className="f-err" role="alert">
            Modifica non salvata. Riprova tra poco.
          </p>
        )}
      </div>
      {attiva ? (
        <label className="f-alb-s">
          <input type="checkbox" role="switch" aria-labelledby="f-alb-t" checked={on} disabled={busy} onChange={(e) => void change(e.target.checked)} />
          {on ? 'Acceso' : 'Spento'}
        </label>
      ) : (
        <span className="f-gr">{on ? 'Acceso' : 'Spento'}</span>
      )}
    </div>
  )
}

function Lezioni({ dati, consiglia, attiva, reload }: { dati: Dati; consiglia: boolean; attiva: boolean; reload: () => void }) {
  const { material, course, cls } = dati
  const navigate = useNavigate()
  const location = useLocation()
  // Lezione da aprire, arrivata da "Apri la lezione" in un annuncio.
  const [apri] = useState<string | null>(() => (location.state as { apri?: string } | null)?.apri ?? null)
  useEffect(() => {
    if (!apri) return
    document.getElementById(`f-lez-${apri}`)?.scrollIntoView({ block: 'center' })
    navigate(location.pathname, { replace: true, state: null })
  }, [apri, navigate, location.pathname])
  if (!material) {
    return (
      <div className="f-nul">
        <strong>Nessuna lezione</strong>
        <p>Le lezioni di questo scenario non sono ancora pubblicate.</p>
      </div>
    )
  }
  return (
    <section aria-label="Lezioni della classe">
      <Allenamento dati={dati} attiva={attiva} reload={reload} />
      <p className="f-fac">Le lezioni sono facoltative: ogni studente le legge quando vuole, nella sua classe. Puoi aprirle per vedere cosa contengono{consiglia ? ' e consigliarne una nella bacheca' : ''}.</p>
      {PHASE_ORDER.map((phase) => {
        const lessons = material.lessons.filter((l) => l.phase === phase)
        if (lessons.length === 0) return null
        return (
          <div key={phase} className="f-gruppo">
            <h2>{PHASE_LABELS[phase]}</h2>
            <div className="f-libri">
              {lessons.map((l) => (
                <details key={l.id} id={`f-lez-${l.id}`} open={apri === l.id ? true : undefined}>
                  <summary>
                    <FIcona name="avanti" className="f-fr" />
                    <strong>{l.title}</strong>
                    <span>
                      {l.minutes ? `${l.minutes} min` : ''}
                      {l.minutes && l.questions.length ? ', ' : ''}
                      {l.questions.length ? plural(l.questions.length, 'domanda', 'domande') : ''}
                    </span>
                  </summary>
                  <div>
                    {l.sections.length === 0 ? (
                      <p className="f-gr">Questa lezione non ha ancora un testo.</p>
                    ) : (
                      l.sections.map((s, i) => (
                        <div key={i} className="f-sez1">
                          {s.heading && <h3>{s.heading}</h3>}
                          <p>{s.text}</p>
                        </div>
                      ))
                    )}
                    {consiglia && (
                      <button
                        className="f-btn f-due f-cons"
                        type="button"
                        onClick={() => navigate(`/classi/${cls.id}`, { state: { consiglia: l.id } })}
                      >
                        Consiglia in bacheca
                      </button>
                    )}
                  </div>
                </details>
              ))}
            </div>
          </div>
        )
      })}
      {course && course.vrModules.length > 0 && (
        <div className="f-gruppo">
          <h2>Nel visore, in aula</h2>
          <ul className="f-att2">
            {course.vrModules.map((m) => (
              <li key={m.label}>
                <strong>{m.label}</strong>
                <span>{m.description}</span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}

function Risultati({ dati }: { dati: Dati }) {
  const { cls, course } = dati
  const auth = useAuth()
  const author = auth.status === 'signed_in' ? auth.profile.display_name?.trim() || 'Formatore' : ''
  const memberIds = dati.members.map((m) => m.id)
  const r = risultatiClasse(memberIds, dati.attempts)
  const classi = [{ id: cls.id, name: cls.name, memberIds }]
  const people = new Map<string, Persona>(dati.members.map((m) => [m.id, m]))
  const errori = buildReport(dati.attempts, dati.errors, classi, cls.id, people).errori.slice(0, 5)
  const [today] = useState(() => dayKey(new Date()))
  const firstDay = dati.attempts[0] ? dayKey(dati.attempts[0].started_at) : dayKey(cls.created_at)
  const [d1, setD1] = useState(firstDay < today ? firstDay : today)
  const [d2, setD2] = useState(today)
  const [busy, setBusy] = useState(false)
  const [errore, setErrore] = useState<string | null>(null)
  const quizDone = dati.entryQuiz.length
  const weak = course && course.entryQuiz.length > 0 ? weakTopics(course, dati.entryQuiz, dati.material).slice(0, 3) : []

  function inPeriodo(): AttemptOverview[] | null {
    // Un file per l'azienda con dati a metà sembrerebbe giusto: meglio non farlo.
    if (dati.incompleti) return setErrore('Risultati non caricati del tutto: ricarica la pagina e riprova.'), null
    if (!d1 || !d2) return setErrore('Scegli tutte e due le date.'), null
    if (d1 > d2) return setErrore('La data di inizio viene dopo quella di fine.'), null
    setErrore(null)
    const { fromIso, toIso } = istantiDel(d1, d2)
    const list = daSolo(dati.attempts).filter((a) => a.ended_at && a.started_at >= fromIso && a.started_at < toIso)
    if (list.length === 0) return setErrore('Nessuna prova finita in queste date.'), null
    return list
  }

  function excel() {
    const list = inPeriodo()
    if (list) downloadText(`prove-classe-${d1}-${d2}.csv`, attemptsCsv(list, people))
  }

  async function pdf() {
    const list = inPeriodo()
    if (!list) return
    setBusy(true)
    try {
      const { downloadGroupPdf } = await import('../../lib/riepilogoPdf')
      const ids = new Set(list.map((a) => a.attempt_id))
      await downloadGroupPdf(
        buildGroupSummary(
          list,
          dati.errors.filter((e) => e.attempt_id && ids.has(e.attempt_id)),
          people,
        ),
        { scenarioName: dati.scenarioName, className: cls.name, from: d1, to: d2, periodText: frasePeriodo(d1, d2), author, generatedAt: new Date().toISOString() },
      )
    } catch {
      setErrore('PDF non creato: riprova.')
    } finally {
      setBusy(false)
    }
  }

  const parti = [
    { n: r.superato, k: '#0fa36b', label: 'superato' },
    { n: r.daRipetere, k: '#e0442a', label: 'da ripetere' },
    { n: r.daFare, k: '#e4e4e7', label: 'ancora da fare' },
  ]

  return (
    <section aria-label="Risultati della classe">
      <p className="f-frase">{fraseRisultati(r)}</p>
      {r.iscritti > 0 && (
        <>
          <div
            className="f-stri"
            role="img"
            aria-label={`${r.superato} superato, ${r.daRipetere} da ripetere, ${r.daFare} non hanno ancora finito la simulazione`}
          >
            {parti
              .filter((p) => p.n > 0)
              .map((p) => (
                <i key={p.label} style={{ '--n': p.n, '--k': p.k } as CSSProperties} />
              ))}
          </div>
          <div className="f-leg">
            {parti.map((p) => (
              <span key={p.label}>
                <i style={{ '--k': p.k } as CSSProperties} />
                <b>{p.n}</b> {p.label}
              </span>
            ))}
          </div>
        </>
      )}

      <div className="f-sez">
        <h2>Errori più frequenti</h2>
        {dati.incompleti ? (
          <p className="f-errp" role="alert" style={{ marginTop: 6 }}>
            Risultati non caricati del tutto: controlla la connessione e ricarica la pagina.
          </p>
        ) : errori.length === 0 ? (
          <p className="f-gr" style={{ marginTop: 6 }}>
            Nessun errore nelle simulazioni della classe.
          </p>
        ) : (
          <ul className="f-att2">
            {errori.map((e) => (
              <li key={e.key}>
                <strong>{e.label}</strong>
                <span>{plural(e.students, 'studente', 'studenti')}</span>
              </li>
            ))}
          </ul>
        )}
      </div>

      {course && course.entryQuiz.length > 0 && r.iscritti > 0 && (
        <div className="f-sez">
          <h2>Quiz d’ingresso</h2>
          {dati.quizError ? (
            <p className="f-errp" role="alert" style={{ marginTop: 4 }}>
              Quiz non caricati: controlla la connessione e ricarica la pagina.
            </p>
          ) : (
            <p className="f-gr" style={{ marginTop: 4 }}>
              Fatto da {quizDone} su {r.iscritti}. Serve a capire cosa sanno già, non è un voto.
            </p>
          )}
          {weak.length > 0 ? (
            <ul className="f-att2">
              {weak.map((w) => (
                <li key={w.lessonId}>
                  <strong>{w.title}</strong>
                  <span>
                    {w.wrong} {w.wrong === 1 ? 'errore' : 'errori'} su {w.total}
                  </span>
                </li>
              ))}
            </ul>
          ) : (
            quizDone > 0 && <p className="f-gr">Nessun argomento debole finora.</p>
          )}
        </div>
      )}

      <div className="f-sez">
        <h2>Scarica i risultati</h2>
        <p className="f-gr" style={{ margin: '4px 0 18px' }}>
          Per il fascicolo del corso o per il gestionale dell’azienda.
        </p>
        <div className="f-barra">
          <div className="f-per2">
            <label>
              Dal
              <input className="f-campo" type="date" value={d1} max={today} onChange={(e) => setD1(e.target.value)} />
            </label>
            <label>
              al
              <input className="f-campo" type="date" value={d2} max={today} onChange={(e) => setD2(e.target.value)} />
            </label>
          </div>
          <div className="f-az">
            <button className="f-btn f-due" type="button" onClick={excel}>
              Excel
            </button>
            <button className="f-btn" type="button" disabled={busy} onClick={() => void pdf()}>
              {busy ? 'Preparazione…' : 'PDF'}
            </button>
          </div>
        </div>
        {errore && (
          <p className="f-fer" role="alert">
            {errore}
          </p>
        )}
      </div>
    </section>
  )
}
