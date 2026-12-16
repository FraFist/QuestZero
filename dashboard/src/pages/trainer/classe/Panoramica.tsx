// Panoramica della classe (RF-31): a che punto è il gruppo con lo studio (RF-26) e con il
// visore, e cosa fare adesso. I numeri vengono dai dati già caricati dalla pagina della classe.
import { Link } from 'react-router'
import { useClasse } from './contesto'
import { setArchived } from '../../../lib/classesData'
import { summarizeStudy } from '../../../lib/study'
import { outcomeOf } from '../../../lib/results'
import { classOverview } from '../../../lib/classes'

export function Panoramica() {
  const { data, canEdit, reload } = useClasse()
  const { cls } = data
  const o = classOverview(
    data.members.map((m) => m.id),
    data.material ? (id) => summarizeStudy(data.material!, data.progress.filter((p) => p.participant_id === id)).missingBefore : null,
    data.attempts.map((a) => ({ participantId: a.participant_id, outcome: outcomeOf(a) })),
  )

  async function toggleArchive() {
    if (await setArchived(cls.id, !cls.archived_at)) reload()
  }

  return (
    <>
      <dl className="cifre-riepilogo">
        <div>
          <dt>Studenti</dt>
          <dd className="num">{o.students}</dd>
        </div>
        <div>
          <dt>Pronti per il visore</dt>
          <dd className="num">
            {o.ready === null ? '—' : o.ready}
            {o.ready !== null && <span className="misura-totale"> di {o.students}</span>}
          </dd>
        </div>
        <div>
          <dt>Hanno fatto la simulazione</dt>
          <dd className="num">
            {o.tried}
            <span className="misura-totale"> di {o.students}</span>
          </dd>
        </div>
        <div>
          <dt>Hanno superato</dt>
          <dd className="num">
            {o.passed}
            <span className="misura-totale"> di {o.students}</span>
          </dd>
        </div>
      </dl>

      <section className="carta sezione">
        <h2>Cosa fare adesso</h2>
        <ul className="prossimi-passi">
          {o.students === 0 ? (
            <li>
              Iscrivi gli studenti nella scheda{' '}
              <Link className="link" to={`/classi/${cls.id}/studenti`}>
                Studenti
              </Link>
              .
            </li>
          ) : (
            <>
              {o.ready !== null && o.ready < o.students && (
                <li>
                  {o.students - o.ready} {o.students - o.ready === 1 ? 'studente deve' : 'studenti devono'} ancora finire le
                  lezioni da fare prima del visore.
                </li>
              )}
              {o.tried < o.students && (
                <li>
                  {o.students - o.tried} {o.students - o.tried === 1 ? 'studente non ha' : 'studenti non hanno'} ancora fatto la
                  simulazione nel visore.
                </li>
              )}
              {o.tried > o.passed && (
                <li>
                  {o.tried - o.passed} {o.tried - o.passed === 1 ? 'studente non ha' : 'studenti non hanno'} ancora superato lo
                  scenario: guarda gli{' '}
                  <Link className="link" to={`/classi/${cls.id}/errori`}>
                    errori frequenti
                  </Link>{' '}
                  della classe.
                </li>
              )}
              {o.passed === o.students && (
                <li>
                  Tutti hanno superato lo scenario. Scarica il{' '}
                  <Link className="link" to={`/classi/${cls.id}/riepilogo`}>
                    riepilogo
                  </Link>{' '}
                  per il fascicolo del corso.
                </li>
              )}
            </>
          )}
        </ul>
      </section>

      {canEdit && (
        <section className="sezione">
          <h2>{cls.archived_at ? 'Classe archiviata' : 'Fine del corso'}</h2>
          <p className="muted">
            {cls.archived_at
              ? 'Non compare più tra le classi attive. Risultati e riepilogo restano consultabili.'
              : 'Quando il corso è finito archivia la classe: i risultati restano, ma non si creano più sessioni.'}
          </p>
          <div>
            <button className="btn btn-secondario" type="button" onClick={() => void toggleArchive()}>
              {cls.archived_at ? 'Riattiva la classe' : 'Archivia la classe'}
            </button>
          </div>
        </section>
      )}
    </>
  )
}
