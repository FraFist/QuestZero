// Pagina iniziale dello studente: le sue classi (RF-31), ognuna con lo stato del momento
// (lezioni da fare prima del visore, esito dell'ultima simulazione, lezioni da ripassare).
// Carte come in un'aula virtuale: tutta la carta apre la classe.
import { useEffect, useState } from 'react'
import { useAuth } from '../../lib/auth-context'
import { loadAttemptErrors, loadStudentData, type StudentData } from '../../lib/studentData'
import { courseBase, courseStatus, inCourse, listCourses, type Course } from '../../lib/navigation'
import { reviewFor, summarizeStudy } from '../../lib/study'
import { outcomeOf, type AttemptError } from '../../lib/results'
import { ClasseCarta } from '../../components/ClasseCarta'
import { materialForCourse } from '../../lib/courses'
import { greeting } from '../../lib/format'

export function LeMieClassi() {
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [data, setData] = useState<(StudentData & { errors: AttemptError[] }) | null>(null)
  const [now] = useState(() => new Date())
  const code = auth.status === 'signed_in' ? auth.profile.participant_code : null

  useEffect(() => {
    let current = true
    void (async () => {
      const d = await loadStudentData(userId)
      // Per il ripasso servono solo gli errori dell'ultimo tentativo concluso di ogni corso.
      const courses = listCourses(d.classes, d.attempts, d.materials.map((m) => m.scenarioId))
      const lastIds = courses
        .map((c) => d.attempts.find((a) => a.ended_at && inCourse(c, a))?.attempt_id)
        .filter((x): x is string => Boolean(x))
      const errors = await loadAttemptErrors([...new Set(lastIds)])
      if (current) setData({ ...d, errors })
    })()
    return () => {
      current = false
    }
  }, [userId])

  if (!data) return <p className="muted">Caricamento…</p>

  const courses = listCourses(data.classes, data.attempts, data.materials.map((m) => m.scenarioId))
  const active = courses.filter((c) => !data.classes.find((k) => k.id === c.classId)?.archived_at)

  return (
    <>
      <div className="benvenuto">
        <div>
          <h1>
            {greeting(now)}
            {code ? `, ${code}` : ''}
          </h1>
          <p>Entra in una classe per le lezioni da studiare, il ripasso dopo il visore e i tuoi risultati.</p>
        </div>
      </div>

      {data.error && (
        <div className="avviso avviso-errore" role="alert">
          Dati non caricati del tutto: controlla la connessione e ricarica la pagina.
        </div>
      )}

      {courses.length === 0 ? (
        <section className="carta vuoto">
          <h2>Ancora nessuna classe</h2>
          <p>Quando il formatore ti iscrive a una classe, la trovi qui con le lezioni per prepararti.</p>
        </section>
      ) : (
        <>
          <ElencoCorsi courses={active} data={data} />
          {active.length < courses.length && (
            <section className="sezione">
              <h2>Corsi finiti</h2>
              <ElencoCorsi courses={courses.filter((c) => !active.includes(c))} data={data} />
            </section>
          )}
        </>
      )}
    </>
  )
}

function ElencoCorsi({ courses, data }: { courses: Course[]; data: StudentData & { errors: AttemptError[] } }) {
  return (
    <ul className="elenco-classi">
      {courses.map((c) => {
        const model = data.courses.find((k) => k.courseId === c.courseId) ?? null
        const full = data.materials.find((m) => m.scenarioId === c.scenarioId) ?? null
        const material = full ? materialForCourse(full, model) : null
        const attempts = data.attempts.filter((a) => inCourse(c, a))
        const last = attempts[0]
        const review = reviewFor(material, attempts, data.errors)
        const status = courseStatus({
          missingBefore: material ? summarizeStudy(material, data.progress).missingBefore : null,
          lastOutcome: last ? outcomeOf(last) : null,
          toReview: review?.items.length ?? 0,
          quizToDo: Boolean(model && model.entryQuiz.length > 0 && !data.entryQuiz.some((q) => q.course_id === model.courseId)),
        })
        const scenario = data.scenarioNames.get(c.scenarioId) ?? c.scenarioId
        const archived = Boolean(data.classes.find((k) => k.id === c.classId)?.archived_at)
        return (
          <li key={courseBase(c)}>
            <ClasseCarta
              id={c.classId ?? c.scenarioId}
              to={courseBase(c)}
              name={c.className ?? scenario}
              subtitle={model ? model.title : c.className ? scenario : 'Senza classe'}
              archived={archived}
              level={model?.level}
            >
              <span className={`stato-corso stato-corso-${status.tone}`}>{status.text}</span>
            </ClasseCarta>
          </li>
        )
      })}
    </ul>
  )
}
