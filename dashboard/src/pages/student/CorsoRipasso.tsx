// Ripasso (RF-25): dopo la simulazione nel visore, le lezioni che spiegano gli errori commessi
// nell'ultimo tentativo del corso. La prova pratica resta nel visore, in presenza.
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import { formatDateTime } from '../../lib/format'

export function CorsoRipasso() {
  const { review, base, attempts, course } = useCorso()

  if (attempts.length === 0 || !review) {
    return (
      <section className="carta vuoto">
        <h2>Niente da ripassare per ora</h2>
        <p>
          {attempts.length === 0
            ? 'Dopo la simulazione nel visore qui trovi le lezioni sugli errori che hai commesso.'
            : 'La simulazione non è ancora conclusa: il ripasso compare quando finisce.'}
        </p>
      </section>
    )
  }
  if (review.items.length === 0) {
    return (
      <section className="carta vuoto">
        <h2>Nessun errore da ripassare</h2>
        <p>Nella simulazione del {formatDateTime(review.at)} non hai commesso errori collegati alle lezioni.</p>
      </section>
    )
  }
  return (
    <section className="carta ripasso" aria-labelledby="titolo-ripasso">
      <h2 id="titolo-ripasso">Da ripassare dopo la tua ultima simulazione</h2>
      <p className="muted">
        Simulazione del {formatDateTime(review.at)}. Queste lezioni spiegano gli errori che hai commesso.
      </p>
      <ul className="elenco-lezioni">
        {review.items.map((r) => (
          <li key={r.lesson.id}>
            <Link className="lezione-riga" to={lessonLink(course.scenarioId, r.lesson.id, `${base}/ripasso`)}>
              <span className="lezione-titolo">{r.lesson.title}</span>
              <span className="muted">Errori collegati: {r.reasons.join(', ')}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
}
