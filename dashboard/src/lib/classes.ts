// Classi del formatore (RF-31): un nome, uno scenario, più studenti. Le regole vere sono nel
// database (RLS e controlli della migrazione 12); qui solo lettura, scrittura e testi.

export interface ClassItem {
  id: string
  name: string
  scenario_id: string
  /** Corso della classe (RF-32); null per le classi solo con lo scenario. */
  course_id: string | null
  trainer_id: string
  created_at: string
  archived_at: string | null
  /** Allenamento nel browser acceso per la classe (RF-47). */
  browser_training: boolean
  /** Tinta della copertina, 0-5 (punto 4, migrazione 19). */
  cover_tint: number
  /** Disegno della copertina, 0-5 (punto 4, migrazione 19). */
  cover_drawing: number
  /** Immagine propria del banner (punto 5, migrazione 22): percorso nello spazio copertine. */
  cover_image: string | null
  /** Posizione verticale dell'immagine, 0-100. */
  cover_position: number
  /** Studenti iscritti. */
  memberIds: string[]
}

/** Controllo del nome prima dell'invio: null se va bene, altrimenti il messaggio. */
export function validateClassName(name: string): string | null {
  const n = name.trim()
  if (!n) return 'Scrivi il nome della classe.'
  if (n.length > 80) return 'Il nome è troppo lungo: massimo 80 caratteri.'
  return null
}

/** Classi attive prima, poi archiviate; dentro ciascun gruppo la più recente prima. */
export function sortClasses<T extends Pick<ClassItem, 'archived_at' | 'created_at'>>(list: T[]): T[] {
  return [...list].sort(
    (a, b) => Number(Boolean(a.archived_at)) - Number(Boolean(b.archived_at)) || b.created_at.localeCompare(a.created_at),
  )
}

/** "12 studenti" / "1 studente" / "Nessuno studente". */
export function membersLabel(n: number): string {
  return n === 0 ? 'Nessuno studente' : `${n} ${n === 1 ? 'studente' : 'studenti'}`
}


export interface ClassOverview {
  students: number
  /** Studenti senza lezioni "prima del visore" da fare; null se il materiale non c'è. */
  ready: number | null
  /** Studenti con almeno una simulazione conclusa o interrotta nella classe. */
  tried: number
  /** Studenti che hanno superato lo scenario almeno una volta nella classe. */
  passed: number
}

/**
 * Numeri della panoramica di classe (RF-31, RF-26). Contano solo gli iscritti attuali:
 * i tentativi di chi è uscito dalla classe restano nel riepilogo ma non qui.
 */
export function classOverview(
  memberIds: string[],
  missingBefore: ((participantId: string) => number) | null,
  attempts: { participantId: string | null; outcome: string }[],
): ClassOverview {
  const members = new Set(memberIds)
  const tried = new Set<string>()
  const passed = new Set<string>()
  for (const a of attempts) {
    if (!a.participantId || !members.has(a.participantId) || a.outcome === 'in-corso' || a.outcome === 'guidata') continue
    tried.add(a.participantId)
    if (a.outcome === 'superato') passed.add(a.participantId)
  }
  return {
    students: members.size,
    ready: missingBefore ? memberIds.filter((id) => missingBefore(id) === 0).length : null,
    tried: tried.size,
    passed: passed.size,
  }
}

/** Una riga dell'elenco delle classi, con i testi già pronti. */
export interface ClassRow {
  id: string
  name: string
  course: string
  trainer: string
  students: number
  next: string | null
}

/** Ricerca nell'elenco: tutte le parole scritte devono comparire in nome, corso o formatore. */
export function filterClassRows(rows: ClassRow[], query: string): ClassRow[] {
  const words = query.trim().toLocaleLowerCase('it').split(/\s+/).filter(Boolean)
  return rows.filter((r) => {
    const text = `${r.name} ${r.course} ${r.trainer}`.toLocaleLowerCase('it')
    return words.every((w) => text.includes(w))
  })
}
