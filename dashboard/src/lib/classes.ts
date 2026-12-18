// Classi del formatore (RF-31): un nome, uno scenario, più studenti. Le regole vere sono nel
// database (RLS e controlli della migrazione 12); qui solo lettura, scrittura e testi.

export interface ClassItem {
  id: string
  name: string
  scenario_id: string
  /** Corso della classe (RF-32); null per le classi solo con lo scenario. */
  course_id: string | null
  /** Situazioni abilitate (RF-39); null = tutte quelle del catalogo. */
  situation_ids: string[] | null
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
    if (!a.participantId || !members.has(a.participantId) || a.outcome === 'in-corso') continue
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

/**
 * Colore della testata di una classe, sempre lo stesso per la stessa classe: aiuta a
 * riconoscerla a colpo d'occhio nella griglia. Toni scuri, con il testo bianco leggibile.
 */
export const CLASS_COLORS = ['#2b50ff', '#0b1026', '#0a6b3b', '#1f3a93', '#5b2bb5', '#8a3b12'] as const

export function classColor(id: string): string {
  let h = 0
  for (const ch of id) h = (h * 31 + ch.charCodeAt(0)) >>> 0
  return CLASS_COLORS[h % CLASS_COLORS.length]
}
