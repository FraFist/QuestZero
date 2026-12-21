// Il proprio nome di formatori e amministratori (punto 6 di docs/da-fare.md): nome e cognome,
// che insieme formano il nome mostrato nella dashboard. Le regole vere sono nel database
// (migrazione 20, funzione set_my_name); qui solo i controlli prima dell'invio e i testi.
/** Come per gli studenti (lib/students.ts): massimo 40 caratteri per campo. */
export const NAME_MAX = 40

export interface NomeProprio {
  firstName: string
  lastName: string
}

/** Nome e cognome da mostrare nel modulo: quelli salvati o, se mancano, il nome mostrato diviso. */
export function nomeIniziale(p: { first_name: string | null; last_name: string | null; display_name: string | null }): NomeProprio {
  if (p.first_name && p.last_name) return { firstName: p.first_name, lastName: p.last_name }
  const parts = (p.display_name ?? '').trim().split(/\s+/).filter(Boolean)
  if (parts.length < 2) return { firstName: parts[0] ?? '', lastName: '' }
  return { firstName: parts.slice(0, -1).join(' '), lastName: parts[parts.length - 1] }
}

/** Errori di nome e cognome, vuoto se va bene. */
export function controllaNome(n: NomeProprio): Partial<Record<keyof NomeProprio, string>> {
  const errors: Partial<Record<keyof NomeProprio, string>> = {}
  if (!n.firstName.trim()) errors.firstName = 'Scrivi il nome.'
  else if (n.firstName.trim().length > NAME_MAX) errors.firstName = `Il nome è troppo lungo: massimo ${NAME_MAX} caratteri.`
  if (!n.lastName.trim()) errors.lastName = 'Scrivi il cognome.'
  else if (n.lastName.trim().length > NAME_MAX) errors.lastName = `Il cognome è troppo lungo: massimo ${NAME_MAX} caratteri.`
  return errors
}
