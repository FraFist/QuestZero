// Test della scheda Partecipanti (RF-31, RNF-19).
import { describe, expect, it } from 'vitest'
import { cercaPersone, persone, sigla, tinta } from './partecipanti'

const rows = [
  { kind: 'student', first_name: 'Luca', last_name: 'Verdi', is_me: false },
  { kind: 'student', first_name: null, last_name: null, is_me: false },
  { kind: 'trainer', first_name: null, last_name: 'Marco Riva', is_me: false },
  { kind: 'student', first_name: 'Giulia', last_name: 'Bianco', is_me: true },
]

describe('persone (RF-44)', () => {
  it('RF-44: formatori prima, poi studenti per cognome, senza nome in fondo', () => {
    expect(persone(rows).map((p) => p.name)).toEqual(['Marco Riva', 'Giulia Bianco', 'Luca Verdi', 'Nome non ancora inserito'])
  })
  it('riconosce lo studente che ha fatto il login', () => {
    expect(persone(rows).find((p) => p.isMe)?.name).toBe('Giulia Bianco')
  })
  it('RNF-19: senza nome non si mostra nessun codice', () => {
    const p = persone(rows).find((x) => x.senzaNome)
    expect(p?.name).toBe('Nome non ancora inserito')
    expect(sigla(p!)).toBe('–')
  })
})

describe('cercaPersone', () => {
  it('cerca senza badare a maiuscole e accenti', () => {
    const list = persone([...rows, { kind: 'student', first_name: 'Niccolò', last_name: 'Bè', is_me: false }])
    expect(cercaPersone(list, 'niccolo').map((p) => p.name)).toEqual(['Niccolò Bè'])
    expect(cercaPersone(list, '  ').length).toBe(list.length)
  })
})

describe('tinta', () => {
  it('stesso nome, stesso colore', () => {
    expect(tinta('Giulia Bianco', 7)).toBe(tinta('Giulia Bianco', 7))
    expect(tinta('Giulia Bianco', 7)).toBeLessThan(7)
  })
})
