// Materiale di studio di un corso (RF-24): avanzamento e lezioni divise per fase
// (prima del visore, approfondimento). La lezione torna al corso da cui si è partiti.
import { Link } from 'react-router'
import { PHASE_LABELS, PHASE_ORDER, summarizeStudy, type ProgressRow, type StudyMaterial } from '../lib/study'
import { lessonLink } from '../lib/navigation'

export function Materiale({
  material,
  progress,
  back,
  courseId,
}: {
  material: StudyMaterial
  progress: ProgressRow[]
  /** Pagina a cui torna la lezione (il corso). */
  back: string
  /** Corso della classe (RF-32): la lezione segue l'ordine del corso. */
  courseId?: string
}) {
  const s = summarizeStudy(material, progress)
  const done = new Map(progress.filter((r) => r.scenario_id === material.scenarioId).map((r) => [r.lesson_id, r]))
  const pct = Math.round((s.completed / s.lessons) * 100)

  return (
    <section className="sezione" aria-labelledby={`materiale-${material.scenarioId}`}>
      <div className="materiale-testa">
        <div>
          <h2 id={`materiale-${material.scenarioId}`}>{material.title}</h2>
          <p className="muted">
            {s.completed} di {s.lessons} lezioni completate
            {s.missingBefore === 0 ? ': sei pronto per il visore.' : `, ${s.missingBefore} da fare prima del visore.`}
          </p>
        </div>
        {s.next && (
          <Link className="btn btn-primario" to={lessonLink(material.scenarioId, s.next.id, back, courseId)}>
            {s.completed === 0 ? 'Inizia' : 'Continua'}
          </Link>
        )}
      </div>
      <div
        className="barra-avanzamento"
        role="progressbar"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={pct}
        aria-label="Lezioni completate"
      >
        <span style={{ width: `${pct}%` }} />
      </div>

      {PHASE_ORDER.map((phase) => {
        const lessons = material.lessons.filter((l) => l.phase === phase)
        if (lessons.length === 0) return null
        return (
          <div key={phase} className="gruppo-lezioni">
            <h3>{PHASE_LABELS[phase]}</h3>
            <ul className="elenco-lezioni">
              {lessons.map((l) => {
                const r = done.get(l.id)
                return (
                  <li key={l.id}>
                    <Link className="lezione-riga" to={lessonLink(material.scenarioId, l.id, back, courseId)}>
                      <span className="lezione-titolo">{l.title}</span>
                      <span className="muted">
                        {l.minutes ? `${l.minutes} min` : ''}
                        {l.minutes && l.questions.length ? ' · ' : ''}
                        {l.questions.length ? `${l.questions.length} domande` : ''}
                      </span>
                      {r ? (
                        <span className="esito esito-superato">
                          Fatta{r.total_questions ? `, ${r.correct_answers}/${r.total_questions}` : ''}
                        </span>
                      ) : (
                        <span className="esito esito-neutro">Da fare</span>
                      )}
                    </Link>
                  </li>
                )
              })}
            </ul>
          </div>
        )
      })}
    </section>
  )
}
