// Riepilogo di gruppo per l'azienda (RF-30): esiti ed errori più frequenti del gruppo,
// da allegare al fascicolo del corso. Funzioni pure, testate in riepilogo.test.ts.
// Codice e, se c'è, nome dello studente (punto 1); mai l'email (RNF-19). Esiti e indicatori sono quelli del visore (RF-8, RF-13).
import { formatDuration } from './format'
import { OUTCOME_LABELS, outcomeOf, type AttemptOverview, type AttemptError } from './results'
import { daSolo } from './guida'
import { confrontaPersone, nomeCompleto, type Persona } from './nomi'

export interface StudentRow {
  participantId: string
  code: string
  /** Nome e cognome, null se lo studente non li ha. */
  name: string | null
  attempts: number
  /** Ha superato lo scenario almeno una volta. */
  passed: boolean
  lastOutcome: string
  lastDate: string
  /** Tempo migliore tra i tentativi superati. */
  bestTime: string
  errors: number
}

export interface GroupSummary {
  students: number
  studentsPassed: number
  attempts: number
  attemptsPassed: number
  attemptsAborted: number
  rows: StudentRow[]
  topErrors: { label: string; kind: 'errore' | 'zona'; occurrences: number; students: number }[]
}

/** Le partite guidate non contano: sono allenamento, senza esito (RF-50). */
export function buildGroupSummary(
  tutti: AttemptOverview[],
  errors: AttemptError[],
  people: Map<string, Persona> = new Map(),
): GroupSummary {
  const attempts = daSolo(tutti)
  const byStudent = new Map<string, AttemptOverview[]>()
  for (const a of attempts) {
    if (!a.participant_id) continue
    byStudent.set(a.participant_id, [...(byStudent.get(a.participant_id) ?? []), a])
  }

  const rows: StudentRow[] = [...byStudent.entries()].map(([id, list]) => {
    const sorted = [...list].sort((a, b) => a.started_at.localeCompare(b.started_at))
    const last = sorted[sorted.length - 1]
    const passedTimes = sorted
      .filter((a) => outcomeOf(a) === 'superato' && a.completion_time_ms !== null)
      .map((a) => a.completion_time_ms as number)
    return {
      participantId: id,
      code: last.participant_code ?? '—',
      name: nomeCompleto(people.get(id)),
      attempts: list.length,
      passed: sorted.some((a) => outcomeOf(a) === 'superato'),
      lastOutcome: OUTCOME_LABELS[outcomeOf(last)],
      lastDate: last.started_at,
      bestTime: passedTimes.length ? formatDuration(Math.min(...passedTimes)) : '—',
      errors: list.reduce((n, a) => n + a.errors_total, 0),
    }
  })
  const persona = (r: StudentRow) => people.get(r.participantId) ?? { code: r.code, firstName: null, lastName: null }
  rows.sort((a, b) => confrontaPersone(persona(a), persona(b)))

  const ids = new Set(attempts.map((a) => a.attempt_id))
  const studentOf = new Map(attempts.map((a) => [a.attempt_id, a.participant_id]))
  const counts = new Map<string, { label: string; kind: 'errore' | 'zona'; occurrences: number; students: Set<string> }>()
  for (const e of errors) {
    if (!e.attempt_id || !ids.has(e.attempt_id) || !e.code) continue
    const key = `${e.kind}:${e.code}`
    const c = counts.get(key) ?? { label: e.label ?? e.code, kind: e.kind === 'zone' ? 'zona' : 'errore', occurrences: 0, students: new Set<string>() }
    c.occurrences++
    const s = studentOf.get(e.attempt_id)
    if (s) c.students.add(s)
    counts.set(key, c)
  }
  const topErrors = [...counts.values()]
    .sort((a, b) => b.occurrences - a.occurrences || a.label.localeCompare(b.label))
    .slice(0, 10)
    .map(({ students, ...rest }) => ({ ...rest, students: students.size }))

  return {
    students: rows.length,
    studentsPassed: rows.filter((r) => r.passed).length,
    attempts: attempts.length,
    attemptsPassed: attempts.filter((a) => outcomeOf(a) === 'superato').length,
    attemptsAborted: attempts.filter((a) => outcomeOf(a) === 'interrotto').length,
    rows,
    topErrors,
  }
}

/** Data "2026-12-16" → inizio e fine del giorno nel fuso di Roma, in ISO (per i filtri). */
export function dayRange(from: string, to: string): { fromIso: string; toIso: string } {
  const start = new Date(`${from}T00:00:00`)
  const end = new Date(`${to}T00:00:00`)
  end.setDate(end.getDate() + 1)
  return { fromIso: start.toISOString(), toIso: end.toISOString() }
}
