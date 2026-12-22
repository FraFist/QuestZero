// Classe dello studente (docs/da-fare-studente.md, punto 3; RF-21, RF-24, RF-25, RF-26, RF-33).
import { describe, expect, it } from 'vitest'
import { blocchi, circaMinuti, consigliate, erroriProva, esitoProva, nomeProva, traguardi } from './classeStudente'
import type { AttemptError, AttemptOverview } from './results'
import type { Lesson, ProgressRow, StudyMaterial } from './study'

const lesson = (id: string, phase: Lesson['phase'], errorCodes: string[] = [], minutes: number | null = 8): Lesson => ({
  id,
  title: `Lezione ${id}`,
  phase,
  minutes,
  sections: [],
  errorCodes,
  zoneIds: [],
  questions: [],
})
const material: StudyMaterial = {
  scenarioId: 's',
  version: '1',
  title: 'M',
  lessons: [lesson('a', 'prima', ['E1']), lesson('b', 'prima', ['E2']), lesson('c', 'dopo')],
}
const row = (lesson_id: string, completed_at: string): ProgressRow => ({
  participant_id: 'p',
  scenario_id: 's',
  lesson_id,
  correct_answers: 1,
  total_questions: 1,
  completed_at,
})
const attempt = (o: Partial<AttemptOverview>): AttemptOverview =>
  ({
    attempt_id: 't1',
    ended_at: '2026-12-21T10:00:00Z',
    end_reason: 'completed',
    outcome: 'failed',
    errors_total: 1,
    objectives_completed: 3,
    objectives_total: 5,
    ...o,
  }) as AttemptOverview
const err = (code: string, attempt_id = 't1', label: string | null = null): AttemptError =>
  ({ attempt_id, code, kind: 'error', label, event_id: `${attempt_id}-${code}`, occurred_at: '2026-12-21T09:50:00Z' }) as AttemptError

describe('classe dello studente', () => {
  it('blocchi: prima del visore per prepararsi, il resto per approfondire', () => {
    expect(blocchi(material).map((b) => [b.title, b.lessons.length])).toEqual([
      ['Per prepararti', 2],
      ['Per approfondire', 1],
    ])
  })
  it('circaMinuti somma le durate note', () => {
    expect(circaMinuti(material.lessons)).toBe('circa 24 minuti')
    expect(circaMinuti([{ minutes: 50 }, { minutes: 15 }])).toBe('circa 1 ora e 5 minuti')
    expect(circaMinuti([{ minutes: null }])).toBe('')
  })
  it('RF-25: consigliate le lezioni degli errori, finché non sono rilette dopo la prova', () => {
    const a = [attempt({})]
    expect(consigliate(material, a, [err('E2')], []).map((l) => l.id)).toEqual(['b'])
    expect(consigliate(material, a, [err('E2')], [row('b', '2026-12-21T09:00:00Z')]).map((l) => l.id)).toEqual(['b'])
    expect(consigliate(material, a, [err('E2')], [row('b', '2026-12-21T11:00:00Z')])).toEqual([])
  })
  it('nomi ed esiti delle prove, senza genere', () => {
    expect(nomeProva(2)).toBe('Seconda prova')
    expect(nomeProva(14)).toBe('Prova 14')
    expect(esitoProva(attempt({ outcome: 'passed' }))).toEqual({ text: 'Superata', ok: true })
    expect(esitoProva(attempt({}))).toEqual({ text: 'Da ripetere', ok: false })
    expect(esitoProva(attempt({ end_reason: 'aborted_by_participant' })).text).toBe('Interrotta')
  })
  it('RF-26: ogni errore con la lezione che lo spiega', () => {
    const e = erroriProva(material, [err('E1', 't1', 'Allarme in ritardo'), err('X9')])
    expect(e.map((x) => [x.text, x.lesson?.id ?? null])).toEqual([
      ['Allarme in ritardo', 'a'],
      ['X9', null],
    ])
  })
  it('RF-43: traguardi, prima gli ottenuti, poi gli altri; il quiz solo se il corso ce l’ha', () => {
    const t = traguardi({
      material,
      progress: [row('a', '2026-12-20T10:00:00Z'), row('b', '2026-12-20T11:00:00Z'), row('a', '2026-12-21T12:00:00Z')],
      quiz: null,
      hasQuiz: false,
      attempts: [attempt({ attempt_id: 't2', outcome: 'passed', errors_total: 0, objectives_completed: 5, ended_at: '2026-12-21T11:30:00Z' }), attempt({})],
      errors: [err('E1')],
    })
    expect(t.map((x) => [x.id, x.at])).toEqual([
      ['preparazione', '2026-12-21T12:00:00Z'],
      ['superata', '2026-12-21T11:30:00Z'],
      ['obiettivi', '2026-12-21T11:30:00Z'],
      ['zero', '2026-12-21T11:30:00Z'],
      ['ripasso', '2026-12-21T12:00:00Z'],
    ])
  })
  it('RF-43: traguardi da ottenere senza dati; il quiz conta solo tutto giusto', () => {
    const t = traguardi({
      material,
      progress: [],
      quiz: { correct_answers: 9, total_questions: 10, completed_at: 'x' },
      hasQuiz: true,
      attempts: [],
      errors: [],
    })
    expect(t.every((x) => x.at === null)).toBe(true)
    expect(t.map((x) => x.id)).toContain('quiz')
  })
})
