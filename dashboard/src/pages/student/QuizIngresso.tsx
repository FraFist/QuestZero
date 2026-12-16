// Quiz d'ingresso del corso (RF-33): poche domande a casa, prima delle lezioni, per vedere cosa
// si sa già. Non è un voto: serve allo studente per sapere dove concentrarsi e al formatore per
// vedere gli argomenti deboli della classe. Si può rifare; vale l'ultima volta.
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { useAuth } from '../../lib/auth-context'
import { saveEntryQuiz } from '../../lib/coursesData'
import { missedTopics } from '../../lib/courses'
import { lessonLink } from '../../lib/navigation'
import { scoreAnswers } from '../../lib/study'
import { formatDate } from '../../lib/format'

export function QuizIngresso() {
  const { model, quiz, material, base, course, reload } = useCorso()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const questions = model?.entryQuiz ?? []
  const [answers, setAnswers] = useState<(number | null)[]>(() => questions.map(() => null))
  const [checked, setChecked] = useState(false)
  const [saved, setSaved] = useState<'no' | 'ok' | 'errore'>('no')
  const [again, setAgain] = useState(false)

  if (!model || questions.length === 0) {
    return (
      <section className="carta vuoto">
        <h2>Nessun quiz d’ingresso</h2>
        <p>Questa classe non ha un quiz d’ingresso.</p>
        <Link className="btn btn-secondario" to={base}>
          Torna alla bacheca
        </Link>
      </section>
    )
  }

  const titles = new Map((material?.lessons ?? []).map((l) => [l.id, l.title] as const))
  const back = `${base}/lezioni`
  const missing = answers.some((a) => a === null)
  const correct = scoreAnswers(questions, answers)

  async function onCheck(e: FormEvent) {
    e.preventDefault()
    if (missing || !model) return
    setChecked(true)
    const ok = await saveEntryQuiz(userId, model, answers as number[])
    setSaved(ok ? 'ok' : 'errore')
  }

  // Già fatto: riepilogo con gli argomenti da guardare, e la possibilità di rifarlo.
  if (quiz && !again && !checked) {
    const topics = missedTopics(model, quiz.answers)
    return (
      <section className="carta sezione quiz-fatto">
        <h2>Quiz d’ingresso fatto il {formatDate(quiz.completed_at)}</h2>
        <p>
          {quiz.correct_answers} risposte giuste su {quiz.total_questions}. Non è un voto: serve a capire da dove partire.
        </p>
        <ArgomentiDaGuardare topics={topics} titles={titles} scenarioId={course.scenarioId} back={back} courseId={model.courseId} />
        <div className="azioni-modulo">
          <button className="btn btn-secondario" type="button" onClick={() => setAgain(true)}>
            Rifai il quiz
          </button>
          <Link className="btn btn-primario" to={back}>
            Vai alle lezioni
          </Link>
        </div>
      </section>
    )
  }

  return (
    <article className="lezione">
      <div>
        <h2>Quiz d’ingresso</h2>
        <p className="muted">
          {questions.length} domande per vedere cosa sai già, prima delle lezioni. Non è un voto: se non sai una risposta, scegli
          quella che ti sembra giusta.
        </p>
      </div>
      <form className="carta quiz" onSubmit={(e) => void onCheck(e)}>
        {questions.map((q, qi) => (
          <fieldset key={q.id} className="domanda" disabled={checked}>
            <legend>
              {qi + 1}. {q.text}
            </legend>
            {q.options.map((opt, oi) => {
              const chosen = answers[qi] === oi
              const state = !checked ? '' : oi === q.answer ? 'opzione-giusta' : chosen ? 'opzione-sbagliata' : ''
              return (
                <label key={oi} className={`opzione ${state}`}>
                  <input
                    type="radio"
                    name={q.id}
                    checked={chosen}
                    onChange={() => setAnswers((a) => a.map((x, i) => (i === qi ? oi : x)))}
                  />
                  <span>{opt}</span>
                </label>
              )
            })}
            {checked && (
              <p className={`spiegazione ${answers[qi] === q.answer ? 'spiegazione-ok' : 'spiegazione-errore'}`}>
                <strong>{answers[qi] === q.answer ? 'Giusto.' : 'Non è così.'}</strong> {q.explanation}
              </p>
            )}
          </fieldset>
        ))}
        {!checked ? (
          <button className="btn btn-primario" type="submit" disabled={missing}>
            {missing ? 'Rispondi a tutte le domande' : 'Controlla le risposte'}
          </button>
        ) : (
          <div className="esito-quiz" role="status">
            <p>
              <strong>
                {correct} su {questions.length}.
              </strong>{' '}
              {saved === 'ok' && 'Salvato: il formatore vedrà su quali argomenti insistere in aula.'}
              {saved === 'errore' && 'Non salvato: controlla la connessione e riprova.'}
            </p>
            <ArgomentiDaGuardare
              topics={missedTopics(model, answers)}
              titles={titles}
              scenarioId={course.scenarioId}
              back={back}
              courseId={model.courseId}
            />
            <div className="azioni-modulo">
              <Link className="btn btn-secondario" to={base} onClick={reload}>
                Torna alla bacheca
              </Link>
              <Link className="btn btn-primario" to={back} onClick={reload}>
                Vai alle lezioni
              </Link>
            </div>
          </div>
        )}
      </form>
    </article>
  )
}

function ArgomentiDaGuardare({
  topics,
  titles,
  scenarioId,
  back,
  courseId,
}: {
  topics: string[]
  titles: Map<string, string>
  scenarioId: string
  back: string
  courseId: string
}) {
  if (topics.length === 0) return <p>Parti bene: segui comunque tutte le lezioni, sono brevi.</p>
  return (
    <div>
      <p>Guarda con più attenzione queste lezioni:</p>
      <ul className="argomenti-deboli">
        {topics.map((t) => (
          <li key={t}>
            <Link className="link" to={lessonLink(scenarioId, t, back, courseId)}>
              {titles.get(t) ?? t}
            </Link>
          </li>
        ))}
      </ul>
    </div>
  )
}
