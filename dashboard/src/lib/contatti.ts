// Descrizione ed email di contatto del formatore (RF-45), facoltative. L'email non è quella di accesso.

export interface Contatti {
  bio: string
  email: string
}

export const BIO_MAX = 280
const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/

/** Errori per campo; vuoto se si può salvare. Le stesse regole sono nel database (migrazione 25). */
export function controllaContatti(c: Contatti): Partial<Record<keyof Contatti, string>> {
  const out: Partial<Record<keyof Contatti, string>> = {}
  if (c.bio.trim().length > BIO_MAX) out.bio = `La descrizione è troppo lunga: massimo ${BIO_MAX} caratteri.`
  const e = c.email.trim()
  if (e && (!EMAIL.test(e) || e.length > 254)) out.email = 'Controlla l’email: deve essere come nome@esempio.it.'
  return out
}
