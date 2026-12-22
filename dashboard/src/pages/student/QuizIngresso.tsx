// Quiz d'ingresso del corso (RF-33), a tutto schermo e una domanda alla volta, come il test della
// lezione (docs/da-fare-studente.md, punto 5). Prima dice che non è un voto e che il formatore vede
// il risultato; alla fine mostra le lezioni delle risposte sbagliate e tutte le risposte. Si salva
// una volta sola, all'ultima domanda; si può rifare e vale l'ultima volta.
import { useState } from 'react'
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { useAuth } from '../../lib/auth-context'
import { saveEntryQuiz } from '../../lib/coursesData'
import { missedTopics } from '../../lib/courses'
import { lessonLink } from '../../lib/navigation'
import { scoreAnswers } from '../../lib/study'
import { pulsanteTest, risposteGiuste, risposteSalvate } from '../../lib/passoPasso'
import { FIcona } from '../../components/formatore/FIcona'
import { Domanda, Risposte, Schermo } from '../../components/formatore/PassoPasso'

type Fase = { k: 'inizio' } | { k: 'test'; p: number } | { k: 'fine' }

export function QuizIngresso() {
  const { model, quiz, material, base, course, reload } = useCorso()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const questions = model?.entryQuiz ?? []
  // Già fatto: si apre sul risultato salvato, con "Rifai il quiz".
  const [fase, setFase] = useState<Fase>(quiz ? { k: 'fine' } : { k: 'inizio' })
  const [answers, setAnswers] = useState<(number | null)[]>(() => risposteSalvate(quiz?.answers, questions.length))
  const [verified, setVerified] = useState<boolean[]>(() => questions.map(() => false))
  const [saved, setSaved] = useState<'no' | 'ok' | 'errore'>('no')
  const back = `${base}/lezioni`
  const title = 'Quiz d’ingresso'

  if (!model || questions.length === 0) {
    return (
      <Schermo title={title} exitTo={back} exitLabel="Torna alla classe" stepKey="nessuno">
        <div className="f-pp-d">
          <h1 tabIndex={-1} data-f>
            Nessun quiz d’ingresso
          </h1>
          <p>Questa classe non ha un quiz d’ingresso.</p>
        </div>
      </Schermo>
    )
  }

  function start() {
    setAnswers(questions.map(() => null))
    setVerified(questions.map(() => false))
    setSaved('no')
    setFase({ k: 'test', p: 0 })
  }

  if (fase.k === 'inizio') {
    return (
      <Schermo title={title} exitTo={back} exitLabel="Esci dal quiz" stepKey="inizio">
        <div className="f-pp-d">
          <h1 tabIndex={-1} data-f>
            Vediamo da dove partire
          </h1>
          <p>
            {questions.length} {questions.length === 1 ? 'domanda' : 'domande'} su tutto il corso. Non è un voto: se non sai una risposta, scegli
            quella che ti sembra giusta.
          </p>
          <p>Il formatore vede il risultato, così sa su quali argomenti insistere.</p>
          <div className="f-pp-go f-pp-go2">
            <button className="f-btn f-pp-gr" type="button" onClick={start}>
              Inizia il quiz
            </button>
          </div>
        </div>
      </Schermo>
    )
  }

  if (fase.k === 'test') {
    const q = questions[fase.p]
    const last = fase.p === questions.length - 1
    const v = verified[fase.p]
    return (
      <Schermo
        title={title}
        exitTo={back}
        exitLabel="Esci dal quiz"
        step={fase.p}
        of={questions.length}
        stepKey={`t${fase.p}`}
        onSubmit={() => {
          if (answers[fase.p] === null || !model) return
          if (!v) {
            setVerified((x) => x.map((y, i) => (i === fase.p ? true : y)))
            if (last) void saveEntryQuiz(userId, model, answers as number[]).then((ok) => setSaved(ok ? 'ok' : 'errore'))
          } else setFase(last ? { k: 'fine' } : { k: 'test', p: fase.p + 1 })
        }}
        footer={
          <>
            <span />
            <button className="f-btn" type="submit" disabled={answers[fase.p] === null}>
              {pulsanteTest(v, last)}
            </button>
          </>
        }
      >
        <div className="f-pp-m">
          <Domanda q={q} chosen={answers[fase.p]} verified={v} onChoose={(k) => setAnswers((a) => a.map((x, i) => (i === fase.p ? k : x)))} />
        </div>
      </Schermo>
    )
  }

  const correct = scoreAnswers(questions, answers)
  const lessons = missedTopics(model, answers)
    .map((id) => material?.lessons.find((l) => l.id === id))
    .filter((l) => l !== undefined)
  return (
    <Schermo title={title} exitTo={back} exitLabel="Torna alla classe" onExit={reload} stepKey="fine">
      <div className="f-pp-d">
        <h1 tabIndex={-1} data-f>
          {risposteGiuste(correct, questions.length)}
        </h1>
        <p>
          {lessons.length === 0
            ? 'Conosci già le basi di ogni argomento. Le lezioni restano a disposizione per approfondire.'
            : 'Queste lezioni spiegano gli argomenti delle risposte sbagliate.'}
        </p>
        {saved === 'errore' && (
          <p className="f-errp" role="alert">
            Risultato non salvato: controlla la connessione e rifai il quiz.
          </p>
        )}
        {lessons.length > 0 && (
          <div className="f-pp-le">
            {lessons.map((l) => (
              <Link key={l.id} to={lessonLink(course.scenarioId, l.id, back, model.courseId)} onClick={reload}>
                <span aria-hidden="true">
                  <FIcona name="lezione" />
                </span>
                <span>
                  <strong>{l.title}</strong>
                  {l.minutes ? <span>{l.minutes} minuti</span> : null}
                </span>
              </Link>
            ))}
          </div>
        )}
        <h2>Le tue risposte</h2>
        <Risposte questions={questions} answers={answers} />
        <div className="f-pp-az">
          <Link className="f-btn" to={back} onClick={reload}>
            Vai alle lezioni
          </Link>
          <button className="f-btn f-due" type="button" onClick={start}>
            Rifai il quiz
          </button>
        </div>
      </div>
    </Schermo>
  )
}
