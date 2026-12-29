// Dati dal vivo di una sessione (RF-16, RNF-4), per le pagine della sessione di formatore e
// amministratore: tentativi ed eventi letti una volta e poi aggiornati con Realtime.
import { useEffect, useState } from 'react'
import { supabase } from './supabase'
import { maxErrorsOf } from './statoSessione'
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
  /** Errori critici secondo il visore, a prova finita; null se non li manda. */
  critical_errors: number | null
  situation_id: string | null
  /** Partita guidata (RF-50): aiuti al posto di errori e punti, nessun esito. */
  guided: boolean
  helps_total: number
  scenario_version: string
}

interface Catalogo {
  catalog: Catalog
  maxErrors: number | null
}
const leggiCatalogo = (json: unknown): Catalogo => ({ catalog: buildCatalog(json), maxErrors: maxErrorsOf(json) })
const NESSUN_CATALOGO = { latest: { catalog: EMPTY_CATALOG, maxErrors: null }, byVersion: new Map<string, Catalogo>() }

const ATTEMPT_COLUMNS =
  'id, attempt_number, started_at, ended_at, completion_time_ms, points_total, errors_total, objectives_completed, objectives_total, end_reason, outcome, level, sequence_respected, critical_errors, situation_id, scenario_version, guided, helps_total'
const EVENT_COLUMNS = 'event_id, seq, type, occurred_at, attempt_id, payload'

export function useDalVivo(sessionId: string, scenarioId: string, channelName = 'dal-vivo') {
  const [attempts, setAttempts] = useState<Attempt[]>([])
  const [events, setEvents] = useState<LiveEvent[]>([])
  const [catalogs, setCatalogs] = useState<{ latest: Catalogo; byVersion: Map<string, Catalogo> }>(NESSUN_CATALOGO)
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
      supabase.from('scenarios').select('version, catalog').eq('scenario_id', scenarioId).order('published_at', { ascending: false }),
    ]).then(([a, e, c]) => {
      if (!current) return
      setAttempts((list) => (a.data ?? []).reduce((acc, row) => upsertById(acc, row as Attempt), list))
      setEvents((list) => addEvents(list, e.data as LiveEvent[]))
      const list = (c.data ?? []).map((r) => [r.version, leggiCatalogo(r.catalog)] as const)
      setCatalogs({ latest: list[0]?.[1] ?? NESSUN_CATALOGO.latest, byVersion: new Map(list) })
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

  // Etichette e criteri della versione giocata; se non è pubblicata, dell'ultima.
  const { catalog, maxErrors } = (attempt && catalogs.byVersion.get(attempt.scenario_version)) ?? catalogs.latest

  return { attempts, events, catalog, maxErrors, loaded, fresh, attempt, now }
}
