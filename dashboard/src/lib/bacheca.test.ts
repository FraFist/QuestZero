// Bacheca della classe (RF-31): voci, ordine e testi.
import { describe, expect, it } from 'vitest'
import { studentFeed, trainerFeed } from './bacheca'

const attempt = {
  attempt_id: 't1',
  participant_id: 'p1',
  participant_code: 'S-0001',
  started_at: '2026-12-16T09:00:00Z',
  ended_at: '2026-12-16T09:02:00Z',
  end_reason: 'completed',
  outcome: 'passed',
  points_total: 20,
  errors_total: 1,
  guided: false,
  helps_total: 0,
  completion_time_ms: 100000,
}

describe('trainerFeed', () => {
  it('mette insieme iscrizioni, sessioni e simulazioni, dalla più recente', () => {
    const feed = trainerFeed({
      members: [{ participantId: 'p1', code: 'S-0001', addedAt: '2026-12-15T10:00:00Z' }],
      sessions: [{ id: 's1', createdAt: '2026-12-16T08:55:00Z', participantCode: 'S-0001' }],
      attempts: [attempt],
    })
    expect(feed.map((f) => f.text)).toEqual([
      'S-0001 ha superato la simulazione',
      'Sessione creata per S-0001',
      'S-0001 è entrato nella classe',
    ])
    expect(feed[0]).toMatchObject({ tone: 'ok', detail: '20 punti · 1 errore · 1:40', link: '/studenti/p1' })
  })
  it('una simulazione in corso non ha dettaglio', () => {
    const [f] = trainerFeed({ members: [], sessions: [], attempts: [{ ...attempt, ended_at: null, end_reason: null, outcome: null }] })
    expect(f.text).toBe('S-0001 sta facendo la simulazione')
    expect(f.detail).toBeUndefined()
  })
  it('rispetta il limite', () => {
    const sessions = Array.from({ length: 30 }, (_, i) => ({ id: `s${i}`, createdAt: `2026-12-${String(i % 28 + 1).padStart(2, '0')}T00:00:00Z`, participantCode: 'X' }))
    expect(trainerFeed({ members: [], sessions, attempts: [] }, 5)).toHaveLength(5)
  })
})

describe('studentFeed', () => {
  it('simulazioni e lezioni dello studente, con i link al corso', () => {
    const feed = studentFeed({
      attempts: [{ ...attempt, outcome: 'failed' }],
      lessons: [{ id: 'a', title: 'Estintori', completedAt: '2026-12-15T18:00:00Z', correct: 2, total: 3 }],
      base: '/classi/c1',
    })
    expect(feed).toEqual([
      expect.objectContaining({ text: 'Non hai superato la simulazione', tone: 'errore', link: '/classi/c1/risultati' }),
      expect.objectContaining({ text: 'Hai completato la lezione "Estintori"', detail: '2 di 3 risposte giuste', link: '/classi/c1/lezioni' }),
    ])
  })
})

describe('studentFeed con il quiz d’ingresso (RF-33)', () => {
  it('mostra il quiz tra le attività', () => {
    const feed = studentFeed({
      attempts: [],
      lessons: [],
      base: '/classi/c1',
      quiz: { completedAt: '2026-12-16T10:00:00Z', correct: 3, total: 5 },
    })
    expect(feed).toEqual([
      expect.objectContaining({ text: 'Hai fatto il quiz d’ingresso', detail: '3 di 5 risposte giuste', link: '/classi/c1/quiz' }),
    ])
  })
})
