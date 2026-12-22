import { describe, expect, it } from 'vitest'
import { buildReport, frasePeriodo, fraseRiassunto, giorniDel, istantiDel } from './reportFormatore'
import type { AttemptError, AttemptOverview } from './results'

const prova = (p: Partial<AttemptOverview> & { attempt_id: string; participant_id: string }): AttemptOverview =>
  ({
    attempt_number: 1,
    class_id: null,
    completion_time_ms: 60000,
    end_reason: 'completed',
    ended_at: '2026-12-20T10:05:00Z',
    errors_total: 0,
    level: 1,
    objectives_completed: 3,
    objectives_total: 3,
    outcome: 'passed',
    participant_code: p.participant_id.toUpperCase(),
    points_total: 100,
    scenario_id: 'incendio',
    scenario_name: 'Incendio',
    scenario_version: '1.0.0',
    sequence_respected: true,
    session_id: 's',
    started_at: '2026-12-20T10:00:00Z',
    trainer_id: 't',
    ...p,
  }) as AttemptOverview

describe('periodo del report (punto 18)', () => {
  it('7 e 30 giorni contano oggi, quest’anno parte dal 1° gennaio', () => {
    expect(giorniDel('7', '2026-12-21', '', '')).toEqual({ from: '2026-12-15', to: '2026-12-21' })
    expect(giorniDel('30', '2026-12-21', '', '')).toEqual({ from: '2026-11-22', to: '2026-12-21' })
    expect(giorniDel('anno', '2026-12-21', '', '')).toEqual({ from: '2026-01-01', to: '2026-12-21' })
  })
  it('date a scelta: tutte e due, e nell’ordine giusto', () => {
    expect(giorniDel('date', '2026-12-21', '2026-12-01', '')).toEqual({ error: 'Scegli tutte e due le date.' })
    expect(giorniDel('date', '2026-12-21', '2026-12-10', '2026-12-01')).toHaveProperty('error')
    expect(giorniDel('date', '2026-12-21', '2026-12-01', '2026-12-10')).toEqual({ from: '2026-12-01', to: '2026-12-10' })
  })
  it('legge dall’inizio del primo giorno a Roma alla mezzanotte dopo l’ultimo', () => {
    expect(istantiDel('2026-12-01', '2026-12-21')).toEqual({
      fromIso: '2026-11-30T23:00:00.000Z',
      toIso: '2026-12-21T23:00:00.000Z',
    })
  })
  it('frase del periodo in italiano, con l’elisione', () => {
    expect(frasePeriodo('2026-11-22', '2026-12-21')).toBe('Dal 22 novembre al 21 dicembre 2026')
    expect(frasePeriodo('2026-12-08', '2026-12-11')).toBe("Dall'8 dicembre all'11 dicembre 2026")
    expect(frasePeriodo('2026-12-01', '2027-01-03')).toBe('Dal 1° dicembre 2026 al 3 gennaio 2027')
  })
})

describe('contenuto del report', () => {
  const classes = [
    { id: 'A', name: 'Alfa', memberIds: ['p1', 'p2', 'p3'] },
    { id: 'B', name: 'Beta', memberIds: ['p1', 'p4'] },
    { id: 'C', name: 'Gamma', memberIds: ['p5'] },
  ]
  const attempts = [
    prova({ attempt_id: 'a1', class_id: 'A', participant_id: 'p1', outcome: 'failed', errors_total: 2, started_at: '2026-12-18T10:00:00Z' }),
    prova({ attempt_id: 'a2', class_id: 'A', participant_id: 'p1', started_at: '2026-12-20T10:00:00Z' }),
    prova({ attempt_id: 'a3', class_id: 'A', participant_id: 'p2', end_reason: 'aborted_by_participant', outcome: null }),
    prova({ attempt_id: 'a4', class_id: 'B', participant_id: 'p4', outcome: 'failed', errors_total: 1 }),
    prova({ attempt_id: 'a5', class_id: 'A', participant_id: 'p3', ended_at: null }),
  ]
  const errors = [
    { attempt_id: 'a1', kind: 'error', code: 'fumo', label: 'Ingresso nel fumo' },
    { attempt_id: 'a1', kind: 'error', code: 'acqua', label: 'Acqua su incendio elettrico' },
    { attempt_id: 'a4', kind: 'error', code: 'fumo', label: 'Ingresso nel fumo' },
  ] as AttemptError[]
  const codes = new Map([
    ['p3', { code: 'P3', firstName: null, lastName: null }],
    ['p2', { code: 'P2', firstName: 'Anna', lastName: 'Neri' }],
  ])

  it('tutte le classi: chi è in due classi conta una volta, la prova a metà non conta', () => {
    const r = buildReport(attempts, errors, classes, '', codes)
    expect(r.attempts).toHaveLength(4)
    expect([r.provato, r.superato, r.interrotte]).toEqual([3, 1, 1])
    expect(r.classi).toEqual([
      { id: 'A', name: 'Alfa', iscritti: 3, superato: 1, senzaProve: 1 },
      // p1 è anche in Beta, ma le sue prove sono di Alfa: come nella pagina della classe.
      { id: 'B', name: 'Beta', iscritti: 2, superato: 0, senzaProve: 1 },
    ])
    expect(r.errori[0]).toEqual({ key: 'error:fumo', label: 'Ingresso nel fumo', occurrences: 2, students: 2 })
  })
  it('una classe: i suoi studenti con l’ultima prova del periodo, anche chi non ha provato', () => {
    const r = buildReport(attempts, errors, classes, 'A', codes)
    expect(r.studenti).toEqual([
      { id: 'p2', code: 'P2', firstName: 'Anna', lastName: 'Neri', esito: 'in', errors: 0, lastAt: '2026-12-20T10:00:00Z', prove: 1 },
      { id: 'p1', code: 'P1', firstName: null, lastName: null, esito: 'ok', errors: 0, lastAt: '2026-12-20T10:00:00Z', prove: 2 },
      { id: 'p3', code: 'P3', firstName: null, lastName: null, esito: 'no', errors: 0, lastAt: null, prove: 0 },
    ])
    expect(r.errori.map((e) => [e.label, e.occurrences])).toEqual([
      ['Acqua su incendio elettrico', 1],
      ['Ingresso nel fumo', 1],
    ])
  })
  it('frase di riassunto', () => {
    const f = fraseRiassunto(buildReport(attempts, errors, classes, '', codes), 'Dal 1° al 21 dicembre 2026')
    expect(`${f.start}${f.provato} e ${f.superato}${f.end}`).toBe(
      'Dal 1° al 21 dicembre 2026, 3 studenti hanno provato e 1 ha superato lo scenario. In tutto 4 prove, di cui 1 interrotta.',
    )
  })
})
