// Errori più frequenti di uno scenario (RF-18): dalle righe di frequent_errors alle barre.
// Funzione pura, testata in frequent.test.ts. Solo conteggi, nessun dato di studenti (RF-22).

export interface FrequentRow {
  kind: string
  code: string
  label: string | null
  occurrences: number
  sessions: number
}

export interface Bar {
  key: string
  text: string
  kind: 'errore' | 'zona'
  occurrences: number
  sessions: number
  /** Lunghezza della barra rispetto alla più lunga, da 0 a 1. */
  share: number
}

/** Ordina per occorrenze (poi per testo) e calcola la lunghezza relativa di ogni barra. */
export function toBars(rows: FrequentRow[]): Bar[] {
  const max = Math.max(0, ...rows.map((r) => r.occurrences))
  return rows
    .map((r) => ({
      key: `${r.kind}:${r.code}`,
      text: r.label ?? r.code,
      kind: r.kind === 'zone' ? ('zona' as const) : ('errore' as const),
      occurrences: r.occurrences,
      sessions: r.sessions,
      share: max > 0 ? r.occurrences / max : 0,
    }))
    .sort((a, b) => b.occurrences - a.occurrences || a.text.localeCompare(b.text, 'it'))
}

/** "12 volte in 5 sessioni" / "1 volta in 1 sessione" */
export function countText(occurrences: number, sessions: number): string {
  return `${occurrences} ${occurrences === 1 ? 'volta' : 'volte'} in ${sessions} ${sessions === 1 ? 'sessione' : 'sessioni'}`
}

export interface GroupBar {
  key: string
  text: string
  kind: 'errore' | 'zona'
  occurrences: number
  /** Studenti diversi che hanno commesso l'errore. */
  students: number
  share: number
}

/**
 * Errori di un gruppo (la classe, RF-31) dai suoi tentativi: volte e studenti per errore,
 * dal più frequente. Gli errori di tentativi fuori dal gruppo si ignorano.
 */
export function groupBars(
  attempts: { attempt_id: string | null; participant_id: string | null }[],
  errors: { attempt_id: string | null; kind: string | null; code: string | null; label: string | null }[],
): GroupBar[] {
  const studentOf = new Map(attempts.filter((a) => a.attempt_id).map((a) => [a.attempt_id as string, a.participant_id]))
  const counts = new Map<string, { text: string; kind: 'errore' | 'zona'; occurrences: number; students: Set<string> }>()
  for (const e of errors) {
    if (!e.attempt_id || !e.code || !studentOf.has(e.attempt_id)) continue
    const key = `${e.kind}:${e.code}`
    const c = counts.get(key) ?? { text: e.label ?? e.code, kind: e.kind === 'zone' ? 'zona' : 'errore', occurrences: 0, students: new Set<string>() }
    c.occurrences++
    const s = studentOf.get(e.attempt_id)
    if (s) c.students.add(s)
    counts.set(key, c)
  }
  const max = Math.max(0, ...[...counts.values()].map((c) => c.occurrences))
  return [...counts.entries()]
    .map(([key, c]) => ({
      key,
      text: c.text,
      kind: c.kind,
      occurrences: c.occurrences,
      students: c.students.size,
      share: max > 0 ? c.occurrences / max : 0,
    }))
    .sort((a, b) => b.occurrences - a.occurrences || a.text.localeCompare(b.text, 'it'))
}
