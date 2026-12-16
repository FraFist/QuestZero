// Corso dello studente: una sua classe (RF-31), oppure uno scenario fatto fuori dalle classi.
// Testata colorata e schede Bacheca, Lezioni (RF-24, ripasso RF-25) e Risultati (RF-21).
// I dati comuni si caricano qui e passano alle sotto-schede con useOutletContext.
import { useEffect, useState } from 'react'
import { Link, Outlet, useParams } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { loadAttemptErrors, loadStudentData } from '../../lib/studentData'
import { courseBase, courseStatus, courseTabs, inCourse, type Course } from '../../lib/navigation'
import { reviewFor, summarizeStudy } from '../../lib/study'
import { groupErrors, outcomeOf } from '../../lib/results'
import type { CourseContext } from './corsoContesto'
import { Schede } from '../../components/Schede'
import { ClasseTestata } from '../../components/ClasseCarta'

interface Loaded extends Omit<CourseContext, 'status'> {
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
        ? { classId: cls.id, scenarioId: cls.scenario_id, className: cls.name }
        : { classId: null, scenarioId: scenarioId ?? '', className: null }
      const attempts = d.attempts.filter((a) => inCourse(course, a))
      const errors = await loadAttemptErrors(attempts.map((a) => a.attempt_id))
      const material = d.materials.find((m) => m.scenarioId === course.scenarioId) ?? null
      const scenarioName = d.scenarioNames.get(course.scenarioId) ?? course.scenarioId
      if (!current) return
      setData({
        course,
        base: courseBase(course),
        material,
        progress: d.progress,
        attempts,
        errors: groupErrors(errors),
        review: reviewFor(material, attempts, errors),
        title: course.className ?? scenarioName,
        subtitle: course.className ? scenarioName : 'Senza classe',
        archived: Boolean(cls?.archived_at),
        error: d.error,
      })
    })()
    return () => {
      current = false
    }
  }, [userId, id, scenarioId])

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
  })
  const { title: _t, subtitle: _s, archived: _a, error: _e, ...rest } = data
  const context: CourseContext = { ...rest, status }

  return (
    <>
      <div className="classe-inizio">
        <p className="sopratitolo">
          <Link className="link" to="/">
            Le mie classi
          </Link>
          {data.archived && <span className="esito esito-neutro"> Corso finito</span>}
        </p>
        <ClasseTestata id={data.course.classId ?? data.course.scenarioId} name={data.title} subtitle={data.subtitle} />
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
