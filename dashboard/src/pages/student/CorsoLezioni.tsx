// Lezioni della classe dello studente (docs/da-fare-studente.md, punto 3, prova D "Corso"; RF-24,
// RF-25, RF-33). In alto la lezione da cui riprendere: dopo una simulazione, quella consigliata per
// gli errori. Sotto il programma in blocchi che si aprono e chiudono; a destra l'andamento e le
// lezioni consigliate. Le lezioni sono facoltative: niente scadenze né "da fare". Non si nomina
// "l'incontro": gli incontri sono tanti e il sistema non sa in quale si usa il visore.
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import type { Lesson } from '../../lib/study'
import { blocchi, circaMinuti, consigliate, lessonDoneAt } from '../../lib/classeStudente'
import { FIcona } from '../../components/formatore/FIcona'

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`

export function CorsoLezioni() {
  const { material, progress, attempts, errors, base, course, model, quiz, browserUrl } = useCorso()
  if (!material) {
    return (
      <div className="f-nul">
        <strong>Nessuna lezione</strong>
        <p>Le lezioni per prepararti compaiono qui quando vengono pubblicate.</p>
      </div>
    )
  }
  const back = course.classId ? `${base}/lezioni` : base
  const href = (l: Lesson) => lessonLink(course.scenarioId, l.id, back, course.courseId)
  const done = lessonDoneAt(material, progress)
  const cons = consigliate(material, attempts, errors, progress)
  const consIds = new Set(cons.map((l) => l.id))
  const number = new Map(material.lessons.map((l, i) => [l.id, i + 1]))
  const total = material.lessons.length
  const seen = material.lessons.filter((l) => done.has(l.id)).length
  const hero = cons[0] ?? material.lessons.find((l) => !done.has(l.id)) ?? null
  const hasQuiz = Boolean(model && model.entryQuiz.length > 0)
  const quizDone = Boolean(quiz)

  const riga = (l: Lesson) => {
    const ok = done.has(l.id)
    return (
      <li key={l.id}>
        <Link to={href(l)}>
          <FIcona name="lezione" className="f-ty" />
          <span>
            <strong>
              Lezione {number.get(l.id)}: {l.title}
            </strong>
            {consIds.has(l.id) && <span className="f-tag">Consigliata per gli errori della simulazione</span>}
          </span>
          <span className="f-du">{l.minutes ? `${l.minutes} min` : ''}</span>
          <span className={ok ? 'f-ck f-si' : 'f-ck'} role="img" aria-label={ok ? 'Seguita' : 'Non ancora seguita'}>
            {ok && <FIcona name="spunta" />}
          </span>
        </Link>
      </li>
    )
  }

  return (
    <div className="f-slz">
      <div className="f-slz-main">
        {hero ? (
          <div className="f-rh">
            <div className="f-rhc" aria-hidden="true">
              {hero.image ? <img src={hero.image} alt="" /> : <FIcona name="lezione" />}
            </div>
            <div className="f-rht">
              <h2>{hero.title}</h2>
              <p className="f-me">
                Lezione {number.get(hero.id)} di {total}
                {hero.minutes ? `, circa ${hero.minutes} minuti` : ''}
              </p>
              {hero.description && <p className="f-rhd">{hero.description}</p>}
              {consIds.has(hero.id) && <span className="f-tag">Consigliata per gli errori della simulazione</span>}
              <div className="f-rhb">
                <Link className="f-btn" to={href(hero)}>
                  Apri la lezione
                </Link>
              </div>
            </div>
          </div>
        ) : (
          <p className="f-fac">Hai seguito tutte le lezioni. Puoi riguardarle quando vuoi.</p>
        )}

        {hasQuiz && model && (
          <details className="f-mo">
            <summary>
              <span>
                <h3>Quiz d’ingresso</h3>
                <p>Per capire da dove partire, {plural(model.entryQuiz.length, 'domanda', 'domande')}</p>
              </span>
              <span className="f-cnt">{quizDone ? '1 su 1' : '0 su 1'}</span>
              <FIcona name="avanti" className="f-fr" />
            </summary>
            <ol>
              <li>
                <Link to={`${base}/quiz`}>
                  <FIcona name="quiz" className="f-ty" />
                  <span>
                    <strong>Quiz d’ingresso</strong>
                    <span className="f-tag f-tag-g">Non è un voto</span>
                  </span>
                  <span className="f-du" />
                  <span className={quizDone ? 'f-ck f-si' : 'f-ck'} role="img" aria-label={quizDone ? 'Fatto' : 'Non ancora fatto'}>
                    {quizDone && <FIcona name="spunta" />}
                  </span>
                </Link>
              </li>
            </ol>
          </details>
        )}

        {blocchi(material).map((b) => {
          const f = b.lessons.filter((l) => done.has(l.id)).length
          const m = circaMinuti(b.lessons)
          return (
            <details key={b.id} className="f-mo" open>
              <summary>
                <span>
                  <h3>{b.title}</h3>
                  <p>
                    {b.sub}, {plural(b.lessons.length, 'lezione', 'lezioni')}
                    {m ? `, ${m}` : ''}
                  </p>
                </span>
                <span className="f-cnt">
                  {f} su {b.lessons.length}
                </span>
                <FIcona name="avanti" className="f-fr" />
              </summary>
              <ol>{b.lessons.map(riga)}</ol>
            </details>
          )
        })}
      </div>

      <aside className="f-sd">
        {browserUrl && (
          <div className="f-bx">
            <h3>Allenamento da casa</h3>
            <p>Lo scenario nel browser, quante volte vuoi. Non è una prova e non cambia i tuoi risultati.</p>
            <a className="f-btn" href={browserUrl} target="_blank" rel="noopener noreferrer">
              Allenati nel browser
            </a>
          </div>
        )}
        <div className="f-bx">
          <h3>Il tuo andamento</h3>
          <div className="f-tacche" aria-hidden="true">
            {material.lessons.map((l) => (
              <i key={l.id} className={done.has(l.id) ? 'f-si' : undefined} />
            ))}
          </div>
          <p>
            <strong>
              {seen} {seen === 1 ? 'lezione' : 'lezioni'} su {total}
            </strong>{' '}
            {seen === 1 ? 'seguita' : 'seguite'}. Sono facoltative.
          </p>
          <dl>
            {circaMinuti(material.lessons) && (
              <>
                <dt>Durata</dt>
                <dd>{circaMinuti(material.lessons)}</dd>
              </>
            )}
            {hasQuiz && (
              <>
                <dt>Quiz d’ingresso</dt>
                <dd>{quiz ? `${quiz.correct_answers} su ${quiz.total_questions}` : 'Non ancora fatto'}</dd>
              </>
            )}
          </dl>
        </div>
        {cons.length > 0 && (
          <div className="f-bx">
            <h3>Consigliate per te</h3>
            <ul className="f-cpt">
              {cons.map((l) => (
                <li key={l.id}>
                  <Link to={href(l)}>
                    {l.title}
                    <span>Per gli errori della simulazione</span>
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        )}
      </aside>
    </div>
  )
}
