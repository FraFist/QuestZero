// Linea del tempo di un tentativo per il debriefing (RF-27): ogni evento con il momento in cui
// è avvenuto, contato dall'inizio del tentativo. Funzioni pure, testate in timeline.test.ts.
// Le frasi sono quelle della vista dal vivo (describeEvent), con le etichette del catalogo.
import { describeEvent, type Catalog, type EventTone, type LiveEvent } from './live'

export interface TimelineItem {
  key: string
  /** Millisecondi dall'inizio del tentativo (mai negativi). */
  offsetMs: number
  text: string
  tone: EventTone
  points?: number
  critical?: boolean
  /** Posizione sulla barra, da 0 a 100. */
  position: number
}

export interface Timeline {
  items: TimelineItem[]
  durationMs: number
  errors: number
  /** Quanti di questi sono critici secondo il catalogo. */
  criticalErrors: number
  /** Momento del primo errore, null se non ce ne sono. */
  firstErrorMs: number | null
}

const ERROR_TYPES = new Set(['error.committed', 'safety_distance.violated'])

/** Eventi del tentativo (in qualsiasi ordine) → linea del tempo in ordine di seq. */
export function buildTimeline(events: LiveEvent[], catalog: Catalog, startedAt: string): Timeline {
  const start = Date.parse(startedAt)
  const sorted = [...events].filter((e) => e.type !== 'privacy.accepted').sort((a, b) => a.seq - b.seq)
  const offsets = sorted.map((e) => Math.max(0, Date.parse(e.occurred_at) - start))
  const durationMs = offsets.length ? Math.max(...offsets) : 0
  const items = sorted.map((e, i) => {
    const d = describeEvent(e, catalog)
    return {
      key: e.event_id,
      offsetMs: offsets[i],
      text: d.text,
      tone: d.tone,
      points: d.points,
      critical: d.critical,
      position: durationMs > 0 ? Math.round((offsets[i] / durationMs) * 1000) / 10 : 0,
    }
  })
  // Errori = errori ed ingressi in zona di pericolo, come nei conteggi del visore. Una scelta
  // sbagliata arriva sempre insieme al suo error.committed: contarla sarebbe un doppione.
  const errorItems = items.filter((_, i) => ERROR_TYPES.has(sorted[i].type))
  return {
    items,
    durationMs,
    errors: errorItems.length,
    criticalErrors: errorItems.filter((i) => i.critical).length,
    firstErrorMs: errorItems.length ? errorItems[0].offsetMs : null,
  }
}
