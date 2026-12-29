// Home dello studente (docs/da-fare-studente.md, punto 1; anteprima definitive/studente/home.html):
// il saluto con il nome, poi le classi in carte grandi, due per riga. Ogni carta ha la copertina
// scelta dal formatore con un'etichetta (prossimo incontro o esito), le lezioni seguite e la
// prossima cosa da fare con il suo pulsante (RF-24, RF-25, RF-31, RF-33). Le classi archiviate
// stanno nel pop-up "Corsi finiti". Punti, livello e traguardi non stanno qui ma nella classe.
import { useEffect, useState, type CSSProperties } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { loadErrori, loadStudentData, type StudentData } from '../../lib/studentData'
import { courseBase, inCourse, lessonLink, listCourses, type Course } from '../../lib/navigation'
import { reviewFor, summarizeStudy } from '../../lib/study'
import { daSolo } from '../../lib/guida'
import { outcomeOf, type AttemptError } from '../../lib/results'
import { materialForCourse, type Meeting } from '../../lib/courses'
import { leggiIncontri } from '../../lib/coursesData'
import { greeting } from '../../lib/format'
import { cartaStudente } from '../../lib/homeStudente'
import { classLook, lookOf, tintVars } from '../../lib/tinte'
import { useSignedUrls } from '../../lib/immaginiData'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'

type Dati = StudentData & { errors: AttemptError[]; meetings: Meeting[] }

export function LeMieClassi() {
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const firstName = auth.status === 'signed_in' ? auth.profile.first_name : null
  const [data, setData] = useState<Dati | null>(null)
  const [now] = useState(() => new Date())
  const [finiti, setFiniti] = useState(false)

  useEffect(() => {
    let current = true
    void (async () => {
      const d = await loadStudentData(userId)
      // Per il ripasso servono solo gli errori dell'ultimo tentativo concluso di ogni corso.
      const courses = listCourses(d.classes, d.attempts, d.materials.map((m) => m.scenarioId))
      const lastIds = courses
        .map((c) => daSolo(d.attempts).find((a) => a.ended_at && inCourse(c, a))?.attempt_id)
        .filter((x): x is string => Boolean(x))
      const [errors, meetings] = await Promise.all([
        loadErrori([...new Set(lastIds)]),
        leggiIncontri(d.classes.filter((c) => !c.archived_at).map((c) => c.id)),
      ])
      if (current) setData({ ...d, errors: errors.data, meetings: meetings.data, error: d.error || errors.error || meetings.error })
    })()
    return () => {
      current = false
    }
  }, [userId])

  const covers = useSignedUrls(
    'copertine',
    (data?.classes ?? []).map((c) => c.cover_image),
  )

  if (!data) {
    return (
      <div className="f-dentro">
        <p className="f-gr">Caricamento…</p>
      </div>
    )
  }

  const courses = listCourses(data.classes, data.attempts, data.materials.map((m) => m.scenarioId))
  const isArchived = (c: Course) => Boolean(data.classes.find((k) => k.id === c.classId)?.archived_at)
  const active = courses.filter((c) => !isArchived(c))
  const ended = courses.filter(isArchived)

  return (
    <div className="f-dentro f-shome">
      <h1 className="f-h1">
        {greeting(now)}
        {firstName ? `, ${firstName}` : ''}
      </h1>

      {data.error && <p className="f-errp">Dati non caricati del tutto: controlla la connessione e ricarica la pagina.</p>}

      {courses.length === 0 && data.error ? null : courses.length === 0 ? (
        <div className="f-vuoto">
          <strong>Ancora nessuna classe</strong>
          Quando il formatore ti iscrive a una classe, la trovi qui con le lezioni per prepararti.
        </div>
      ) : (
        <>
          {active.length === 0 ? (
            <p className="f-gr f-shome-no">Nessuna classe in corso.</p>
          ) : (
            <ul className="f-sga">
              {active.map((c) => (
                <Carta key={courseBase(c)} c={c} data={data} now={now} covers={covers} />
              ))}
            </ul>
          )}
          {ended.length > 0 && (
            <button className="f-fin2" type="button" aria-haspopup="dialog" onClick={() => setFiniti(true)}>
              <FIcona name="archivio" />
              Corsi finiti
              <span>{ended.length}</span>
            </button>
          )}
        </>
      )}

      <Finestra open={finiti} onClose={() => setFiniti(false)} labelledBy="f-cf-tit">
        <div className="f-fc">
          <h2 id="f-cf-tit">Corsi finiti</h2>
          <button className="f-chi" type="button" aria-label="Chiudi" title="Chiudi" onClick={() => setFiniti(false)}>
            <FIcona name="chiudi" />
          </button>
        </div>
        <p className="f-gr">Restano consultabili lezioni e risultati.</p>
        <ul className="f-cfl">
          {ended.map((c) => {
            const cls = data.classes.find((k) => k.id === c.classId)
            const model = data.courses.find((k) => k.courseId === c.courseId)
            return (
              <li key={courseBase(c)}>
                <Copertina aspetto={cls ? lookOf(cls) : classLook(c.scenarioId)} className="f-mini" />
                <div>
                  <Link to={courseBase(c)}>{c.className ?? data.scenarioNames.get(c.scenarioId) ?? c.scenarioId}</Link>
                  {model && <p>{model.title}</p>}
                </div>
              </li>
            )
          })}
        </ul>
      </Finestra>
    </div>
  )
}

