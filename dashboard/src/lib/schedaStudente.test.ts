import { describe, expect, it } from 'vitest'
import { daRivedere, fraseProve, prove, tempoProva } from './schedaStudente'
import type { AttemptError, AttemptOverview } from './results'

function att(id: string, over: Partial<AttemptOverview>): AttemptOverview {
  return {
    attempt_id: id, session_id: 's-' + id, scenario_id: 'sc', started_at: '2026-12-20T10:00:00Z',
    ended_at: '2026-12-20T10:03:00Z', end_reason: 'completed', outcome: 'passed', errors_total: 0,
    completion_time_ms: 161000, points_total: 90, ...over,
  } as AttemptOverview
}
const err = (code: string, label = code): AttemptError => ({ attempt_id: 'a', kind: 'error', code, label }) as AttemptError

describe('scheda dello studente (punto 17, RF-17)', () => {
  it('prove dalla più recente, con esito del visore', () => {
    const list = prove([
      att('a', { started_at: '2026-12-18T10:00:00Z', outcome: 'failed', errors_total: 3 }),
      att('b', {}),
      att('c', { started_at: '2026-12-21T10:00:00Z', ended_at: null, end_reason: null, outcome: null, completion_time_ms: null }),
      att('d', { started_at: '2026-12-10T10:00:00Z', end_reason: 'aborted_by_participant', outcome: null }),
    ])
    expect(list.map((p) => [p.attemptId, p.esito])).toEqual([
      ['c', 'on'],
      ['b', 'ok'],
      ['a', 'ko'],
      ['d', 'in'],
    ])
    expect(fraseProve(list)).toBe('4 prove: 1 superata, 1 da ripetere, 1 interrotta, 1 in corso.')
    expect(fraseProve([])).toBe('')
  })
  it('tempo in minuti o ore', () => {
    expect(tempoProva(161000)).toBe('2:41 minuti')
    expect(tempoProva(3725000)).toBe('1:02:05 ore')
    expect(tempoProva(null)).toBeNull()
  })
  it('errori da rivedere, i più frequenti', () => {
    expect(daRivedere([err('fumo', 'Ingresso nel fumo'), err('acqua'), err('fumo', 'Ingresso nel fumo')])).toEqual([
      { key: 'error:fumo', label: 'Ingresso nel fumo', volte: 2 },
      { key: 'error:acqua', label: 'acqua', volte: 1 },
    ])
  })
})
