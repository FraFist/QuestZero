import { describe, expect, it } from 'vitest'
import { countText, groupBars, toBars } from './frequent'

describe('toBars (RF-18: errori e zone contati insieme)', () => {
  const rows = [
    { kind: 'zone', code: 'zona-fumo-denso', label: 'Zona di fumo denso', occurrences: 3, sessions: 2 },
    { kind: 'error', code: 'estintore-acqua', label: 'Acqua su incendio elettrico', occurrences: 6, sessions: 4 },
    { kind: 'error', code: 'codice-nuovo', label: null, occurrences: 3, sessions: 1 },
  ]

  it('ordina dal più frequente, a parità in ordine alfabetico', () => {
    expect(toBars(rows).map((b) => b.text)).toEqual(['Acqua su incendio elettrico', 'codice-nuovo', 'Zona di fumo denso'])
  })

  it('la barra più lunga vale 1, le altre in proporzione', () => {
    expect(toBars(rows).map((b) => b.share)).toEqual([1, 0.5, 0.5])
  })

  it('distingue errori e zone; senza etichetta usa il codice', () => {
    const bars = toBars(rows)
    expect(bars.find((b) => b.text === 'Zona di fumo denso')?.kind).toBe('zona')
    expect(bars.find((b) => b.text === 'codice-nuovo')?.kind).toBe('errore')
  })

  it('nessun dato: nessuna barra', () => {
    expect(toBars([])).toEqual([])
  })
})

describe('countText', () => {
  it('singolare e plurale', () => {
    expect(countText(1, 1)).toBe('1 volta in 1 sessione')
    expect(countText(12, 5)).toBe('12 volte in 5 sessioni')
  })
})

describe('groupBars (RF-31: errori della classe)', () => {
  it('conta volte e studenti diversi, solo sui tentativi del gruppo', () => {
    const attempts = [
      { attempt_id: 't1', participant_id: 'a' },
      { attempt_id: 't2', participant_id: 'a' },
      { attempt_id: 't3', participant_id: 'b' },
    ]
    const errors = [
      { attempt_id: 't1', kind: 'error', code: 'E1', label: 'Estintore sbagliato' },
      { attempt_id: 't2', kind: 'error', code: 'E1', label: 'Estintore sbagliato' },
      { attempt_id: 't3', kind: 'error', code: 'E1', label: 'Estintore sbagliato' },
      { attempt_id: 't3', kind: 'zone', code: 'Z1', label: null },
      { attempt_id: 'fuori', kind: 'error', code: 'E9', label: 'Altro' },
    ]
    expect(groupBars(attempts, errors)).toEqual([
      { key: 'error:E1', text: 'Estintore sbagliato', kind: 'errore', occurrences: 3, students: 2, share: 1 },
      { key: 'zone:Z1', text: 'Z1', kind: 'zona', occurrences: 1, students: 1, share: 1 / 3 },
    ])
  })
})
