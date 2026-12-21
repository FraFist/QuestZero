// Aspetto delle copertine: stabile per la stessa classe, disegno generico per scenari nuovi (RF-31).
import { describe, expect, it } from 'vitest'
import { DISEGNI, TINTE, classLook, situationLook, tintVars } from './tinte'

describe('classLook', () => {
  it('la stessa classe ha sempre lo stesso aspetto', () => {
    expect(classLook('7b1c0e2a-1')).toEqual(classLook('7b1c0e2a-1'))
  })
  it('tinta e disegno sono tra quelli previsti', () => {
    for (const id of ['a', 'b', 'c', '0f6b3c1e-9d1a-4c33-8a0e-2f5c1d0e7b44']) {
      const l = classLook(id)
      expect(l.tinta).toBeGreaterThanOrEqual(0)
      expect(l.tinta).toBeLessThan(TINTE.length)
      expect(Number(l.disegno.slice(1))).toBeLessThan(DISEGNI.length)
    }
  })
  it('classi diverse non hanno tutte la stessa tinta', () => {
    const tinte = new Set(Array.from({ length: 30 }, (_, i) => classLook(`classe-${i}`).tinta))
    expect(tinte.size).toBeGreaterThan(3)
  })
})

describe('situationLook (punto 14: disegno generico)', () => {
  it('situazioni note hanno il loro disegno', () => {
    expect(situationLook('ciabatta-imballaggi').disegno).toBe('s1')
    expect(situationLook('quadro-elettrico').disegno).toBe('s2')
  })
  it('senza situazione: il disegno del "Casuale"', () => {
    expect(situationLook(null).disegno).toBe('s0')
  })
  it('scenario nuovo: disegno generico, niente fiamme', () => {
    expect(situationLook('caduta-dall-alto').disegno).toBe('sg')
  })
})

describe('tintVars', () => {
  it('sul giallo il testo è scuro', () => {
    expect(tintVars(3)['--ct']).toBe('#141416')
    expect(tintVars(0)['--ct']).toBe('#fff')
  })
})
