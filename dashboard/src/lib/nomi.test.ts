import { describe, expect, it } from 'vitest'
import { confrontaPersone, etichetta, nomeCompleto, personaDa, testoRicerca } from './nomi'

const anna = { code: 'P-2', firstName: 'Anna', lastName: 'Neri' }
const bruno = { code: 'P-1', firstName: 'Bruno', lastName: 'Neri' }
const senza = { code: 'P-0', firstName: null, lastName: null }

describe('nome e cognome degli studenti (punto 1, RF-20)', () => {
  it('il nome se c’è, altrimenti il codice', () => {
    expect(nomeCompleto(anna)).toBe('Anna Neri')
    expect(nomeCompleto(senza)).toBeNull()
    expect(etichetta(anna)).toBe('Anna Neri')
    expect(etichetta(senza)).toBe('P-0')
    expect(personaDa({ participant_code: 'X', first_name: 'A', last_name: 'B' })).toEqual({ code: 'X', firstName: 'A', lastName: 'B' })
  })
  it('si cerca per nome, cognome e codice', () => {
    expect(testoRicerca(anna)).toContain('Anna')
    expect(testoRicerca(anna)).toContain('Neri')
    expect(testoRicerca(anna)).toContain('P-2')
  })
  it('ordine per cognome e nome, chi non ha nome in fondo', () => {
    expect([senza, bruno, anna].sort(confrontaPersone).map((p) => p.code)).toEqual(['P-2', 'P-1', 'P-0'])
  })
})
