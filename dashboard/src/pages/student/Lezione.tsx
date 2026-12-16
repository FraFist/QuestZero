// Una lezione dell'area di studio (RF-24): testo, poi domande di autoverifica con la
// spiegazione di ogni risposta. Alla verifica la lezione risulta completata (vale l'ultima volta).
// Le domande servono a capire, non sono un test d'esame: si possono ripetere.
import { useEffect, useState, type FormEvent } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { loadMaterials, saveLessonDone } from '../../lib/studyData'
import { PHASE_LABELS, scoreAnswers, type StudyMaterial } from '../../lib/study'
import { lessonLink, safeBack } from '../../lib/navigation'
import { loadCourses } from '../../lib/coursesData'
import { materialForCourse } from '../../lib/courses'

export function Lezione() {
  const { scenarioId = '', lessonId = '' } = useParams()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [material, setMaterial] = useState<StudyMaterial | null | undefined>(undefined)
  // Si torna al corso da cui si è aperta la lezione (?da=), solo percorsi interni.
  const [params] = useSearchParams()
  const back = safeBack(params.get('da'))
  // Con un corso (RF-32) contano solo le sue lezioni, nel suo ordine.
  const courseId = params.get('corso')

  useEffect(() => {
    let current = true
    void Promise.all([loadMaterials(), courseId ? loadCourses() : null]).then(([{ materials }, c]) => {
      if (!current) return
      const m = materials.find((x) => x.scenarioId === scenarioId) ?? null
      const course = c?.courses.find((x) => x.courseId === courseId && x.scenarioId === scenarioId) ?? null
      setMaterial(m ? materialForCourse(m, course) : null)
    })
    return () => {
      current = false
    }
  }, [scenarioId, courseId])

  if (material === undefined) return <p className="muted">Caricamento…</p>
  const index = material ? material.lessons.findIndex((l) => l.id === lessonId) : -1
  if (!material || index === -1) {
    return (
      <section className="carta vuoto">
        <h1>Lezione non trovata</h1>
        <p>Forse il materiale è stato aggiornato.</p>
        <Link className="btn btn-secondario" to={back}>
          Torna alle lezioni
        </Link>
      </section>
    )
  }
  // key: cambiando lezione si riparte con le risposte vuote.
  return <Contenuto key={lessonId} material={material} index={index} userId={userId} back={back} courseId={courseId} />
}

function Contenuto({
  material,
  index,
  userId,
  back,
  courseId,
}: {
  material: StudyMaterial
  index: number
  userId: string
  back: string
  courseId: string | null
}) {
  const lesson = material.lessons[index]
  const next = material.lessons[index + 1]
  const [answers, setAnswers] = useState<(number | null)[]>(() => lesson.questions.map(() => null))
  const [checked, setChecked] = useState(false)
  const [saved, setSaved] = useState<'no' | 'ok' | 'errore'>('no')

  const missing = answers.some((a) => a === null)
  const correct = scoreAnswers(lesson.questions, answers)

  async function onCheck(e: FormEvent) {
    e.preventDefault()
    if (missing) return
    setChecked(true)
    const ok = await saveLessonDone(userId, material, lesson.id, correct, lesson.questions.length)
    setSaved(ok ? 'ok' : 'errore')
  }

  async function onDoneWithoutQuestions() {
    const ok = await saveLessonDone(userId, material, lesson.id, 0, 0)
    setSaved(ok ? 'ok' : 'errore')
    setChecked(true)
  }

  function retry() {
    setAnswers(lesson.questions.map(() => null))
    setChecked(false)
    setSaved('no')
  }

  return (
    <article className="lezione">
      <div className="pagina-testa">
        <div>
          <p className="sopratitolo">
            <Link className="link" to={back}>
              {back.endsWith('/lezioni') ? 'Lezioni' : 'La classe'}
            </Link>{' '}
            · {PHASE_LABELS[lesson.phase]} · lezione {index + 1} di {material.lessons.length}
          </p>
          <h1>{lesson.title}</h1>
          {lesson.minutes && <p>Circa {lesson.minutes} minuti.</p>}
        </div>
      </div>

      <div className="carta lezione-testo">
        {lesson.sections.map((s, i) => (
          <section key={i}>
            {s.heading && <h2>{s.heading}</h2>}
            {s.text.split(/\n{2,}/).map((p, j) => (
              <p key={j}>{p}</p>
            ))}
          </section>
        ))}
      </div>

      {lesson.questions.length > 0 ? (
        <form className="carta quiz" onSubmit={(e) => void onCheck(e)}>
          <h2>Verifica cosa hai capito</h2>
          {lesson.questions.map((q, qi) => (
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
            <div className="quiz-azioni">
              <button className="btn btn-primario" type="submit" disabled={missing}>
                Verifica le risposte
              </button>
              {missing && <span className="muted">Rispondi a tutte le domande.</span>}
            </div>
          ) : (
            <div className="quiz-azioni" role="status">
              <strong>
                {correct} {correct === 1 ? 'risposta giusta' : 'risposte giuste'} su {lesson.questions.length}.
              </strong>
              {correct < lesson.questions.length && (
                <button className="btn btn-secondario" type="button" onClick={retry}>
                  Riprova
                </button>
              )}
            </div>
          )}
        </form>
      ) : (
        !checked && (
          <div>
            <button className="btn btn-primario" type="button" onClick={() => void onDoneWithoutQuestions()}>
              Ho letto la lezione
            </button>
          </div>
        )
      )}

      {saved === 'errore' && (
        <div className="avviso avviso-errore" role="alert">
          Risultato non salvato: controlla la connessione e riprova.
        </div>
      )}
      {checked && (
        <div className="lezione-fine">
          {next ? (
            <Link className="btn btn-primario" to={lessonLink(material.scenarioId, next.id, back, courseId)}>
              Lezione successiva
            </Link>
          ) : (
            <p>Hai finito le lezioni. Sei pronto per la simulazione nel visore.</p>
          )}
          <Link className="btn btn-secondario" to={back}>
            Torna alle lezioni
          </Link>
        </div>
      )}
    </article>
  )
}
