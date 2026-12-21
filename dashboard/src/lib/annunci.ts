// Annunci nella bacheca della classe (RF-42, punto 3 di docs/da-fare.md): avviso, nuovo incontro
// (un vero incontro, RF-34) e lezione consigliata. Le regole vere sono nel database
// (migrazione 21); qui tipi, testi e controlli prima dell'invio. Funzioni pure.
import type { Meeting } from './courses'

export type TipoAnnuncio = 'avviso' | 'incontro' | 'lezione'

export const TIPI_ANNUNCIO: { value: TipoAnnuncio; label: string; title: string }[] = [
  { value: 'avviso', label: 'Avviso', title: 'Avviso' },
  { value: 'incontro', label: 'Incontro', title: 'Nuovo incontro' },
  { value: 'lezione', label: 'Lezione', title: 'Lezione consigliata' },
]

/** Lunghezza massima del messaggio (vincolo class_posts_body_format). */
export const BODY_MAX = 2000

export interface Annuncio {
  id: string
  kind: TipoAnnuncio
  body: string | null
  meetingId: string | null
  lessonId: string | null
  createdAt: string
  /** Nome di chi l'ha scritto; null se non si può leggere. */
  author: string | null
}

export function titoloAnnuncio(kind: TipoAnnuncio): string {
  return TIPI_ANNUNCIO.find((t) => t.value === kind)?.title ?? 'Annuncio'
}

/** Gli annunci dal più recente; quelli di incontri che non esistono più restano fuori. */
export function annunciDaMostrare(posts: Annuncio[], meetings: Pick<Meeting, 'id'>[]): Annuncio[] {
  const ids = new Set(meetings.map((m) => m.id))
  return posts
    .filter((p) => p.kind !== 'incontro' || (p.meetingId !== null && ids.has(p.meetingId)))
    .sort((a, b) => b.createdAt.localeCompare(a.createdAt) || a.id.localeCompare(b.id))
}

/** Errore del messaggio di un avviso o di una lezione consigliata; null se va bene. */
export function checkBody(kind: TipoAnnuncio, body: string): string | null {
  const t = body.trim()
  if (kind === 'avviso' && !t) return 'Scrivi il messaggio.'
  if (t.length > BODY_MAX) return `Il messaggio è troppo lungo: massimo ${BODY_MAX} caratteri.`
  return null
}
