// Bacheca del corso dello studente (RF-31): a sinistra cosa fare adesso, con il pulsante giusto
// (quiz d'ingresso, lezioni, ripasso, esito); al centro, se la classe ha un corso, il percorso a
// tappe Prima / In aula / Dopo (RF-32, RF-33, RF-34), poi gli annunci del formatore (RF-42) e le
// sue ultime attività.
import { useState } from 'react'
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import { summarizeStudy, type ProgressRow, type StudyMaterial } from '../../lib/study'
import { studentFeed } from '../../lib/bacheca'
import { coursePath, type Stage } from '../../lib/courses'
import { outcomeOf } from '../../lib/results'
import { ElencoAttivita } from '../../components/ElencoAttivita'
import { Incontri } from '../../components/Incontri'
import { AnnunciStudente } from '../../components/AnnunciStudente'

const STATE_LABEL: Record<Stage['state'], string> = { fatta: 'Fatto', adesso: 'Adesso', poi: 'Più avanti' }

/** Lezioni "dopo il corso" non ancora fatte. */
function missingAfter(material: StudyMaterial | null, progress: ProgressRow[]): number {
  if (!material) return 0
  const done = new Set(progress.filter((p) => p.scenario_id === material.scenarioId).map((p) => p.lesson_id))
  return material.lessons.filter((l) => l.phase === 'dopo' && !done.has(l.id)).length
}

export function CorsoBacheca() {
  const { material, progress, attempts, review, base, course, status, model, quiz, meetings, posts } = useCorso()
  const back = `${base}/lezioni`
  // L'ora di apertura della pagina basta per dividere incontri passati e prossimi.
  const [now] = useState(() => new Date())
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
    quiz: quiz ? { completedAt: quiz.completed_at, correct: quiz.correct_answers, total: quiz.total_questions } : null,
  })

  const hasQuiz = Boolean(model && model.entryQuiz.length > 0)
  const finished = attempts.filter((a) => a.ended_at)
  const toReview = review?.items.length ?? 0

  // Il pulsante principale: quiz d'ingresso, poi ripasso, poi la prossima lezione, poi i risultati.
  const firstReview = review?.items[0]
  const action =
    hasQuiz && !quiz
      ? { to: `${base}/quiz`, label: 'Fai il quiz d’ingresso' }
      : firstReview
        ? { to: lessonLink(course.scenarioId, firstReview.lesson.id, back, course.courseId), label: 'Ripassa gli errori' }
        : material && summary?.next
          ? {
              to: lessonLink(course.scenarioId, summary.next.id, back, course.courseId),
              label: summary.completed === 0 ? 'Inizia le lezioni' : 'Continua le lezioni',
            }
          : attempts.length > 0
            ? { to: `${base}/risultati`, label: 'Vedi i risultati' }
            : null

  const stages = model
    ? coursePath({
        hasQuiz,
        quizDone: Boolean(quiz),
        missingBefore: summary?.missingBefore ?? 0,
        meetings,
        finishedAttempts: finished.length,
        passed: finished.some((a) => outcomeOf(a) === 'superato'),
        missingAfter: missingAfter(material, progress) + toReview,
        now,
      })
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
      <div className="bacheca-centro">
        {model && stages && (
          <section className="sezione" aria-labelledby="titolo-percorso">
            <div>
              <h2 id="titolo-percorso">Il tuo percorso</h2>
              {model.description && <p className="muted">{model.description}</p>}
            </div>
            <ol className="percorso">
              {stages.map((s) => (
                <li key={s.id} className={`tappa tappa-${s.state}`} aria-current={s.state === 'adesso' ? 'step' : undefined}>
                  <div className="tappa-testa">
                    <h3>{s.title}</h3>
                    <span className={`esito ${s.state === 'fatta' ? 'esito-superato' : s.state === 'adesso' ? 'esito-attivo' : 'esito-neutro'}`}>
                      {STATE_LABEL[s.state]}
                    </span>
                  </div>
                  <p>{s.summary}</p>
                  {s.id === 'prima' && (
                    <p className="tappa-link">
                      {hasQuiz && (
                        <Link className="link" to={`${base}/quiz`}>
                          {quiz ? 'Rivedi il quiz d’ingresso' : 'Quiz d’ingresso'}
                        </Link>
                      )}
                      <Link className="link" to={back}>
                        Lezioni da fare a casa
                      </Link>
                    </p>
                  )}
                  {s.id === 'aula' && (
                    <>
                      {course.classId && <Incontri meetings={meetings} classId={course.classId} />}
                      {model.vrModules.length > 0 && (
                        <p className="muted tappa-moduli">Nel visore: {model.vrModules.map((m) => m.label).join(', ')}.</p>
                      )}
                    </>
                  )}
                  {s.id === 'dopo' && s.state !== 'poi' && (
                    <p className="tappa-link">
                      <Link className="link" to={back}>
                        Ripasso e lezioni dopo il corso
                      </Link>
                      {finished.length > 0 && (
                        <Link className="link" to={`${base}/risultati`}>
                          I tuoi risultati
                        </Link>
                      )}
                    </p>
                  )}
                </li>
              ))}
            </ol>
          </section>
        )}
        {course.classId && (
          <section className="sezione" aria-labelledby="titolo-annunci">
            <h2 id="titolo-annunci">Annunci del formatore</h2>
            <AnnunciStudente
              posts={posts}
              meetings={meetings}
              lessons={(material?.lessons ?? []).map((l) => ({ id: l.id, title: l.title }))}
              lessonHref={(lessonId) => lessonLink(course.scenarioId, lessonId, base, course.courseId)}
            />
          </section>
        )}
        <section className="sezione" aria-labelledby="titolo-attivita">
          <h2 id="titolo-attivita">Le tue attività</h2>
          <ElencoAttivita
            items={feed}
            empty={hasQuiz ? 'Ancora niente: comincia dal quiz d’ingresso.' : 'Ancora niente: comincia dalle lezioni da fare prima del visore.'}
          />
        </section>
      </div>
    </div>
  )
}
