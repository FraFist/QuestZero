// Stato della pagina di una sessione (RF-11, RF-16, RF-23): esito dell'ultimo tentativo.
import { buildCatalog } from './live'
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
  const catalog = buildCatalog({
    objectives: [
      { id: 'allarme', label: "Dare l'allarme" },
      { id: 'estintore', label: "Raggiungere l'estintore" },
      { id: 'uscita', label: 'Uscire' },
    ],
    situations: [{ id: 'evacuare', label: 'Evacuare', objectives: ['uscita', 'allarme'] }],
  })
  it('ordine del catalogo, raggiunti segnati', () => {
    const o = obiettivi(catalog, new Set(['estintore']))
    expect(o.map((x) => [x.id, x.done])).toEqual([['allarme', false], ['estintore', true], ['uscita', false]])
  })
  it('RF-37: solo gli obiettivi dello scenario giocato, nel suo ordine', () => {
    expect(obiettivi(catalog, new Set(), 'evacuare').map((x) => x.id)).toEqual(['uscita', 'allarme'])
    expect(obiettivi(catalog, new Set(), 'sconosciuto')).toHaveLength(3)
  })
  it('un obiettivo raggiunto si vede anche se non era previsto', () => {
    expect(obiettivi(catalog, new Set(['estintore', 'nuovo']), 'evacuare').map((x) => x.label)).toEqual([
      'Uscire', "Dare l'allarme", "Raggiungere l'estintore", 'nuovo',
    ])
  })
  it('a prova finita, se il visore li conta tutti fatti, non restano obiettivi mancanti', () => {
    expect(obiettivi(catalog, new Set(['allarme', 'uscita']), null, 2).map((x) => x.id)).toEqual(['allarme', 'uscita'])
    expect(obiettivi(catalog, new Set(['allarme']), null, 2)).toHaveLength(3)
  })
  it('RF-14: con un errore critico la frase lo dice per primo', () => {
    expect(frasErrori(1, 2, 1)).toBe('Un errore critico: basta quello per ripetere la prova.')
    expect(frasErrori(4, 2, 2)).toContain('2 errori critici')
    expect(frasErrori(1, 2, 0)).toBe('1 errore, il massimo è 2.')
  })
  it('errori con il massimo', () => {
    expect(frasErrori(3, 2)).toBe('3 errori, il massimo è 2.')
    expect(frasErrori(1, null)).toBe('1 errore.')
  })
})
