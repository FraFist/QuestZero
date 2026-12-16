// Test dell'export CSV (RF-29, RNF-19).
import { describe, expect, it } from 'vitest'
import { CSV_HEADER, attemptsCsv, csvCell } from './csv'
import { parseMaterial } from './study'
import type { AttemptOverview } from './results'

function attempt(over: Partial<AttemptOverview>): AttemptOverview {
  return {
    attempt_id: 'a1', session_id: 's1', participant_id: 'p1', trainer_id: 't1', participant_code: 'P-001',
    attempt_number: 1, scenario_id: 'incendio', scenario_version: '1.0.0', scenario_name: 'Incendio; magazzino',
    started_at: '2026-12-10T09:00:00Z', ended_at: '2026-12-10T09:05:00Z', end_reason: 'completed', outcome: 'passed',
    errors_total: 1, points_total: 30, level: 2, completion_time_ms: 125400, sequence_respected: true,
    objectives_completed: 2, objectives_total: 2,
    ...over,
  } as AttemptOverview
}

const material = parseMaterial({ scenarioId: 'incendio', version: '1.0.0', title: 'x', lessons: [
  { id: 'l1', title: 'L1', phase: 'prima', sections: [] },
  { id: 'l2', title: 'L2', phase: 'prima', sections: [] },
] })!

describe('csvCell', () => {
  it('mette tra virgolette i valori con ; o virgolette', () => {
    expect(csvCell('a;b')).toBe('"a;b"')
    expect(csvCell('dice "no"')).toBe('"dice ""no"""')
    expect(csvCell(null)).toBe('')
    expect(csvCell(false)).toBe('no')
  })
})

describe('attemptsCsv (RF-29)', () => {
  const csv = attemptsCsv(
    [attempt({ attempt_id: 'a2', attempt_number: 2, started_at: '2026-12-11T09:00:00Z', end_reason: 'aborted_by_participant', outcome: null, completion_time_ms: null, sequence_respected: null }), attempt({})],
    [material],
    [{ participant_id: 'p1', scenario_id: 'incendio', lesson_id: 'l1', correct_answers: 0, total_questions: 0, completed_at: '' }],
  )
  const lines = csv.replace('﻿', '').trim().split('\r\n')

  it('ha BOM, intestazione e una riga per tentativo in ordine di tempo', () => {
    expect(csv.startsWith('﻿')).toBe(true)
    expect(lines[0]).toBe(CSV_HEADER.join(';'))
    expect(lines).toHaveLength(3)
    expect(lines[1]).toBe('P-001;"Incendio; magazzino";1.0.0;1;2026-12-10T09:00:00Z;2026-12-10T09:05:00Z;superato;1;125;si;2;2;30;2;1;2')
    expect(lines[2]).toContain(';interrotto;')
  })

  it('non contiene email (RNF-19)', () => {
    expect(csv).not.toContain('@')
  })
})
