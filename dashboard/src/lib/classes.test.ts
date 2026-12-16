// Test delle classi (RF-31): testi e ordine, senza database.
import { describe, expect, it } from 'vitest'
import { CLASS_COLORS, classColor, classOverview, membersLabel, sortClasses, validateClassName } from './classes'

describe('validateClassName (RF-31)', () => {
  it('rifiuta nomi vuoti o troppo lunghi', () => {
    expect(validateClassName('   ')).toBe('Scrivi il nome della classe.')
    expect(validateClassName('x'.repeat(81))).toMatch(/troppo lungo/)
    expect(validateClassName(' Magazzino Rossi ')).toBeNull()
  })
})

describe('sortClasses', () => {
  it('attive prima, poi archiviate, le più recenti in alto', () => {
    const list = [
      { id: 'vecchia', created_at: '2026-01-01', archived_at: null },
      { id: 'archiviata', created_at: '2026-12-01', archived_at: '2026-12-10' },
      { id: 'nuova', created_at: '2026-12-01', archived_at: null },
    ]
    expect(sortClasses(list).map((c) => c.id)).toEqual(['nuova', 'vecchia', 'archiviata'])
  })
})

describe('membersLabel', () => {
  it('singolare, plurale e nessuno', () => {
    expect(membersLabel(0)).toBe('Nessuno studente')
    expect(membersLabel(1)).toBe('1 studente')
    expect(membersLabel(12)).toBe('12 studenti')
  })
})

describe('classOverview (RF-31, RF-26)', () => {
  it('conta solo gli iscritti e ignora i tentativi in corso', () => {
    const o = classOverview(
      ['a', 'b', 'c'],
      (id) => (id === 'c' ? 2 : 0),
      [
        { participantId: 'a', outcome: 'non-superato' },
        { participantId: 'a', outcome: 'superato' },
        { participantId: 'b', outcome: 'in-corso' },
        { participantId: 'x', outcome: 'superato' },
        { participantId: null, outcome: 'superato' },
      ],
    )
    expect(o).toEqual({ students: 3, ready: 2, tried: 1, passed: 1 })
  })
  it('senza materiale "pronti" non si calcola', () => {
    expect(classOverview([], null, []).ready).toBeNull()
  })
})

describe('classColor', () => {
  it('stesso colore per la stessa classe, sempre dalla tavolozza', () => {
    expect(classColor('abc')).toBe(classColor('abc'))
    const used = new Set(['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h'].map(classColor))
    for (const c of used) expect(CLASS_COLORS).toContain(c)
    expect(used.size).toBeGreaterThan(1)
  })
})
