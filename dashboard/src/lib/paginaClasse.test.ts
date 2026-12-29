import { describe, expect, it } from 'vitest'
import { fraseRisultati, risultatiClasse } from './paginaClasse'

const prova = (participant_id: string, started_at: string, outcome: string | null, end_reason = 'completed', ended = true) => ({
  participant_id,
  started_at,
  ended_at: ended ? started_at : null,
  end_reason,
  outcome,
  guided: false,
})

describe('risultati della classe', () => {
  const attempts = [
    prova('a', '2026-12-18T09:00:00Z', 'failed'),
    prova('a', '2026-12-19T09:00:00Z', 'passed'),
    prova('b', '2026-12-19T09:00:00Z', 'failed'),
    prova('c', '2026-12-19T09:00:00Z', null, 'aborted_by_participant'),
    prova('x', '2026-12-19T09:00:00Z', 'passed'),
    prova('d', '2026-12-19T09:00:00Z', null, 'completed', false),
  ]
  it('superato se almeno una prova superata, chi non è iscritto non conta', () => {
    expect(risultatiClasse(['a', 'b', 'c', 'd'], attempts)).toEqual({ iscritti: 4, superato: 1, daRipetere: 1, daFare: 2 })
  })
  it('frase', () => {
    expect(fraseRisultati({ iscritti: 12, superato: 7, daRipetere: 1, daFare: 4 })).toBe('7 studenti su 12 hanno superato lo scenario')
    expect(fraseRisultati({ iscritti: 3, superato: 1, daRipetere: 0, daFare: 2 })).toBe('1 studente su 3 ha superato lo scenario')
    expect(fraseRisultati({ iscritti: 2, superato: 2, daRipetere: 0, daFare: 0 })).toBe('Tutti i 2 studenti hanno superato lo scenario')
    expect(fraseRisultati({ iscritti: 1, superato: 0, daRipetere: 1, daFare: 0 })).toBe('Lo studente non ha ancora superato lo scenario')
    expect(fraseRisultati({ iscritti: 5, superato: 0, daRipetere: 1, daFare: 4 })).toBe('Nessuno dei 5 studenti ha ancora superato lo scenario')
    expect(fraseRisultati({ iscritti: 0, superato: 0, daRipetere: 0, daFare: 0 })).toBe('Ancora nessuno studente nella classe')
  })
})
