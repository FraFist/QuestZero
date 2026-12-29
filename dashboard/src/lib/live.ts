// Vista dal vivo (RF-16): dagli eventi e dai tentativi al testo che vede il formatore.
// Funzioni pure, testate in live.test.ts. Le etichette arrivano SEMPRE dal catalogo dello scenario
// nel database (RNF-14): la dashboard non ne contiene; un codice sconosciuto si mostra così com'è.
import { nomeAiuto } from './guida'

export interface Catalog {
  objectives: Map<string, string>
  choices: Map<string, string>
  errors: Map<string, string>
  zones: Map<string, string>
  /** Situazioni dello scenario (RF-37), da "situations" del catalogo. */
  situations: Map<string, string>
  /** Etichette delle opzioni, chiave "scelta/opzione"; un'opzione senza etichetta si mostra col suo codice. */
  options: Map<string, string>
  /** Errori e zone critici: da soli fanno ripetere la prova (RF-14). */
  critical: { errors: Set<string>; zones: Set<string> }
  /** Obiettivi previsti da ogni situazione, se il catalogo li elenca ("situations[].objectives"). */
  situationObjectives: Map<string, string[]>
}

type Json = unknown

function labelMap(list: Json, key: 'id' | 'code'): Map<string, string> {
  const map = new Map<string, string>()
  if (!Array.isArray(list)) return map
  for (const item of list) {
    if (item && typeof item === 'object') {
      const k = (item as Record<string, unknown>)[key]
      const label = (item as Record<string, unknown>).label
      if (typeof k === 'string' && typeof label === 'string') map.set(k, label)
    }
  }
  return map
}

type Voce = Record<string, unknown>
const voci = (list: Json): Voce[] =>
  Array.isArray(list) ? list.filter((x): x is Voce => Boolean(x) && typeof x === 'object') : []

/** Codici con "critical": true. */
function criticalSet(list: Json, key: 'id' | 'code'): Set<string> {
  return new Set(voci(list).flatMap((v) => (v.critical === true && typeof v[key] === 'string' ? [v[key]] : [])))
}

/** Un'opzione è un codice, oppure { id, label }. */
function optionLabels(choices: Json): Map<string, string> {
  const map = new Map<string, string>()
  for (const c of voci(choices)) {
    for (const o of voci(c.options)) {
      if (typeof o.id === 'string' && typeof o.label === 'string') map.set(`${String(c.id)}/${o.id}`, o.label)
    }
  }
  return map
}

function objectivesBySituation(situations: Json): Map<string, string[]> {
  return new Map(
    voci(situations).flatMap((s) =>
      typeof s.id === 'string' && Array.isArray(s.objectives)
        ? [[s.id, s.objectives.filter((x): x is string => typeof x === 'string')] as const]
        : [],
    ),
  )
}

/** Catalogo JSON (tabella scenarios) → mappe codice → etichetta. Tollera campi mancanti. */
export function buildCatalog(catalog: Json): Catalog {
  const c = (catalog && typeof catalog === 'object' ? catalog : {}) as Record<string, Json>
  return {
    objectives: labelMap(c.objectives, 'id'),
    choices: labelMap(c.choices, 'id'),
    errors: labelMap(c.errors, 'code'),
    zones: labelMap(c.zones, 'id'),
    situations: labelMap(c.situations, 'id'),
    options: optionLabels(c.choices),
    critical: { errors: criticalSet(c.errors, 'code'), zones: criticalSet(c.zones, 'id') },
    situationObjectives: objectivesBySituation(c.situations),
  }
}

export const EMPTY_CATALOG: Catalog = buildCatalog({})

export interface LiveEvent {
  event_id: string
  seq: number
  type: string
  occurred_at: string
  attempt_id: string | null
  payload: Json
}

export type EventTone = 'ok' | 'errore' | 'info'

export interface EventDescription {
  text: string
  tone: EventTone
  /** Punti guadagnati con questo evento, se ce ne sono. */
  points?: number
  /** Errore critico: da solo fa ripetere la prova (RF-14). */
  critical?: boolean
}

function str(payload: Json, key: string): string | undefined {
  const v = payload && typeof payload === 'object' ? (payload as Record<string, unknown>)[key] : undefined
  return typeof v === 'string' ? v : undefined
}
function num(payload: Json, key: string): number | undefined {
  const v = payload && typeof payload === 'object' ? (payload as Record<string, unknown>)[key] : undefined
  return typeof v === 'number' ? v : undefined
}

/** "critical" mandato dal visore (contratto 0.10); se manca decide il catalogo. */
const flagged = (payload: Json): boolean => (payload as Record<string, unknown> | null)?.critical === true

