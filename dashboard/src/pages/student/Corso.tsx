// Corso dello studente: una sua classe (RF-31), oppure uno scenario fatto fuori dalle classi.
// Testata colorata e schede Bacheca, Lezioni (RF-24, ripasso RF-25) e Risultati (RF-21).
// I dati comuni si caricano qui e passano alle sotto-schede con useOutletContext.
import { useCallback, useEffect, useState } from 'react'
import { Link, Outlet, useParams } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { loadAttemptErrors, loadStudentData } from '../../lib/studentData'
import { courseBase, courseStatus, courseTabs, inCourse, type Course } from '../../lib/navigation'
import { reviewFor, summarizeStudy } from '../../lib/study'
import { groupErrors, outcomeOf } from '../../lib/results'
import type { CourseContext } from './corsoContesto'
import { Schede } from '../../components/Schede'
import { materialForCourse } from '../../lib/courses'
import { loadMeetings } from '../../lib/coursesData'
import { loadPosts } from '../../lib/annunciData'
import { ClasseTestata } from '../../components/ClasseCarta'
import { Icona } from '../../components/Icona'

interface Loaded extends Omit<CourseContext, 'status' | 'reload'> {
  title: string
  subtitle: string
  archived: boolean
  error: boolean
}

export function Corso() {
  const { id, scenarioId } = useParams()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [data, setData] = useState<Loaded | null | undefined>(undefined)
  const [version, setVersion] = useState(0)
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  useEffect(() => {
    let current = true
    void (async () => {
      const d = await loadStudentData(userId)
      const cls = id ? d.classes.find((c) => c.id === id) : undefined
      if ((id && !cls) || (!id && !scenarioId)) {
        if (current) setData(null)
        return
      }
      const course: Course = cls
        ? { classId: cls.id, scenarioId: cls.scenario_id, className: cls.name, ...(cls.course_id ? { courseId: cls.course_id } : {}) }
        : { classId: null, scenarioId: scenarioId ?? '', className: null }
      const model = d.courses.find((c) => c.courseId === course.courseId) ?? null
      const attempts = d.attempts.filter((a) => inCourse(course, a))
      const [errors, meetings, posts] = await Promise.all([
        loadAttemptErrors(attempts.map((a) => a.attempt_id)),
        cls ? loadMeetings([cls.id]) : Promise.resolve([]),
        cls ? loadPosts(cls.id) : Promise.resolve([]),
      ])
      const full = d.materials.find((m) => m.scenarioId === course.scenarioId) ?? null
      const material = full ? materialForCourse(full, model) : null
      const scenarioName = d.scenarioNames.get(course.scenarioId) ?? course.scenarioId
      if (!current) return
      setData({
        course,
        base: courseBase(course),
        model,
        material,
        meetings,
        posts,
        quiz: model ? (d.entryQuiz.find((q) => q.course_id === model.courseId) ?? null) : null,
        progress: d.progress,
        attempts,
        errors: groupErrors(errors),
        review: reviewFor(material, attempts, errors),
        title: course.className ?? scenarioName,
        subtitle: model ? model.title : course.className ? scenarioName : 'Senza classe',
        archived: Boolean(cls?.archived_at),
        error: d.error,
      })
    })()
    return () => {
      current = false
    }
  }, [userId, id, scenarioId, version])

  if (data === undefined) return <p className="muted">Caricamento…</p>
  if (data === null) {
    return (
      <section className="carta vuoto">
        <h1>Classe non trovata</h1>
        <p>Forse il formatore ti ha tolto da questa classe.</p>
        <Link className="btn btn-secondario" to="/">
          Torna alle tue classi
        </Link>
      </section>
    )
  }

  const last = data.attempts[0]
  const status = courseStatus({
    missingBefore: data.material ? summarizeStudy(data.material, data.progress).missingBefore : null,
    lastOutcome: last ? outcomeOf(last) : null,
    toReview: data.review?.items.length ?? 0,
    quizToDo: Boolean(data.model && data.model.entryQuiz.length > 0 && !data.quiz),
  })
  const { title: _t, subtitle: _s, archived: _a, error: _e, ...rest } = data
  const context: CourseContext = { ...rest, status, reload }

  return (
    <>
      <div className="classe-inizio">
        <p className="sopratitolo">
          <Link className="link-indietro" to="/">
            <Icona name="freccia" size={16} className="icona-indietro" />
            Le mie classi
          </Link>
          {data.archived && <span className="esito esito-neutro"> Corso finito</span>}
        </p>
        <ClasseTestata
          name={data.title}
          subtitle={data.subtitle}
          level={data.model?.level}
        />
      </div>
      {data.error && (
        <div className="avviso avviso-errore" role="alert">
          Dati non caricati del tutto: controlla la connessione e ricarica la pagina.
        </div>
      )}
      <Schede items={courseTabs(data.base)} label="Sezioni del corso" />
      <Outlet context={context} />
    </>
  )
}
