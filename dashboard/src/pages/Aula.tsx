// Vista per l'aula (RF-28): la sessione in corso da proiettare mentre lo studente è nel visore.
// Caratteri grandi, a tutto schermo, SENZA dati personali: niente codice studente, solo
// scenario, tempo, errori, punti, obiettivi e gli ultimi eventi. Si apre dalla pagina della
// sessione (formatore o amministratore) in una nuova scheda; la RLS vale come sempre.
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { supabase } from '../lib/supabase'
import { loadScenarioNames } from '../lib/sessions'
import { describeEvent, elapsedMs } from '../lib/live'
import { useDalVivo } from '../lib/useDalVivo'
import { formatDuration } from '../lib/format'
import simbolo from '../assets/questzero-simbolo-bianco.svg'

export function Aula() {
  const { id = '' } = useParams()
  const [session, setSession] = useState<{ scenarioId: string; scenarioName: string } | null | undefined>(undefined)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase.from('sessions').select('scenario_id').eq('id', id).maybeSingle(),
      loadScenarioNames(),
    ]).then(([res, names]) => {
      if (!current) return
      setSession(res.data ? { scenarioId: res.data.scenario_id, scenarioName: names.get(res.data.scenario_id) ?? res.data.scenario_id } : null)
    })
    return () => {
      current = false
    }
  }, [id])

  if (session === undefined) return <div className="aula aula-attesa">Caricamento…</div>
  if (session === null) {
    return (
      <div className="aula aula-attesa">
        <p>Sessione non trovata.</p>
        <Link className="btn btn-barra" to="/">
          Torna alla dashboard
        </Link>
      </div>
    )
  }
  return <Proiezione sessionId={id} {...session} />
}

function Proiezione({ sessionId, scenarioId, scenarioName }: { sessionId: string; scenarioId: string; scenarioName: string }) {
  const { events, catalog, loaded, fresh, attempt, now } = useDalVivo(sessionId, scenarioId, 'aula')
  const recent = events.filter((e) => e.type !== 'privacy.accepted').slice(0, 5)

  function fullscreen() {
    if (document.fullscreenElement) void document.exitFullscreen()
    else void document.documentElement.requestFullscreen?.()
  }

  return (
    <div className="aula">
      <header className="aula-testa">
        <img src={simbolo} alt="" className="aula-simbolo" />
        <div>
          <p className="aula-scenario">{scenarioName}</p>
          <h1>{attempt ? <StatoAula attempt={attempt} /> : 'In attesa dell’inizio'}</h1>
        </div>
        <div className="aula-comandi">
          <button className="btn btn-barra" type="button" onClick={fullscreen}>
            Schermo intero
          </button>
          <Link className="btn btn-barra" to={`/sessioni/${sessionId}`}>
            Esci
          </Link>
        </div>
      </header>

      {!loaded ? (
        <p className="aula-attesa">Caricamento…</p>
      ) : !attempt ? (
        <p className="aula-attesa">Lo scenario parte dopo la prova dei comandi nel visore.</p>
      ) : (
        <>
          <dl className="aula-misure">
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
          <ol className="aula-eventi" aria-live="polite">
            {recent.map((e) => {
              const d = describeEvent(e, catalog)
              return (
                <li key={e.event_id} className={`evento-${d.tone}${fresh.has(e.event_id) ? ' evento-nuovo' : ''}`}>
                  {d.text}
                  {d.points ? <span className="aula-punti num"> +{d.points}</span> : null}
                </li>
              )
            })}
          </ol>
        </>
      )}
    </div>
  )
}

function StatoAula({ attempt }: { attempt: { attempt_number: number; ended_at: string | null; end_reason: string | null; outcome: string | null } }) {
  if (!attempt.ended_at) return <>Tentativo {attempt.attempt_number} in corso</>
  if (attempt.end_reason === 'aborted_by_participant') return <>Tentativo {attempt.attempt_number} interrotto</>
  return <>Tentativo {attempt.attempt_number}: {attempt.outcome === 'passed' ? 'superato' : 'non superato'}</>
}
