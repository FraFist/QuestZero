// Partita guidata (RF-48, RF-49, RF-50; contratto 0.12): un allenamento con i cartelli, senza esito.
// Non è una prova: resta fuori da percentuali, errori più frequenti, report e traguardi (RF-8).
// Funzioni pure, testate in guida.test.ts. I passi hanno l'etichetta del catalogo (RNF-14).
import type { Views } from './supabase'
import type { Catalog, LiveEvent } from './live'

export type Aiuto = Views<'attempt_helps'>

/** I nomi degli aiuti, per "kind" di help.given. */
const NOMI: Record<string, string> = {
  'simpler-text': 'Spiegazione più semplice',
  'gesture-shown': 'Gesto mostrato',
  'done-for-you': 'Passo fatto dalla guida',
  explained: 'Sbaglio spiegato',
  stopped: 'Gesto pericoloso fermato',
}
export const nomeAiuto = (kind: string | null | undefined): string => NOMI[kind ?? ''] ?? 'Aiuto della guida'

/** Codice del contratto 0.12 che non è un errore del catalogo: si voleva uscire prima di un passo. */
const USCITA_ANTICIPATA = 'uscita-anticipata'

/** Il testo di un aiuto, con lo sbaglio se c'è: "Sbaglio spiegato: Naspo aperto con la corrente". */
export function testoAiuto(kind: string | null | undefined, code: string | null | undefined, label: string | null | undefined): string {
  if (code === USCITA_ANTICIPATA) return 'Uscita fermata: mancava un passo'
  return label ? `${nomeAiuto(kind)}: ${label}` : nomeAiuto(kind)
}

/** Solo le prove fatte senza guida: le uniche che contano in numeri, report e traguardi. */
export function daSolo<T extends { guided: boolean | null }>(attempts: T[]): T[] {
  return attempts.filter((a) => !a.guided)
}

/**
 * La guida già scelta in Nuova sessione VR (RF-49): sì per uno studente che non ha mai iniziato
 * una prova, no per gli altri e per un ospite. null finché non si sa chi entra.
 */
export function guidaConsigliata(who: { guest: boolean; studentId: string }, provati: Set<string>): boolean | null {
  if (who.guest) return false
  return who.studentId ? !provati.has(who.studentId) : null
}

export interface PassoConAiuto {
  key: string
  label: string
  /** "Gesto mostrato", "Sbaglio spiegato: Naspo aperto con la corrente", senza doppioni. */
  aiuti: string[]
  /** Codici degli sbagli, per trovare la lezione da ripassare. */
  codes: string[]
}

/** I passi in cui è servito aiuto, nell'ordine in cui è arrivato. */
export function passiConAiuto(helps: Pick<Aiuto, 'attempt_id' | 'seq' | 'occurred_at' | 'kind' | 'objective_id' | 'objective_label' | 'error_code' | 'error_label'>[]): PassoConAiuto[] {
  const map = new Map<string, PassoConAiuto>()
  const sorted = [...helps].sort((a, b) => a.occurred_at.localeCompare(b.occurred_at) || a.seq - b.seq)
  for (const h of sorted) {
    const key = h.objective_id ?? ''
    const passo = map.get(key) ?? { key, label: h.objective_label ?? h.objective_id ?? 'Passo senza nome', aiuti: [], codes: [] }
    const text = testoAiuto(h.kind, h.error_code, h.error_label)
    if (!passo.aiuti.includes(text)) passo.aiuti.push(text)
    if (h.error_code && !passo.codes.includes(h.error_code)) passo.codes.push(h.error_code)
    map.set(key, passo)
  }
  return [...map.values()]
}

/** Gli help.given dal vivo nella stessa forma della vista attempt_helps. */
export function aiutiDaEventi(events: LiveEvent[], catalog: Catalog): Aiuto[] {
  const testo = (v: unknown) => (typeof v === 'string' ? v : null)
  return events
    .filter((e) => e.type === 'help.given')
    .map((e) => {
      const p = (e.payload ?? {}) as Record<string, unknown>
      const objective = testo(p.objectiveId)
      const code = testo(p.errorCode)
      return {
        event_id: e.event_id,
        session_id: '',
        attempt_id: e.attempt_id,
        occurred_at: e.occurred_at,
        seq: e.seq,
        kind: testo(p.kind),
        objective_id: objective,
        objective_label: objective && (catalog.objectives.get(objective) ?? null),
        error_code: code,
        error_label: code && (catalog.errors.get(code) ?? catalog.zones.get(code) ?? null),
      }
    })
}

/**
 * Il passo in corso, solo se è certo: null altrimenti. Il visore non lo manda; si ricava
 * dall'ultimo aiuto (dice il passo in cui è arrivato) o dall'ordine del catalogo. Una variante può
 * avere meno passi del catalogo e non si sa quale manca: se i conti non tornano non si indovina.
 */
export function passoInCorso(
  passi: { id: string; label: string; done: boolean }[],
  total: number | null,
  events: Pick<LiveEvent, 'type' | 'seq' | 'payload'>[],
): string | null {
  const mancano = passi.filter((p) => !p.done)
  const last = [...events].sort((a, b) => b.seq - a.seq).find((e) => e.type === 'help.given' || e.type === 'objective.completed')
  if (last?.type === 'help.given') {
    const id = (last.payload as { objectiveId?: unknown } | null)?.objectiveId
    const passo = mancano.find((p) => p.id === id)
    if (passo) return passo.label
  }
  if (total !== null && passi.length !== total) return null
  return mancano[0]?.label ?? null
}
