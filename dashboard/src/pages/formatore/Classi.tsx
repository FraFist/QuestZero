// Le tue classi (RF-31), pagina iniziale del formatore: carte con copertina, ricerca, prime 12
// e poi "Mostra tutte". Le classi archiviate stanno in un pop-up, dove si riattivano o si eliminano
// con una conferma (punto 2, RF-31).
// "Nuova classe" (punto 20 di docs/da-fare.md) mostra la copertina, ore e lezioni del corso,
// controlla i nomi doppi e poi apre la scheda Studenti della classe nuova.
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { createClass, deleteClass, loadClasses, setArchived } from '../../lib/classesData'
import { leggiIncontri, loadCourses } from '../../lib/coursesData'
import { loadOrganizations } from '../../lib/enteData'
import { coursesForOrg } from '../../lib/ente'
import { loadScenarioNames } from '../../lib/sessions'
import { splitMeetings, type CourseModel, type Meeting } from '../../lib/courses'
import { validateClassName, type ClassItem } from '../../lib/classes'
import { classLook, lookOf } from '../../lib/tinte'
import { SceltaAspetto, SceltaImmagine } from '../../components/formatore/SceltaAspetto'
import { removeImage, resizeImage, setClassCover, uploadImage, useSignedUrls } from '../../lib/immaginiData'
import { checkImageFile, clampPosition, COVER_MAX_MB } from '../../lib/immagini'
import { longDate, whenAt } from '../../lib/quando'
import { matchesWords, plural } from '../../lib/cerca'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'
import { useAvviso } from '../../components/formatore/avviso-context'

const PRIME = 12

