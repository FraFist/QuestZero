// Annunci della bacheca (RF-42).
import { describe, expect, it } from 'vitest'
import { annunciDaMostrare, checkBody, titoloAnnuncio, type Annuncio } from './annunci'

const post = (p: Partial<Annuncio>): Annuncio => ({
  id: 'x',
  kind: 'avviso',
  body: 'Ciao',
  meetingId: null,
  lessonId: null,
  createdAt: '2026-12-20T10:00:00Z',
  author: 'Marco Riva',
  ...p,
})

describe('annunciDaMostrare', () => {
  it('dal più recente', () => {
    const out = annunciDaMostrare([post({ id: 'a' }), post({ id: 'b', createdAt: '2026-12-21T10:00:00Z' })], [])
    expect(out.map((p) => p.id)).toEqual(['b', 'a'])
  })
  it('l’annuncio di un incontro c’è solo se l’incontro esiste', () => {
    const out = annunciDaMostrare(
      [post({ id: 'a', kind: 'incontro', body: null, meetingId: 'm1' }), post({ id: 'b', kind: 'incontro', body: null, meetingId: 'm2' })],
      [{ id: 'm1' }],
    )
    expect(out.map((p) => p.id)).toEqual(['a'])
  })
})

describe('checkBody', () => {
  it('un avviso ha sempre un messaggio', () => {
    expect(checkBody('avviso', '  ')).toBe('Scrivi il messaggio.')
    expect(checkBody('avviso', 'Domani in aula 2')).toBeNull()
  })
  it('la lezione consigliata può non avere messaggio', () => {
    expect(checkBody('lezione', '')).toBeNull()
  })
  it('al massimo 2000 caratteri', () => {
    expect(checkBody('lezione', 'a'.repeat(2001))).toMatch(/troppo lungo/)
  })
})

describe('titoloAnnuncio', () => {
  it('i tre tipi', () => {
    expect(['avviso', 'incontro', 'lezione'].map((k) => titoloAnnuncio(k as Annuncio['kind']))).toEqual([
      'Avviso',
      'Nuovo incontro',
      'Lezione consigliata',
    ])
  })
})
