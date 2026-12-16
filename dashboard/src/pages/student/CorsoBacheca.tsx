// Bacheca del corso dello studente (RF-31): a sinistra cosa fare adesso, con il pulsante giusto
// (iniziare le lezioni, ripassare, vedere l'esito); a destra le sue ultime attività.
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import { summarizeStudy } from '../../lib/study'
import { studentFeed } from '../../lib/bacheca'
import { ElencoAttivita } from '../../components/ElencoAttivita'

export function CorsoBacheca() {
  const { material, progress, attempts, review, base, course, status } = useCorso()
  const back = `${base}/lezioni`
  const summary = material ? summarizeStudy(material, progress) : null
  const titles = new Map((material?.lessons ?? []).map((l) => [l.id, l.title]))
  const feed = studentFeed({
    attempts,
    lessons: progress
      .filter((p) => p.scenario_id === course.scenarioId && titles.has(p.lesson_id))
      .map((p) => ({
        id: p.lesson_id,
        title: titles.get(p.lesson_id) ?? p.lesson_id,
        completedAt: p.completed_at,
        correct: p.correct_answers,
        total: p.total_questions,
      })),
    base,
  })

  // Il pulsante principale: prima il ripasso, poi la prossima lezione, altrimenti i risultati.
  const firstReview = review?.items[0]
  const action = firstReview
    ? { to: lessonLink(course.scenarioId, firstReview.lesson.id, back), label: 'Ripassa gli errori' }
    : material && summary?.next
      ? { to: lessonLink(course.scenarioId, summary.next.id, back), label: summary.completed === 0 ? 'Inizia le lezioni' : 'Continua le lezioni' }
      : attempts.length > 0
        ? { to: `${base}/risultati`, label: 'Vedi i risultati' }
        : null

  return (
    <div className="bacheca">
      <aside className="bacheca-lato">
        <section className="carta bacheca-box">
          <h2>Cosa fare adesso</h2>
          <p className={`stato-corso stato-corso-${status.tone}`}>{status.text}</p>
          {summary && (
            <p className="muted">
              {summary.completed} di {summary.lessons} lezioni completate.
            </p>
          )}
          {action && (
            <Link className="btn btn-primario" to={action.to}>
              {action.label}
            </Link>
          )}
        </section>
        <p className="muted bacheca-nota">La prova pratica si fa nel visore, in aula, con il formatore.</p>
      </aside>
      <section className="bacheca-centro" aria-labelledby="titolo-attivita">
        <h2 id="titolo-attivita">Le tue attività</h2>
        <ElencoAttivita items={feed} empty="Ancora niente: comincia dalle lezioni da fare prima del visore." />
      </section>
    </div>
  )
}
