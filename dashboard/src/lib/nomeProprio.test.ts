// Proprio nome di formatori e amministratori (punto 6, RF-22).
import { describe, expect, it } from 'vitest'
import { controllaNome, nomeIniziale } from './nomeProprio'

describe('nomeIniziale', () => {
  it('usa nome e cognome salvati', () => {
    expect(nomeIniziale({ first_name: 'Anna Maria', last_name: 'Neri', display_name: 'x' })).toEqual({
      firstName: 'Anna Maria',
      lastName: 'Neri',
    })
  })
  it('senza nome e cognome divide il nome mostrato: l’ultima parola è il cognome', () => {
    expect(nomeIniziale({ first_name: null, last_name: null, display_name: ' Gian Luca  Riva ' })).toEqual({
      firstName: 'Gian Luca',
      lastName: 'Riva',
    })
  })
  it('una sola parola va nel nome', () => {
    expect(nomeIniziale({ first_name: null, last_name: null, display_name: 'Formatore' })).toEqual({
      firstName: 'Formatore',
      lastName: '',
    })
    expect(nomeIniziale({ first_name: null, last_name: null, display_name: null })).toEqual({ firstName: '', lastName: '' })
  })
})

describe('controllaNome', () => {
  it('nome e cognome servono entrambi', () => {
    expect(controllaNome({ firstName: ' ', lastName: '' })).toEqual({
      firstName: 'Scrivi il nome.',
      lastName: 'Scrivi il cognome.',
    })
  })
  it('massimo 40 caratteri ciascuno', () => {
    expect(controllaNome({ firstName: 'a'.repeat(41), lastName: 'Riva' }).firstName).toMatch(/troppo lungo/)
  })
  it('va bene', () => {
    expect(controllaNome({ firstName: 'Marco', lastName: 'Riva' })).toEqual({})
  })
})