export function Classi() {
  const avvisa = useAvviso()
  const [classes, setClasses] = useState<ClassItem[] | null>(null)
  // Immagini proprie dei banner (punto 5), con link firmati.
  const covers = useSignedUrls('copertine', (classes ?? []).map((c) => c.cover_image))
  const fotoOf = (c: ClassItem) => {
    const url = c.cover_image ? covers.get(c.cover_image) : undefined
    return url ? { url, pos: c.cover_position } : null
  }
  const [error, setError] = useState(false)
  const [meetings, setMeetings] = useState<Meeting[]>([])
  const [courses, setCourses] = useState<CourseModel[]>([])
  const [scenarios, setScenarios] = useState<Map<string, string>>(new Map())
  const [query, setQuery] = useState('')
  const [all, setAll] = useState(false)
  const [archive, setArchive] = useState<string | null>(null)
  const [newClass, setNewClass] = useState(false)
  const [version, setVersion] = useState(0)
  const [now] = useState(() => new Date())

  useEffect(() => {
    let current = true
    void Promise.all([loadClasses(), loadCourses(), loadOrganizations(), loadScenarioNames()]).then(([c, k, o, n]) => {
      if (!current) return
      setClasses(c.classes)
      setError(c.error)
      // Il formatore crea classi solo con i corsi offerti dal suo ente (RF-36).
      setCourses(coursesForOrg(k.courses, o.orgs[0]?.courseIds ?? []))
      setScenarios(n)
      void leggiIncontri(c.classes.filter((x) => !x.archived_at).map((x) => x.id)).then((m) => {
        if (!current) return
        setMeetings(m.data)
        if (m.error) setError(true)
      })
    })
    return () => {
      current = false
    }
  }, [version])

  const active = useMemo(() => (classes ?? []).filter((c) => !c.archived_at), [classes])
  const archived = useMemo(
    () => (classes ?? []).filter((c) => c.archived_at).sort((a, b) => (b.archived_at ?? '').localeCompare(a.archived_at ?? '')),
    [classes],
  )
  const next = useMemo(() => splitMeetings(meetings, now).next, [meetings, now])
  const found = active.filter((c) => matchesWords(c.name, query))
  const shown = query.trim() || all ? found : found.slice(0, PRIME)
  const archivedFound = query.trim() ? archived.filter((c) => matchesWords(c.name, query)).length : 0

  const subtitle = (c: ClassItem) => {
    const m = next.find((x) => x.class_id === c.id)
    const people = c.memberIds.length === 0 ? 'Nessuno studente' : plural(c.memberIds.length, 'studente', 'studenti')
    return m ? `${people}, ${whenAt(m.starts_at, now)}` : people
  }

  async function reactivate(c: ClassItem) {
    if (!(await setArchived(c.id, false))) {
      avvisa('Classe non riattivata. Riprova tra poco.')
      return
    }
    avvisa('Classe riattivata.')
    setVersion((v) => v + 1)
  }

  async function remove(c: ClassItem): Promise<boolean> {
    if (!(await deleteClass(c.id))) {
      avvisa('Classe non eliminata. Riprova tra poco.')
      return false
    }
    avvisa('Classe eliminata.')
    setVersion((v) => v + 1)
    return true
  }

  return (
    <div className="f-dentro">
      <div className="f-box">
        <div className="f-capo">
          <h1 className="f-h1">Le tue classi</h1>
          <div className="f-az">
            <button className="f-btn f-due" type="button" aria-haspopup="dialog" onClick={() => setNewClass(true)}>
              Nuova classe
            </button>
            <Link className="f-btn" to="/sessioni/nuova">
              Avvia sessione VR
            </Link>
          </div>
        </div>

        <div className="f-riga">
          <div className="f-cerca">
            <FIcona name="cerca" />
            <input
              type="search"
              placeholder="Cerca una classe"
              aria-label="Cerca una classe"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
            />
          </div>
          {archived.length > 0 && (
            <button className="f-ar" type="button" aria-haspopup="dialog" onClick={() => setArchive('')}>
              <FIcona name="archivio" />
              Archiviate <span>{archived.length}</span>
            </button>
          )}
        </div>

        {error && <p className="f-errp">Classi non caricate del tutto: controlla la connessione e ricarica la pagina.</p>}

        {classes === null ? (
          <p className="f-gr">Caricamento…</p>
        ) : active.length === 0 && error ? null : active.length === 0 && !query.trim() ? (
          <div className="f-vuoto">
            <strong>Ancora nessuna classe attiva</strong>
            Crea la prima con Nuova classe: per esempio il gruppo di un’azienda in un mese.
          </div>
        ) : (
          <>
            {found.length === 0 && <p className="f-vuoto">Nessuna classe attiva con questo nome.</p>}
            <ul className="f-carte">
              {shown.map((c) => (
                <li key={c.id}>
                  <Link className="f-carta" to={`/classi/${c.id}`}>
                    <Copertina aspetto={lookOf(c)} foto={fotoOf(c)} />
                    <h3>{c.name}</h3>
                    <p>{subtitle(c)}</p>
                  </Link>
                </li>
              ))}
            </ul>
            {archivedFound > 0 && (
              <button className="f-tro" type="button" onClick={() => setArchive(query)}>
                {archivedFound === 1 ? 'Trovata una classe archiviata' : `Trovate ${archivedFound} classi archiviate`}
              </button>
            )}
            {shown.length < found.length && (
              <div>
                <button className="f-btn f-due" type="button" style={{ marginTop: 32 }} onClick={() => setAll(true)}>
                  Mostra tutte
                </button>
              </div>
            )}
          </>
        )}
      </div>

      <Finestra open={archive !== null} onClose={() => setArchive(null)} className="f-fin f-arc" labelledBy="f-arc-tit">
        <Archiviate classes={archived} initialQuery={archive ?? ''} onClose={() => setArchive(null)} onReactivate={reactivate} onDelete={remove} />
      </Finestra>

      <Finestra open={newClass} onClose={() => setNewClass(false)} className="f-fin f-ncl" labelledBy="f-ncl-tit" closeOnBackdrop={false}>
        <NuovaClasse
          courses={courses}
          scenarios={scenarios}
          names={(classes ?? []).map((c) => c.name)}
          onCancel={() => setNewClass(false)}
        />
      </Finestra>
    </div>
  )
}

