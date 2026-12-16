// Lezioni del corso (RF-24, RF-25): in alto il ripasso degli errori dell'ultima simulazione,
// sotto tutte le lezioni, da fare prima del visore e di approfondimento.
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import { formatDateTime } from '../../lib/format'
import { Materiale } from '../../components/Materiale'

export function CorsoLezioni() {
  const { material, progress, review, base, course } = useCorso()
  const back = `${base}/lezioni`
  if (!material) {
    return (
      <section className="carta vuoto">
        <h2>Nessun materiale di studio</h2>
        <p>Le lezioni per prepararti compaiono qui quando vengono pubblicate.</p>
      </section>
    )
  }
  return (
    <>
      {review && review.items.length > 0 && (
        <section className="carta ripasso" aria-labelledby="titolo-ripasso">
          <h2 id="titolo-ripasso">Da ripassare dopo la tua ultima simulazione</h2>
          <p className="muted">
            Simulazione del {formatDateTime(review.at)}. Queste lezioni spiegano gli errori che hai commesso.
          </p>
          <ul className="elenco-lezioni">
            {review.items.map((r) => (
              <li key={r.lesson.id}>
                <Link className="lezione-riga" to={lessonLink(course.scenarioId, r.lesson.id, back, course.courseId)}>
                  <span className="lezione-titolo">{r.lesson.title}</span>
                  <span className="muted">Errori collegati: {r.reasons.join(', ')}</span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}
      <Materiale material={material} progress={progress} back={back} courseId={course.courseId} />
    </>
  )
}
