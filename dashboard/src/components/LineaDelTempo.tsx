// Debriefing di un tentativo (RF-27): barra con gli eventi nel tempo e, sotto, l'elenco in ordine
// con il minuto e il secondo dall'inizio. Gli errori sono in rosso. Si carica quando si apre.
import { useEffect, useState } from 'react'
import { supabase } from '../lib/supabase'
import { buildCatalog, type LiveEvent } from '../lib/live'
import { buildTimeline, type Timeline } from '../lib/timeline'
import { formatDuration } from '../lib/format'

export function LineaDelTempo({
  attemptId,
  scenarioId,
  scenarioVersion,
  startedAt,
}: {
  attemptId: string
  scenarioId: string
  scenarioVersion: string
  startedAt: string
}) {
  const [timeline, setTimeline] = useState<Timeline | null | 'errore'>(null)

  useEffect(() => {
    let current = true
    void (async () => {
      const [events, exact, latest] = await Promise.all([
        supabase.from('events').select('event_id, seq, type, occurred_at, attempt_id, payload').eq('attempt_id', attemptId),
        supabase.from('scenarios').select('catalog').eq('scenario_id', scenarioId).eq('version', scenarioVersion).maybeSingle(),
        supabase.from('scenarios_latest').select('catalog').eq('scenario_id', scenarioId).maybeSingle(),
      ])
      if (!current) return
      if (events.error) {
        setTimeline('errore')
        return
      }
      const catalog = buildCatalog(exact.data?.catalog ?? latest.data?.catalog)
      setTimeline(buildTimeline((events.data ?? []) as LiveEvent[], catalog, startedAt))
    })()
    return () => {
      current = false
    }
  }, [attemptId, scenarioId, scenarioVersion, startedAt])

  if (timeline === null) return <p className="muted">Caricamento…</p>
  if (timeline === 'errore') return <p className="muted">Eventi non caricati: riprova più tardi.</p>
  if (timeline.items.length === 0) return <p className="muted">Nessun evento registrato per questo tentativo.</p>

  return (
    <div className="linea-tempo">
      <p className="linea-riassunto">
        {timeline.errors === 0
          ? 'Nessun errore in questo tentativo.'
          : `${timeline.errors} ${timeline.errors === 1 ? 'errore' : 'errori'}, il primo a ${formatDuration(timeline.firstErrorMs ?? 0)} dall'inizio.${timeline.criticalErrors ? ` ${timeline.criticalErrors === 1 ? 'Uno è critico' : `${timeline.criticalErrors} sono critici`}: basta un errore critico per ripetere la prova.` : ''}`}
      </p>
      <div className="linea-barra" aria-hidden="true">
        {timeline.items.map((i) => (
          <span key={i.key} className={`linea-punto tono-${i.tone}`} style={{ left: `${i.position}%` }} title={i.text} />
        ))}
      </div>
      <ol className="linea-eventi">
        {timeline.items.map((i) => (
          <li key={i.key} className={`tono-${i.tone}`}>
            <span className="num muted linea-ora">{formatDuration(i.offsetMs)}</span>
            <span>
              {i.text}
              {i.points ? <span className="muted"> (+{i.points} punti)</span> : null}
            </span>
          </li>
        ))}
      </ol>
    </div>
  )
}
