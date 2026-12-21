// Elenco sessioni: esito dell'ultimo tentativo e sessioni dal vivo (punto 10, RF-16, RF-17).
import { describe, expect, it } from 'vitest'
import { durata, esitoDi, esitoTesto, isLive, perGiorno } from './elencoSessioni'

const fatto = { ended_at: '2026-12-21T10:00:00Z', end_reason: 'completed', outcome: 'passed' }

describe('esitoDi', () => {
  it('senza tentativi: mai iniziata', () => expect(esitoDi(undefined)).toBe('no'))
  it('superata e da ripetere dal visore (RF-8)', () => {
    expect(esitoDi(fatto)).toBe('ok')
    expect(esitoDi({ ...fatto, outcome: 'failed' })).toBe('ko')
  })
  it('abbandonata o rimasta a metà: interrotta', () => {
    expect(esitoDi({ ...fatto, end_reason: 'aborted_by_participant', outcome: null })).toBe('in')
    expect(esitoDi({ ended_at: null, end_reason: null, outcome: null })).toBe('in')
  })
})

describe('esitoTesto', () => {
  it('con gli errori solo se la prova è finita', () => {
    expect(esitoTesto('ok', 0)).toBe('Superata')
    expect(esitoTesto('ko', 1)).toBe('Da ripetere, 1 errore')
    expect(esitoTesto('ko', 3)).toBe('Da ripetere, 3 errori')
    expect(esitoTesto('in', 2)).toBe('Interrotta')
  })
})

describe('isLive', () => {
  const now = Date.parse('2026-12-21T12:00:00Z')
  it('aperta e recente', () => expect(isLive({ status: 'active', last_activity_at: '2026-12-21T11:30:00Z' }, now)).toBe(true))
  it('chiusa o ferma da più di 2 ore: no', () => {
    expect(isLive({ status: 'closed', last_activity_at: '2026-12-21T11:59:00Z' }, now)).toBe(false)
    expect(isLive({ status: 'active', last_activity_at: '2026-12-21T09:00:00Z' }, now)).toBe(false)
  })
})

describe('perGiorno', () => {
  it('divide per giorno di Roma', () => {
    const g = perGiorno([
      { createdAt: '2026-12-21T09:00:00Z' },
      { createdAt: '2026-12-21T08:00:00Z' },
      { createdAt: '2026-12-20T23:30:00Z' },
      { createdAt: '2026-12-20T10:00:00Z' },
    ])
    expect(g.map((x) => [x.day, x.items.length])).toEqual([
      ['2026-12-21', 3],
      ['2026-12-20', 1],
    ])
  })
})

describe('durata', () => {
  it('minuti e secondi, ore se serve', () => {
    expect(durata(64_000)).toBe('1:04')
    expect(durata(3_725_000)).toBe('1:02:05')
  })
})
