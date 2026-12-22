// Scheda Partecipanti della classe (migrazioni 24 e 25, RF-44, RF-45): chi c'è, con nome e cognome; per
// i formatori anche ente, descrizione ed email di contatto, se le hanno scritte. Mai codici né risultati dei compagni (RNF-11, RNF-19): la funzione del database non li dà.
import { initials } from './format'

export interface Persona {
  kind: 'trainer' | 'student'
  name: string
  /** Lo studente non ha ancora nome e cognome: si scrive senza inventarli. */
  senzaNome: boolean
  isMe: boolean
  /** Solo formatori (RF-45): descrizione ed email di contatto scritte da loro, ente. */
  bio: string | null
  contactEmail: string | null
  ente: string | null
  /** Id della persona, solo per i formatori della classe; per lo studente è sempre null. */
  id: string | null
  /** Formatore principale della classe (RF-46). */
  principale: boolean
}

export interface RigaPersona {
  kind: string
  first_name: string | null
  last_name: string | null
  is_me: boolean
  bio?: string | null
  contact_email?: string | null
  organization?: string | null
  person_id?: string | null
  is_owner?: boolean
}

/** Righe del database in persone: formatori prima (il principale in testa), poi studenti in ordine di cognome. */
export function persone(rows: RigaPersona[]): Persona[] {
  const out = rows.map((r) => {
    const name = [r.first_name, r.last_name].map((x) => x?.trim()).filter(Boolean).join(' ')
    return {
      kind: r.kind === 'trainer' ? ('trainer' as const) : ('student' as const),
      name: name || (r.kind === 'trainer' ? 'Formatore' : 'Nome non ancora inserito'),
      senzaNome: !name,
      isMe: r.is_me,
      bio: r.bio?.trim() || null,
      contactEmail: r.contact_email?.trim() || null,
      ente: r.organization?.trim() || null,
      id: r.person_id ?? null,
      principale: r.kind === 'trainer' && r.is_owner === true,
      cognome: (r.last_name ?? '').trim(),
    }
  })
  out.sort(
    (a, b) =>
      (a.kind === b.kind ? 0 : a.kind === 'trainer' ? -1 : 1) ||
      Number(b.principale) - Number(a.principale) ||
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

/** Riga sotto il nome nel pop-up. */
export function ruolo(p: Persona): string {
  if (p.kind === 'student') return 'Studente in questa classe'
  return p.ente ? `Formatore, ${p.ente}` : 'Formatore'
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