function Archiviate({
  classes,
  initialQuery,
  onClose,
  onReactivate,
  onDelete,
}: {
  classes: ClassItem[]
  initialQuery: string
  onClose: () => void
  onReactivate: (c: ClassItem) => void
  onDelete: (c: ClassItem) => Promise<boolean>
}) {
  const auth = useAuth()
  // Riattivare ed eliminare tocca al formatore principale (RF-46).
  const me = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [query, setQuery] = useState(initialQuery)
  // Classe di cui si sta chiedendo la conferma, dentro l'elenco come nell'anteprima.
  const [confirm, setConfirm] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const found = classes.filter((c) => matchesWords(c.name, query))
  return (
    <>
      <div className="f-fc">
        <h2 id="f-arc-tit">Classi archiviate</h2>
        <button className="f-chi" type="button" aria-label="Chiudi" title="Chiudi" onClick={onClose}>
          <FIcona name="chiudi" />
        </button>
      </div>
      <div className="f-cerca">
        <FIcona name="cerca" />
        <input
          type="search"
          placeholder="Cerca fra le archiviate"
          aria-label="Cerca fra le classi archiviate"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
        />
      </div>
      <ul>
        {found.length === 0 ? (
          <li className="f-nie">{query.trim() ? 'Nessuna classe archiviata con questo nome.' : 'Nessuna classe archiviata.'}</li>
        ) : (
          found.map((c) =>
            confirm === c.id ? (
              <li key={c.id} className="f-conf">
                <p>
                  <strong>Eliminare {c.name}?</strong> Spariscono la bacheca, gli incontri e l'elenco degli iscritti. Gli studenti e
                  le loro sessioni restano. Non si può annullare.
                </p>
                <div className="f-az">
                  <button
                    className="f-btn f-per"
                    type="button"
                    disabled={busy}
                    onClick={async () => {
                      setBusy(true)
                      if (await onDelete(c)) setConfirm(null)
                      setBusy(false)
                    }}
                  >
                    {busy ? 'Eliminazione…' : 'Elimina la classe'}
                  </button>
                  <button className="f-btn f-due" type="button" autoFocus onClick={() => setConfirm(null)}>
                    Annulla
                  </button>
                </div>
              </li>
            ) : (
            <li key={c.id}>
              <Copertina aspetto={lookOf(c)} />
              <div>
                <Link to={`/classi/${c.id}`}>{c.name}</Link>
                <p>
                  {c.memberIds.length === 0 ? 'Nessuno studente' : plural(c.memberIds.length, 'studente', 'studenti')}
                  {c.archived_at ? `, archiviata il ${longDate(c.archived_at)}` : ''}
                </p>
              </div>
              {c.trainer_id === me && (
              <div className="f-aa">
                <button type="button" aria-label={`Riattiva ${c.name}`} onClick={() => onReactivate(c)}>
                  Riattiva
                </button>
                <button className="f-ce" type="button" aria-label={`Elimina ${c.name}`} title="Elimina" onClick={() => setConfirm(c.id)}>
                  <FIcona name="cestino" />
                </button>
              </div>
              )}
            </li>
            ),
          )
        )}
      </ul>
    </>
  )
}