function Carta({ c, data, now, covers }: { c: Course; data: Dati; now: Date; covers: Map<string, string> }) {
  const cls = data.classes.find((k) => k.id === c.classId)
  const look = cls ? lookOf(cls) : classLook(c.scenarioId)
  const url = cls?.cover_image ? covers.get(cls.cover_image) : undefined
  const model = data.courses.find((k) => k.courseId === c.courseId) ?? null
  const full = data.materials.find((m) => m.scenarioId === c.scenarioId) ?? null
  const material = full ? materialForCourse(full, model) : null
  const attempts = data.attempts.filter((a) => inCourse(c, a))
  const last = daSolo(attempts)[0] ?? attempts[0]
  const review = reviewFor(material, attempts, data.errors)
  const quizToDo = model && model.entryQuiz.length > 0 && !data.entryQuiz.some((q) => q.course_id === model.courseId)
  const card = cartaStudente({
    material,
    summary: material ? summarizeStudy(material, data.progress) : null,
    quizQuestions: quizToDo ? model.entryQuiz.length : null,
    review: review?.items ?? [],
    meetings: data.meetings.filter((m) => m.class_id === c.classId),
    // La simulazione è da fare finché non c'è una prova senza guida (RF-50).
    lastOutcome: last ? outcomeOf(last) : null,
    now,
  })
  const base = courseBase(c)
  const scenario = data.scenarioNames.get(c.scenarioId) ?? c.scenarioId
  // Con l'immagine propria del banner la barra torna blu, come i pulsanti nella classe.
  const style = tintVars(url ? 0 : look.tinta) as CSSProperties
  const nextTo = card.next
    ? card.next.lesson
      ? lessonLink(c.scenarioId, card.next.lesson.id, base, c.courseId)
      : `${base}/quiz`
    : null
  return (
    <li className="f-sca" style={style}>
      <Copertina aspetto={look} foto={url ? { url, pos: cls?.cover_position ?? 50 } : null}>
        {card.pill && <span className="f-pil">{card.pill}</span>}
      </Copertina>
      <div className="f-cor">
        <h3>
          <Link to={base}>{c.className ?? scenario}</Link>
        </h3>
        <p className="f-sub">{model ? model.title : c.className ? scenario : 'Senza classe'}</p>
        {card.total > 0 && (
          <>
            <div
              className="f-sbar"
              role="progressbar"
              aria-label="Lezioni seguite"
              aria-valuemin={0}
              aria-valuemax={card.total}
              aria-valuenow={card.done}
            >
              <i style={{ width: `${(card.done / card.total) * 100}%` }} />
            </div>
            <p className="f-slez">{card.lessonsLine}</p>
          </>
        )}
        {(card.next || card.rest) && (
          <div className="f-pros">
            {card.next && nextTo ? (
              <>
                <span>
                  {card.next.title}
                  <small>{card.next.meta}</small>
                </span>
                <Link className="f-btn f-pic" to={nextTo}>
                  {card.next.button}
                </Link>
              </>
            ) : (
              <span className="f-pros-fine">{card.rest}</span>
            )}
          </div>
        )}
      </div>
    </li>
  )
}
