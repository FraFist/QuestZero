// Test della linea del tempo del debriefing (RF-27).
import { describe, expect, it } from 'vitest'
import { buildCatalog, type LiveEvent } from './live'
import { buildTimeline } from './timeline'

const catalog = buildCatalog({ errors: [{ code: 'acqua', label: 'Acqua su quadro' }], zones: [{ id: 'fumo', label: 'Fumo denso' }] })

function ev(seq: number, type: string, at: string, payload: object = {}): LiveEvent {
  return { event_id: `e${seq}`, seq, type, occurred_at: at, attempt_id: 'a', payload }
}

describe('buildTimeline (RF-27)', () => {
  const events = [
    ev(4, 'scenario.ended', '2026-12-16T10:02:00Z', { reason: 'completed', outcome: 'failed' }),
    ev(2, 'error.committed', '2026-12-16T10:00:30Z', { errorCode: 'acqua' }),
    ev(1, 'scenario.started', '2026-12-16T10:00:00Z', { attemptNumber: 1 }),
    ev(3, 'safety_distance.violated', '2026-12-16T10:01:00Z', { zoneId: 'fumo' }),
    ev(5, 'choice.made', '2026-12-16T10:00:30Z', { choiceId: 'x', correct: false }),
    ev(0, 'privacy.accepted', '2026-12-16T09:59:00Z'),
  ]
  const t = buildTimeline(events, catalog, '2026-12-16T10:00:00Z')

  it('mette gli eventi in ordine e calcola il momento dall’inizio', () => {
    expect(t.items.map((i) => i.offsetMs)).toEqual([0, 30000, 60000, 120000, 30000])
    expect(t.items[1].text).toBe('Errore: Acqua su quadro')
    expect(t.durationMs).toBe(120000)
  })

  it('conta errori e zone, non la scelta sbagliata (doppione) né l’esito finale', () => {
    expect(t.errors).toBe(2)
    expect(t.firstErrorMs).toBe(30000)
  })

  it('posiziona gli eventi sulla barra da 0 a 100', () => {
    expect(t.items.map((i) => i.position)).toEqual([0, 25, 50, 100, 25])
  })

  it('senza eventi: linea vuota', () => {
    expect(buildTimeline([], catalog, '2026-12-16T10:00:00Z')).toEqual({ items: [], durationMs: 0, errors: 0, criticalErrors: 0, firstErrorMs: null })
  })
})
