// Aspetto delle copertine: stabile per la stessa classe, disegno generico per scenari nuovi (RF-31).
import { describe, expect, it } from 'vitest'
import { DISEGNI, TINTE, classLook, drawingIndex, lookOf, situationLook, tintVars } from './tinte'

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

describe('lookOf (punto 4)', () => {
  it('usa colore e disegno salvati', () => {
    expect(lookOf({ id: 'x', cover_tint: 4, cover_drawing: 1 })).toEqual({ tinta: 4, disegno: 'd1' })
  })
  it('senza valori salvati, quelli ricavati dall’id', () => {
    expect(lookOf({ id: 'x' })).toEqual(classLook('x'))
  })
  it('lo stesso calcolo della migrazione 19 per le classi già create', () => {
    expect(classLook('9653d844-94e3-48df-9795-d6b9cd675490')).toEqual({ tinta: 2, disegno: 'd2' })
  })
  it('numero del disegno', () => {
    expect(drawingIndex('d5')).toBe(5)
    expect(drawingIndex('s1')).toBe(1)
    expect(drawingIndex('zz')).toBe(0)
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
