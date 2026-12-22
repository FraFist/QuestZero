// Una lezione dell'area di studio (RF-24), una schermata alla volta e a tutto schermo
// (docs/da-fare-studente.md, punto 5): prima la lettura, una parte per schermata; poi "Hai finito
// di leggere" con le parti da riaprire; poi il test, una domanda alla volta con la spiegazione;
// infine il risultato. Dopo un errore nel visore la prima schermata dice quale errore la lezione
// spiega (RF-25). Si salva una volta sola, all'ultima domanda: chi esce a metà non salva. La
// lezione risulta completata dopo il test, e conta l'ultima volta.
import { useEffect, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { loadMaterials, saveLessonDone } from '../../lib/studyData'
import { loadLastAttemptErrors } from '../../lib/studentData'
import { scoreAnswers, type StudyMaterial } from '../../lib/study'
import { lessonLink, safeBack } from '../../lib/navigation'
import { loadCourses } from '../../lib/coursesData'
import { materialForCourse } from '../../lib/courses'
import { erroriSpiegati, pulsanteTest, risposteGiuste } from '../../lib/passoPasso'
import { Domanda, Risposte, Schermo } from '../../components/formatore/PassoPasso'

type Fase = { k: 'leggi'; p: number } | { k: 'pronto' } | { k: 'test'; p: number } | { k: 'fine' }

export function Lezione() {
  const { scenarioId = '', lessonId = '' } = useParams()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [data, setData] = useState<{ material: StudyMaterial | null; errori: string[] } | undefined>(undefined)
  // Si torna al corso da cui si è aperta la lezione (?da=), solo percorsi interni.
  const [params] = useSearchParams()
  const back = safeBack(params.get('da'))
  // Con un corso (RF-32) contano solo le sue lezioni, nel suo ordine.
  const courseId = params.get('corso')

  useEffect(() => {
    let current = true
    void Promise.all([loadMaterials(), courseId ? loadCourses() : null, loadLastAttemptErrors(scenarioId)]).then(([{ materials }, c, errors]) => {
      if (!current) return
      const m = materials.find((x) => x.scenarioId === scenarioId) ?? null
      const course = c?.courses.find((x) => x.courseId === courseId && x.scenarioId === scenarioId) ?? null
      const material = m ? materialForCourse(m, course) : null
      setData({ material, errori: material ? erroriSpiegati(material, lessonId, errors) : [] })
    })
    return () => {
      current = false
    }
  }, [scenarioId, courseId, lessonId])

  if (data === undefined) {
    return (
      <div className="fo f-pp">
        <p className="f-gr f-pp-load">Caricamento…</p>
      </div>
    )
  }
  const { material } = data
  const index = material ? material.lessons.findIndex((l) => l.id === lessonId) : -1
  if (!material || index === -1) {
    return (
      <Schermo title="Lezione" exitTo={back} exitLabel="Esci dalla lezione" stepKey="nessuna">
        <div className="f-pp-d">
          <h1 tabIndex={-1} data-f>
            Lezione non trovata
          </h1>
          <p>Forse il materiale è stato aggiornato.</p>
          <div className="f-pp-az">
            <Link className="f-btn" to={back}>
              Torna alle lezioni
            </Link>
          </div>
        </div>
      </Schermo>
    )
  }
  // key: cambiando lezione si riparte dalla prima schermata.
  return <Contenuto key={lessonId} material={material} index={index} userId={userId} back={back} courseId={courseId} errori={data.errori} />
}

function Contenuto({
  material,
  index,
  userId,
  back,
  courseId,
  errori,
}: {
  material: StudyMaterial
  index: number
  userId: string
  back: string
  courseId: string | null
  errori: string[]
}) {
  const lesson = material.lessons[index]
  const next = material.lessons[index + 1]
  const parts = lesson.sections
  const questions = lesson.questions
  const [fase, setFase] = useState<Fase>(parts.length > 0 ? { k: 'leggi', p: 0 } : { k: 'pronto' })
  const [answers, setAnswers] = useState<(number | null)[]>(() => questions.map(() => null))
  const [verified, setVerified] = useState<boolean[]>(() => questions.map(() => false))
  const [saved, setSaved] = useState<'no' | 'ok' | 'errore'>('no')
  const correct = scoreAnswers(questions, answers)
  const exit = { exitTo: back, exitLabel: fase.k === 'fine' ? 'Torna alla classe' : 'Esci dalla lezione' }

  function startTest() {
    setAnswers(questions.map(() => null))
    setVerified(questions.map(() => false))
    setSaved('no')
    setFase({ k: 'test', p: 0 })
  }

  async function save(c: number, total: number) {
    setSaved((await saveLessonDone(userId, material, lesson.id, c, total)) ? 'ok' : 'errore')
  }

  if (fase.k === 'leggi') {
    const s = parts[fase.p]
    return (
      <Schermo
        title={lesson.title}
        {...exit}
        step={fase.p}
        of={parts.length}
        stepKey={`l${fase.p}`}
        onSubmit={() => setFase(fase.p < parts.length - 1 ? { k: 'leggi', p: fase.p + 1 } : { k: 'pronto' })}
        footer={
          <>
            {fase.p > 0 ? (
              <button className="f-btn f-due" type="button" onClick={() => setFase({ k: 'leggi', p: fase.p - 1 })}>
                Indietro
              </button>
            ) : (
              <span />
            )}
            <button className="f-btn" type="submit">
              Avanti
            </button>
          </>
        }
      >
        <div className="f-pp-m">
          {fase.p === 0 && errori.length > 0 && (
            <p className="f-pp-err">
              <strong>Nell’ultima prova nel visore:</strong> {errori.join(', ').toLowerCase()}. Questa lezione spiega il perché.
            </p>
          )}
          {s.heading ? (
            <h1 tabIndex={-1} data-f>
              {s.heading}
            </h1>
          ) : (
            <h1 tabIndex={-1} data-f className="f-nv">
              Parte {fase.p + 1}
            </h1>
          )}
          {s.text.split(/\n{2,}/).map((p, j) => (
            <p key={j} className="f-pp-t">
              {p}
            </p>
          ))}
        </div>
      </Schermo>
    )
  }

  if (fase.k === 'pronto') {
    const noTest = questions.length === 0
    return (
      <Schermo title={lesson.title} {...exit} step={parts.length - 1} of={parts.length || undefined} stepKey="pronto">
        <div className="f-pp-d">
          <h1 tabIndex={-1} data-f>
            Hai finito di leggere
          </h1>
          {parts.length > 1 && (
            <>
              <p>Se vuoi rivedere qualcosa, riapri una parte.{noTest ? '' : ' Altrimenti passa al test.'}</p>
              <div className="f-pp-pa">
                {parts.map((s, i) => (
                  <button key={i} type="button" onClick={() => setFase({ k: 'leggi', p: i })}>
                    <span>Parte {i + 1}</span>
                    {s.heading || `Parte ${i + 1}`}
                  </button>
                ))}
              </div>
            </>
          )}
          <div className="f-pp-go">
            {noTest ? (
              <button
                className="f-btn f-pp-gr"
                type="button"
                onClick={() => {
                  void save(0, 0)
                  setFase({ k: 'fine' })
                }}
              >
                Ho letto la lezione
              </button>
            ) : (
              <>
                <button className="f-btn f-pp-gr" type="button" onClick={startTest}>
                  Mettiti alla prova
                </button>
                <p>
                  {questions.length} {questions.length === 1 ? 'domanda' : 'domande'}, con la spiegazione dopo ogni risposta
                </p>
              </>
            )}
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
        title={`Test: ${lesson.title}`}
        exitTo={back}
        exitLabel="Esci dal test"
        step={fase.p}
        of={questions.length}
        stepKey={`t${fase.p}`}
        onSubmit={() => {
          if (answers[fase.p] === null) return
          if (!v) {
            setVerified((x) => x.map((y, i) => (i === fase.p ? true : y)))
            if (last) void save(scoreAnswers(questions, answers), questions.length)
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

  const all = correct === questions.length
  return (
    <Schermo title={lesson.title} {...exit} stepKey="fine">
      <div className="f-pp-d">
        <h1 tabIndex={-1} data-f>
          Lezione completata
        </h1>
        {questions.length > 0 && (
          <p>
            {risposteGiuste(correct, questions.length)}.{all ? '' : ' Puoi rifare il test quando vuoi: conta l’ultima volta.'}
          </p>
        )}
        {saved === 'errore' && (
          <p className="f-errp" role="alert">
            Risultato non salvato: controlla la connessione e rifai il test.
          </p>
        )}
        {questions.length > 0 && <Risposte questions={questions} answers={answers} />}
        {next && (
          <p className="f-pp-dopo">
            Dopo questa: {next.title}
            {next.minutes ? `, ${next.minutes} minuti` : ''}.
          </p>
        )}
        <div className="f-pp-az">
          {next ? (
            <Link className="f-btn" to={lessonLink(material.scenarioId, next.id, back, courseId)}>
              Prossima lezione
            </Link>
          ) : (
            <Link className="f-btn" to={back}>
              Torna alle lezioni
            </Link>
          )}
          {questions.length > 0 && !all && (
            <button className="f-btn f-due" type="button" onClick={startTest}>
              Rifai il test
            </button>
          )}
          {parts.length > 0 && (
            <button className="f-btn f-due" type="button" onClick={() => setFase({ k: 'leggi', p: 0 })}>
              Rileggi
            </button>
          )}
        </div>
      </div>
    </Schermo>
  )
}
