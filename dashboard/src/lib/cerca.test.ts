import { describe, expect, it } from 'vitest'
import { matchesWords, plural } from './cerca'

describe('matchesWords', () => {
  it('tutte le parole, in qualsiasi ordine', () => {
    expect(matchesWords('Magazzino Rossi, dicembre', 'rossi mag')).toBe(true)
    expect(matchesWords('Magazzino Rossi, dicembre', 'rossi gennaio')).toBe(false)
  })
  it('senza badare ad accenti e maiuscole', () => {
    expect(matchesWords('Attività Così', 'COSI attivita')).toBe(true)
  })
  it('ricerca vuota: tutto', () => {
    expect(matchesWords('qualsiasi', '   ')).toBe(true)
  })
})

describe('plural', () => {
  it('singolare e plurale', () => {
    expect(plural(1, 'studente', 'studenti')).toBe('1 studente')
    expect(plural(0, 'studente', 'studenti')).toBe('0 studenti')
  })
})
