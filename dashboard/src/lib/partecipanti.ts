// Scheda Partecipanti della classe dello studente (migrazione 24, RF-31): chi c'è, solo con nome e
// cognome. Mai codici né risultati dei compagni (RNF-11, RNF-19): la funzione del database non li dà.
import { initials } from './format'

export interface Persona {
  kind: 'trainer' | 'student'
  name: string
  /** Lo studente non ha ancora nome e cognome: si scrive senza inventarli. */
  senzaNome: boolean
  isMe: boolean
}

export interface RigaPersona {
  kind: string
  first_name: string | null
  last_name: string | null
  is_me: boolean
}

/** Righe del database in persone: formatori prima, poi studenti in ordine di cognome. */
export function persone(rows: RigaPersona[]): Persona[] {
  const out = rows.map((r) => {
    const name = [r.first_name, r.last_name].map((x) => x?.trim()).filter(Boolean).join(' ')
    return {
      kind: r.kind === 'trainer' ? ('trainer' as const) : ('student' as const),
      name: name || (r.kind === 'trainer' ? 'Formatore' : 'Nome non ancora inserito'),
      senzaNome: !name,
      isMe: r.is_me,
      cognome: (r.last_name ?? '').trim(),
    }
  })
  out.sort(
    (a, b) =>
      (a.kind === b.kind ? 0 : a.kind === 'trainer' ? -1 : 1) ||
      Number(a.senzaNome) - Number(b.senzaNome) ||
      a.cognome.localeCompare(b.cognome, 'it') ||
      a.name.localeCompare(b.name, 'it'),
  )
  return out.map(({ cognome: _c, ...p }) => p)
}

/** Ricerca per nome, senza badare a maiuscole e accenti. */
export function cercaPersone(list: Persona[], q: string): Persona[] {
  const norm = (s: string) => s.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()
  const t = norm(q.trim())
  return t ? list.filter((p) => !p.senzaNome && norm(p.name).includes(t)) : list
}

/** Iniziali per il tondo; senza nome un trattino. */
export function sigla(p: Persona): string {
  return p.senzaNome ? '–' : initials(p.name)
}

/** Colore del tondo, sempre lo stesso per lo stesso nome. */
export function tinta(name: string, n: number): number {
  let h = 0
  for (const c of name) h = (h * 31 + c.charCodeAt(0)) >>> 0
  return h % n
}