function NuovaClasse({
  courses,
  scenarios,
  names,
  onCancel,
}: {
  courses: CourseModel[]
  scenarios: Map<string, string>
  names: string[]
  onCancel: () => void
}) {
  const auth = useAuth()
  const navigate = useNavigate()
  // L'id si sceglie subito: la copertina che si vede qui è quella che avrà la classe.
  const [id] = useState(() => crypto.randomUUID())
  // Colore e disegno partono in automatico; il pennello li cambia (punto 4).
  const [look, setLook] = useState(() => classLook(id))
  const [pen, setPen] = useState(false)
  // Immagine propria (punto 5): si vede qui e si carica dopo aver creato la classe.
  const [foto, setFoto] = useState<{ blob: Blob; url: string; pos: number } | null>(null)
  const [fotoError, setFotoError] = useState<string | null>(null)
  const avvisa = useAvviso()
  const fotoUrl = foto?.url
  useEffect(() => {
    if (!fotoUrl) return
    return () => URL.revokeObjectURL(fotoUrl)
  }, [fotoUrl])
  const [name, setName] = useState('')
  // "corso:<id>" oppure "scenario:<id>" (classe senza corso, solo lo scenario).
  const [choice, setChoice] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)

  const first = courses[0] ? `corso:${courses[0].courseId}` : [...scenarios.keys()][0] ? `scenario:${[...scenarios.keys()][0]}` : ''
  const chosen = choice || first
  const course = chosen.startsWith('corso:') ? courses.find((c) => `corso:${c.courseId}` === chosen) : undefined
  const scenarioId = course ? course.scenarioId : chosen.slice('scenario:'.length)

  const lessons = course?.lessons.length ?? 0
  const details = course
    ? [
        course.hours !== null ? plural(course.hours, 'ora', 'ore') : '',
        lessons ? plural(lessons, 'lezione facoltativa', 'lezioni facoltative') : '',
      ]
        .filter(Boolean)
        .join(', ')
    : ''
  const help = `${details ? `${details}${course?.entryQuiz.length ? ' e quiz d’ingresso' : ''}. ` : ''}Il corso non si cambia dopo aver creato la classe.`

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in' || sending) return
    const n = name.trim()
    const problem =
      validateClassName(n) ??
      (names.some((x) => x.trim().toLocaleLowerCase('it') === n.toLocaleLowerCase('it')) ? 'Hai già una classe con questo nome.' : null) ??
      (chosen ? null : 'Scegli il corso.')
    setError(problem)
    if (problem) return
    setSending(true)
    const created = await createClass(auth.session.user.id, n, scenarioId, course?.courseId ?? null, id, look)
    if (!created) {
      setSending(false)
      setError('Classe non creata. Riprova tra poco.')
      return
    }
    if (foto) {
      const path = await uploadImage('copertine', created, foto.blob)
      const ok = path !== null && (await setClassCover(created, path, foto.pos))
      if (!ok) {
        await removeImage('copertine', path)
        avvisa('Classe creata, immagine no: caricala dal pennello del banner.')
      }
    }
    setSending(false)
    navigate(`/classi/${created}/partecipanti`)
  }

  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-ncl-tit">Nuova classe</h2>
      <div className="f-cop-box">
        <Copertina aspetto={look} foto={foto ? { url: foto.url, pos: foto.pos } : null} />
        <button
          className="f-pen"
          type="button"
          aria-label="Modifica il banner"
          title="Modifica il banner"
          aria-expanded={pen}
          onClick={() => setPen(!pen)}
        >
          <FIcona name="pennello" />
        </button>
      </div>
      {pen ? (
        <>
          <SceltaAspetto
            aspetto={look}
            conImmagine={Boolean(foto)}
            onChange={(a) => {
              setFoto(null)
              setLook(a)
            }}
          />
          <SceltaImmagine
            hasImage={Boolean(foto)}
            position={foto?.pos ?? 50}
            busy={false}
            error={fotoError}
            onFile={(file) => {
              const bad = checkImageFile(file, COVER_MAX_MB)
              setFotoError(bad)
              if (bad) return
              void resizeImage(file, 1600).then(
                (blob) => setFoto({ blob, url: URL.createObjectURL(blob), pos: 50 }),
                () => setFotoError('Questa immagine non si apre: provane un’altra.'),
              )
            }}
            onPosition={(n) => setFoto((f) => (f ? { ...f, pos: clampPosition(n) } : f))}
            onRemove={() => setFoto(null)}
          />
          <div className="f-pie">
            <button className="f-btn" type="button" onClick={() => setPen(false)}>
              Fatto
            </button>
          </div>
        </>
      ) : (
      <>
      <label>
        Nome
        <input
          value={name}
          maxLength={80}
          autoFocus
          autoComplete="off"
          placeholder="Azienda Rossi, gennaio"
          aria-invalid={error ? true : undefined}
          onChange={(e) => setName(e.target.value)}
        />
      </label>
      <label>
        Corso
        <select value={chosen} onChange={(e) => setChoice(e.target.value)}>
          {courses.map((c) => (
            <option key={c.courseId} value={`corso:${c.courseId}`}>
              {c.title}
            </option>
          ))}
          {[...scenarios.entries()].map(([sid, label]) => (
            <option key={sid} value={`scenario:${sid}`}>
              Nessun corso, solo lo scenario {label}
            </option>
          ))}
        </select>
      </label>
      <p className="f-aiu">{help}</p>
      <p className="f-err" role="alert">
        {error ?? ''}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Creazione…' : 'Crea classe'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
      </>
      )}
    </form>
  )
}
