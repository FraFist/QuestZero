// Classi del formatore (RF-31): un nome, uno scenario, più studenti. Le regole vere sono nel
// database (RLS e controlli della migrazione 12); qui solo lettura, scrittura e testi.

export interface ClassItem {
  id: string
  name: string
  scenario_id: string
  trainer_id: string
  created_at: string
  archived_at: string | null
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

