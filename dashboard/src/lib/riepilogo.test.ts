// Test del riepilogo di gruppo per l'azienda (RF-30).
import { describe, expect, it } from 'vitest'
import { buildGroupSummary } from './riepilogo'
import { parseMaterial } from './study'
import type { AttemptError, AttemptOverview } from './results'

function attempt(id: string, pid: string, code: string, over: Partial<AttemptOverview> = {}): AttemptOverview {
  return {
    attempt_id: id, session_id: 's', participant_id: pid, trainer_id: 't', participant_code: code, attempt_number: 1,
    scenario_id: 'incendio', scenario_version: '1.0.0', scenario_name: 'Incendio', started_at: '2026-12-10T09:00:00Z',
    ended_at: '2026-12-10T09:05:00Z', end_reason: 'completed', outcome: 'failed', errors_total: 2, points_total: 10,
    level: 1, completion_time_ms: 200000, sequence_respected: false, objectives_completed: 1, objectives_total: 2,
    ...over,
  } as AttemptOverview
}
function err(attempt_id: string, code: string, kind = 'error', label: string | null = code): AttemptError {
  return { event_id: `${attempt_id}-${code}-${Math.random()}`, session_id: 's', attempt_id, occurred_at: '', kind, code, label, related_choice_id: null } as AttemptError
}

const material = parseMaterial({ scenarioId: 'incendio', version: '1.0.0', title: 'x', lessons: [{ id: 'l1', title: 'L', phase: 'prima', sections: [] }] })

describe('buildGroupSummary (RF-30)', () => {
  const attempts = [
    attempt('a1', 'p1', 'B-002'),
    attempt('a2', 'p1', 'B-002', { started_at: '2026-12-11T09:00:00Z', outcome: 'passed', completion_time_ms: 150000, errors_total: 0 }),
    attempt('a3', 'p2', 'A-001', { end_reason: 'aborted_by_participant', outcome: null, completion_time_ms: null }),
  ]
  const errors = [err('a1', 'acqua', 'error', 'Acqua su quadro'), err('a1', 'acqua', 'error', 'Acqua su quadro'), err('a3', 'acqua', 'error', 'Acqua su quadro'), err('a3', 'fumo', 'zone', null), err('altro', 'acqua')]
  const s = buildGroupSummary(attempts, errors, material, [{ participant_id: 'p1', scenario_id: 'incendio', lesson_id: 'l1', correct_answers: 0, total_questions: 0, completed_at: '' }])

  it('conta studenti, superati e tentativi', () => {
    expect(s).toMatchObject({ students: 2, studentsPassed: 1, attempts: 3, attemptsPassed: 1, attemptsAborted: 1 })
  })

  it('una riga per studente in ordine di codice, con ultimo esito e tempo migliore', () => {
    expect(s.rows.map((r) => r.code)).toEqual(['A-001', 'B-002'])
    expect(s.rows[1]).toMatchObject({ attempts: 2, passed: true, lastOutcome: 'Superato', bestTime: '2:30', errors: 2, study: '1 di 1 lezione' })
    expect(s.rows[0]).toMatchObject({ lastOutcome: 'Interrotto', bestTime: '—', study: 'Non ha ancora iniziato' })
  })

  it('errori più frequenti solo dei tentativi del gruppo, con quanti studenti li hanno fatti', () => {
    expect(s.topErrors).toEqual([
      { label: 'Acqua su quadro', kind: 'errore', occurrences: 3, students: 2 },
      { label: 'fumo', kind: 'zona', occurrences: 1, students: 1 },
    ])
  })
})