/** Un evento del visore → frase per il formatore. */
export function describeEvent(e: LiveEvent, catalog: Catalog): EventDescription {
  const p = e.payload
  const label = (map: Map<string, string>, code: string | undefined) => (code ? (map.get(code) ?? code) : '—')
  switch (e.type) {
    case 'privacy.accepted':
      return { text: 'Informativa privacy accettata nel visore', tone: 'info' }
    case 'scenario.started': {
      // Situazione e variante giocate (RF-37): la variante non ha etichetta, si mostra il codice.
      const situation = str(p, 'situationId')
      const variant = str(p, 'variantId')
      const details = [situation && label(catalog.situations, situation), variant && `variante ${variant}`]
        .filter(Boolean)
        .join(', ')
      const guided = (p as Record<string, unknown> | null)?.guided === true
      const text = `Tentativo ${num(p, 'attemptNumber') ?? ''} iniziato${guided ? ' con la guida' : ''}`.replace('  ', ' ')
      return { text: details ? `${text}: ${details}` : text, tone: 'info' }
    }
    case 'objective.completed': {
      const done = num(p, 'objectivesCompleted')
      const total = num(p, 'objectivesTotal')
      const progress = done !== undefined && total !== undefined ? ` (${done} di ${total})` : ''
      return {
        text: `Obiettivo raggiunto: ${label(catalog.objectives, str(p, 'objectiveId'))}${progress}`,
        tone: 'ok',
        points: num(p, 'pointsAwarded'),
      }
    }
    case 'choice.made': {
      const correct = (p as Record<string, unknown> | null)?.correct === true
      const optionId = str(p, 'optionId')
      const option = optionId && (catalog.options.get(`${str(p, 'choiceId') ?? ''}/${optionId}`) ?? optionId)
      return {
        text: `${correct ? 'Scelta corretta' : 'Scelta sbagliata'}: ${label(catalog.choices, str(p, 'choiceId'))}${option ? `, ${option}` : ''}`,
        tone: correct ? 'ok' : 'errore',
        points: correct ? num(p, 'pointsAwarded') : undefined,
      }
    }
    case 'error.committed': {
      const code = str(p, 'errorCode')
      const critical = flagged(p) || (code !== undefined && catalog.critical.errors.has(code))
      return { text: `${critical ? 'Errore critico' : 'Errore'}: ${label(catalog.errors, code)}`, tone: 'errore', critical }
    }
    case 'safety_distance.violated': {
      const zone = str(p, 'zoneId')
      const critical = flagged(p) || (zone !== undefined && catalog.critical.zones.has(zone))
      return {
        text: `${critical ? 'Errore critico, entrato' : 'Entrato'} in zona di pericolo: ${label(catalog.zones, zone)}`,
        tone: 'errore',
        critical,
      }
    }
    case 'help.given': {
      // Aiuto della guida (RF-50): non è un errore, quindi niente rosso.
      const code = str(p, 'errorCode')
      const error = code && (catalog.errors.get(code) ?? catalog.zones.get(code))
      return {
        text: `${nomeAiuto(str(p, 'kind'))}${error ? `, ${error}` : ''}: ${label(catalog.objectives, str(p, 'objectiveId'))}`,
        tone: 'info',
      }
    }
    case 'scenario.ended': {
      const reason = str(p, 'reason')
      if (reason === 'aborted_by_participant') return { text: 'Scenario interrotto dallo studente', tone: 'info' }
      const outcome = str(p, 'outcome')
      return {
        text: `Scenario completato: ${outcome === 'passed' ? 'superato' : outcome === 'failed' ? 'non superato' : 'con la guida, senza esito'}`,
        tone: outcome === 'passed' ? 'ok' : outcome === 'failed' ? 'errore' : 'info',
      }
    }
    default:
      return { text: e.type, tone: 'info' }
  }
}

export interface LiveAttempt {
  id: string
  attempt_number: number
  started_at: string
  ended_at: string | null
  completion_time_ms: number | null
}

/**
 * Tempo trascorso del tentativo (RF-16). Finito: il tempo calcolato dal visore, altrimenti
 * fine meno inizio. In corso: adesso meno l'inizio (ora del visore; mai negativo).
 */
export function elapsedMs(attempt: LiveAttempt, now: number): number {
  if (attempt.ended_at) {
    return attempt.completion_time_ms ?? Math.max(0, Date.parse(attempt.ended_at) - Date.parse(attempt.started_at))
  }
  return Math.max(0, now - Date.parse(attempt.started_at))
}

/** Il tentativo da mostrare: quello con il numero più alto. */
export function currentAttempt<T extends LiveAttempt>(attempts: T[]): T | undefined {
  return attempts.reduce<T | undefined>((best, a) => (!best || a.attempt_number > best.attempt_number ? a : best), undefined)
}

/** Aggiunge o sostituisce una riga per id (aggiornamenti Realtime), senza doppioni. */
export function upsertById<T extends { id: string }>(list: T[], row: T): T[] {
  const i = list.findIndex((x) => x.id === row.id)
  if (i === -1) return [...list, row]
  const copy = list.slice()
  copy[i] = { ...copy[i], ...row }
  return copy
}

/**
 * Aggiunge eventi all'elenco (più recente prima), senza doppioni. Nessun limite: gli obiettivi
 * raggiunti si leggono da qui, e tagliando i più vecchi tornerebbero "non ancora raggiunti" (RF-16).
 */
export function addEvents(list: LiveEvent[], nuovi: LiveEvent[]): LiveEvent[] {
  const visti = new Set(list.map((x) => x.event_id))
  const mancanti = nuovi.filter((e) => !visti.has(e.event_id))
  return mancanti.length === 0 ? list : [...mancanti, ...list].sort((a, b) => b.seq - a.seq)
}
