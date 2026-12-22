// Dati dal vivo di una sessione (RF-16, RNF-4), per le pagine della sessione di formatore e
// amministratore: tentativi ed eventi letti una volta e poi aggiornati con Realtime.
import { useEffect, useState } from 'react'
import { supabase } from './supabase'
import { tutteLeRighe } from './righe'
import {
  EMPTY_CATALOG,
  addEvents,
  buildCatalog,
  currentAttempt,
  upsertById,
  type Catalog,
  type LiveEvent,
} from './live'

export interface Attempt {
  id: string
  attempt_number: number
  started_at: string
  ended_at: string | null
  completion_time_ms: number | null
  points_total: number
  errors_total: number
  objectives_completed: number
  objectives_total: number | null
  end_reason: string | null
  outcome: string | null
  level: number | null
  sequence_respected: boolean | null
}

const ATTEMPT_COLUMNS =
  'id, attempt_number, started_at, ended_at, completion_time_ms, points_total, errors_total, objectives_completed, objectives_total, end_reason, outcome, level, sequence_respected'
const EVENT_COLUMNS = 'event_id, seq, type, occurred_at, attempt_id, payload'

export function useDalVivo(sessionId: string, scenarioId: string, channelName = 'dal-vivo') {
  const [attempts, setAttempts] = useState<Attempt[]>([])
  const [events, setEvents] = useState<LiveEvent[]>([])
  const [catalog, setCatalog] = useState<Catalog>(EMPTY_CATALOG)
  const [loaded, setLoaded] = useState(false)
  // Eventi arrivati dopo l'apertura della pagina: si evidenziano per un attimo.
  const [fresh, setFresh] = useState<Set<string>>(new Set())

  useEffect(() => {
    if (!sessionId || !scenarioId) return
    let current = true

    // Prima l'iscrizione a Realtime, poi la lettura: un evento arrivato nel mezzo non si perde
    // (addEvents e upsertById ignorano i doppioni).
    const channel = supabase
      .channel(`${channelName}-${sessionId}`)
      .on(
        'postgres_changes',
        { event: 'INSERT', schema: 'public', table: 'events', filter: `session_id=eq.${sessionId}` },
        (payload) => {
          const e = payload.new as LiveEvent
          setEvents((list) => addEvents(list, [e]))
          setFresh((s) => new Set(s).add(e.event_id))
        },
      )
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'attempts', filter: `session_id=eq.${sessionId}` },
        (payload) => {
          if (payload.eventType === 'DELETE') return
          setAttempts((list) => upsertById(list, payload.new as Attempt))
        },
      )
      .subscribe()

    void Promise.all([
      supabase.from('attempts').select(ATTEMPT_COLUMNS).eq('session_id', sessionId),
      tutteLeRighe((da, fino) =>
        supabase.from('events').select(EVENT_COLUMNS).eq('session_id', sessionId).order('seq', { ascending: false }).range(da, fino),
      ),
      supabase.from('scenarios_latest').select('catalog').eq('scenario_id', scenarioId).maybeSingle(),
    ]).then(([a, e, c]) => {
      if (!current) return
      setAttempts((list) => (a.data ?? []).reduce((acc, row) => upsertById(acc, row as Attempt), list))
      setEvents((list) => addEvents(list, e.data as LiveEvent[]))
      setCatalog(buildCatalog(c.data?.catalog))
      setLoaded(true)
    })

    return () => {
      current = false
      void supabase.removeChannel(channel)
    }
  }, [sessionId, scenarioId, channelName])

  const attempt = currentAttempt(attempts)
  const running = attempt !== undefined && !attempt.ended_at

  // L'orologio scorre solo mentre il tentativo è in corso.
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    if (!running) return
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [running])

  return { attempts, events, catalog, loaded, fresh, attempt, now }
}
