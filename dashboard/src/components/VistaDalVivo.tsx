// Vista dal vivo di una sessione (RF-16, RNF-4): scenario, tempo trascorso, errori, punti,
// obiettivi e gli ultimi eventi, aggiornati con Realtime appena il backend salva un evento.
// Funziona anche per le sessioni chiuse: mostra com'è andata.
import { formatClock, formatDuration } from '../lib/format'
import { describeEvent, elapsedMs } from '../lib/live'
import { useDalVivo, type Attempt } from '../lib/useDalVivo'

export function VistaDalVivo({ sessionId, scenarioId, scenarioName }: { sessionId: string; scenarioId: string; scenarioName: string }) {
  const { attempts, events, catalog, loaded, fresh, attempt, now } = useDalVivo(sessionId, scenarioId)

  if (!loaded) return <p className="muted">Caricamento…</p>

  const others = attempts.filter((a) => a.id !== attempt?.id).sort((a, b) => b.attempt_number - a.attempt_number)

  return (
    <>
      <div className="dal-vivo">
        <section className="pannello-vivo" aria-labelledby="titolo-vivo">
          <div className="pannello-testa">
            <div>
              <p className="pannello-scenario">{scenarioName}</p>
              <h2 id="titolo-vivo">{attempt ? `Tentativo ${attempt.attempt_number}` : 'In attesa dello scenario'}</h2>
            </div>
            {attempt && <StatoTentativo attempt={attempt} />}
          </div>

          {attempt ? (
            <dl className="misure">
              <div>
                <dt>Tempo</dt>
                <dd className="num">{formatDuration(elapsedMs(attempt, now))}</dd>
              </div>
              <div>
                <dt>Errori</dt>
                <dd className={`num${attempt.errors_total > 0 ? ' misura-errori' : ''}`}>{attempt.errors_total}</dd>
              </div>
              <div>
                <dt>Punti</dt>
                <dd className="num">{attempt.points_total}</dd>
              </div>
              <div>
                <dt>Obiettivi</dt>
                <dd className="num">
                  {attempt.objectives_completed}
                  {attempt.objectives_total !== null && <span className="misura-totale"> di {attempt.objectives_total}</span>}
                </dd>
              </div>
            </dl>
          ) : (
            <p className="pannello-attesa">
              Il visore è collegato. Tempo, errori e punti compaiono quando lo studente inizia lo scenario, dopo la prova
              dei comandi.
            </p>
          )}
        </section>

        <section className="sezione eventi" aria-labelledby="titolo-eventi">
          <h2 id="titolo-eventi">Cosa sta succedendo</h2>
          {events.length === 0 ? (
            <p className="muted">Ancora nessun evento dal visore.</p>
          ) : (
            <ol className="elenco-eventi" aria-live="polite">
              {events.map((e) => {
                const d = describeEvent(e, catalog)
                return (
                  <li key={e.event_id} className={`evento evento-${d.tone}${fresh.has(e.event_id) ? ' evento-nuovo' : ''}`}>
                    <time className="num muted" dateTime={e.occurred_at}>
                      {formatClock(e.occurred_at)}
                    </time>
                    <span className="evento-testo">{d.text}</span>
                    {d.points ? <span className="evento-punti num">+{d.points}</span> : null}
                  </li>
                )
              })}
            </ol>
          )}
        </section>
      </div>

      {others.length > 0 && (
        <section className="sezione">
          <h2>Tentativi precedenti</h2>
          <div className="tabella-contenitore">
            <table className="tabella">
              <thead>
                <tr>
                  <th scope="col">Tentativo</th>
                  <th scope="col">Esito</th>
                  <th scope="col" className="num">Tempo</th>
                  <th scope="col" className="num">Errori</th>
                  <th scope="col" className="num">Punti</th>
                </tr>
              </thead>
              <tbody>
                {others.map((a) => (
                  <tr key={a.id}>
                    <td>{a.attempt_number}</td>
                    <td>
                      <StatoTentativo attempt={a} />
                    </td>
                    <td className="num">{formatDuration(elapsedMs(a, now))}</td>
                    <td className="num">{a.errors_total}</td>
                    <td className="num">{a.points_total}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </>
  )
}

function StatoTentativo({ attempt }: { attempt: Attempt }) {
  if (!attempt.ended_at) {
    return (
      <span className="esito esito-dal-vivo">
        In corso
      </span>
    )
  }
  if (attempt.end_reason === 'aborted_by_participant') return <span className="esito esito-neutro">Interrotto</span>
  if (attempt.outcome === null) return <span className="esito esito-neutro">Con la guida, completato</span>
  return attempt.outcome === 'passed' ? (
    <span className="esito esito-superato">Superato</span>
  ) : (
    <span className="esito esito-non-superato">Non superato</span>
  )
}
