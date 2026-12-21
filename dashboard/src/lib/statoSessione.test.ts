// Stato della pagina di una sessione (RF-11, RF-16, RF-23): esito dell'ultimo tentativo.
import { describe, expect, it } from 'vitest'
import { frasErrori, maxErrorsOf, obiettivi, statoDi } from './statoSessione'

const base = { id: 'a', attempt_number: 1, started_at: '2026-12-21T10:00:00Z', completion_time_ms: null }
const finito = { ...base, ended_at: '2026-12-21T10:02:00Z', end_reason: 'completed', outcome: 'passed' }

describe('statoDi', () => {
  it('prima del visore e dopo l\'abbinamento', () => {
    expect(statoDi('waiting', undefined)).toBe('codice')
    expect(statoDi('active', undefined)).toBe('collegato')
  })
  it('chiusa senza tentativi: annullata', () => expect(statoDi('closed', undefined)).toBe('annullata'))
  it('in corso', () => expect(statoDi('active', { ...base, ended_at: null, end_reason: null, outcome: null })).toBe('viva'))
  it('chiusa a metà tentativo: interrotta', () =>
    expect(statoDi('closed', { ...base, ended_at: null, end_reason: null, outcome: null })).toBe('in'))
  it('esito del visore (RF-8)', () => {
    expect(statoDi('active', finito)).toBe('ok')
    expect(statoDi('closed', { ...finito, outcome: 'failed' })).toBe('ko')
    expect(statoDi('closed', { ...finito, end_reason: 'aborted_by_participant', outcome: null })).toBe('in')
  })
})

describe('maxErrorsOf', () => {
  it('dal criterio del catalogo', () => {
    expect(maxErrorsOf({ passCriteria: { maxErrors: 2 } })).toBe(2)
    expect(maxErrorsOf({})).toBeNull()
    expect(maxErrorsOf(null)).toBeNull()
  })
})

describe('obiettivi e frasi', () => {
  it('ordine del catalogo, raggiunti segnati', () => {
    const o = obiettivi(new Map([['allarme', "Dare l'allarme"], ['estintore', "Raggiungere l'estintore"]]), new Set(['estintore']))
    expect(o.map((x) => x.done)).toEqual([false, true])
  })
  it('errori con il massimo', () => {
    expect(frasErrori(3, 2)).toBe('3 errori, il massimo è 2.')
    expect(frasErrori(1, null)).toBe('1 errore.')
  })
})
