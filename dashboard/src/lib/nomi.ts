// Nome e cognome degli studenti nelle pagine del formatore (punto 1 di docs/da-fare.md, RF-20).
// Gli studenti registrati prima hanno solo il codice: finché il nome non viene aggiunto si mostra
// quello. Il nome resta nella dashboard, nel PDF e nel file per Excel: mai nel visore né in xAPI
// (RNF-19). Funzioni pure, testate in nomi.test.ts; la lettura dal database è in nomiData.ts.

export interface Persona {
  code: string
  firstName: string | null
  lastName: string | null
}

/** Colonne del profilo che servono per nome e codice. */
export const PERSON_COLUMNS = 'id, participant_code, first_name, last_name'

export function personaDa(row: { participant_code: string | null; first_name?: string | null; last_name?: string | null }): Persona {
  return { code: row.participant_code ?? '', firstName: row.first_name ?? null, lastName: row.last_name ?? null }
}

/** "Anna Neri", oppure null se lo studente non ha ancora un nome. */
export function nomeCompleto(p: Pick<Persona, 'firstName' | 'lastName'> | null | undefined): string | null {
  const f = p?.firstName?.trim() ?? ''
  const l = p?.lastName?.trim() ?? ''
  return f || l ? `${f} ${l}`.trim() : null
}

/** Come si chiama lo studente in una riga: il nome, o il codice se il nome manca. */
export function etichetta(p: Persona): string {
  return nomeCompleto(p) ?? p.code
}

/** Testo su cui cercare: nome, cognome e codice. */
export function testoRicerca(p: Persona): string {
  return `${p.firstName ?? ''} ${p.lastName ?? ''} ${p.code}`
}

/** Per ordinare: cognome, poi nome; chi non ha un nome va dopo, in ordine di codice. */
export function confrontaPersone(a: Persona, b: Persona): number {
  const na = nomeCompleto(a)
  const nb = nomeCompleto(b)
  if (na && !nb) return -1
  if (!na && nb) return 1
  if (na && nb) {
    const byLast = (a.lastName ?? '').localeCompare(b.lastName ?? '', 'it', { sensitivity: 'base' })
    if (byLast) return byLast
    const byFirst = (a.firstName ?? '').localeCompare(b.firstName ?? '', 'it', { sensitivity: 'base' })
    if (byFirst) return byFirst
  }
  return a.code.localeCompare(b.code, 'it', { numeric: true })
}
