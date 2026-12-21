import { describe, expect, it } from 'vitest'
import { fraseRisultati, risultatiClasse, simulazioni } from './paginaClasse'

const prova = (participant_id: string, started_at: string, outcome: string | null, end_reason = 'completed', ended = true) => ({
  participant_id,
  started_at,
  ended_at: ended ? started_at : null,
  end_reason,
  outcome,
  errors_total: 0,
})

describe('simulazione di ogni iscritto (RF-31)', () => {
  const now = new Date('2026-12-21T11:00:00Z')
  it('dal vivo, ultimo esito con il giorno, oppure non ancora', () => {
    const m = simulazioni(
      ['a', 'b', 'c', 'd'],
      [
        prova('b', '2026-12-18T09:00:00Z', 'failed'),
        prova('b', '2026-12-19T09:00:00Z', 'passed'),
        prova('c', '2026-12-20T09:00:00Z', null, 'aborted_by_participant'),
        prova('a', '2026-12-10T09:00:00Z', 'passed'),
        { ...prova('a', '2026-12-21T09:42:00Z', null, 'completed', false), session_id: 's1' },
        // Prova a metà in una sessione non più dal vivo: non è "in corso".
        { ...prova('d', '2026-12-21T09:42:00Z', null, 'completed', false), session_id: 's2' },
      ],
      new Set(['s1']),
      now,
    )
    expect(m.get('a')).toEqual({ stato: 'on', testo: 'In corso, iniziata alle 10:42', sessionId: 's1' })
    expect(m.get('b')).toEqual({ stato: 'ok', testo: 'Superata, 19 dicembre' })
    expect(m.get('c')).toEqual({ stato: 'in', testo: 'Interrotta, ieri' })
    expect(m.get('d')).toEqual({ stato: 'no', testo: 'Non ancora' })
  })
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
