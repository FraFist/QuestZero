// Lezione e quiz una schermata alla volta (docs/da-fare-studente.md, punto 5; RF-24, RF-25, RF-33).
import { describe, expect, it } from 'vitest'
import { erroriSpiegati, pulsanteTest, risposteGiuste, risposteSalvate } from './passoPasso'
import type { StudyMaterial } from './study'

const material: StudyMaterial = {
  scenarioId: 's',
  version: '1',
  title: 'M',
  lessons: [
    { id: 'est', title: 'Estintore', phase: 'prima', minutes: 6, sections: [], errorCodes: ['acqua'], zoneIds: [], questions: [] },
    { id: 'fuga', title: 'Fuga', phase: 'prima', minutes: 5, sections: [], errorCodes: [], zoneIds: [], questions: [] },
  ],
}

describe('passo passo', () => {
  it('frase del risultato, senza genere', () => {
    expect(risposteGiuste(0, 5)).toBe('Nessuna risposta giusta su 5')
    expect(risposteGiuste(1, 3)).toBe('Una risposta giusta su 3')
    expect(risposteGiuste(3, 3)).toBe('3 risposte giuste su 3')
  })
  it('pulsante: prima Controlla, poi avanti; la risposta controllata non si cambia', () => {
    expect(pulsanteTest(false, false)).toBe('Controlla')
    expect(pulsanteTest(true, false)).toBe('Prossima domanda')
    expect(pulsanteTest(true, true)).toBe('Vedi il risultato')
  })
  it('RF-25: la lezione dice quale errore del visore spiega', () => {
    const errors = [{ kind: 'error', code: 'acqua', label: 'Acqua su incendio elettrico' }]
    expect(erroriSpiegati(material, 'est', errors)).toEqual(['Acqua su incendio elettrico'])
    expect(erroriSpiegati(material, 'fuga', errors)).toEqual([])
  })
  it('RF-33: risposte salvate del quiz d’ingresso', () => {
    expect(risposteSalvate([0, 2, 'x'], 4)).toEqual([0, 2, null, null])
    expect(risposteSalvate(null, 2)).toEqual([null, null])
  })
})
