// Letture complete dal database (RF-30, RNF-14). Supabase restituisce al massimo 1000 righe per
// richiesta, senza avvisare, e rifiuta gli indirizzi troppo lunghi (un filtro con centinaia di id).
// Qui si legge a pagine e a gruppi, così report, classi ed elenchi non perdono prove.
// Funzioni pure rispetto al client, testate in righe.test.ts.

/** Righe per pagina: il massimo di Supabase (max_rows in backend/supabase/config.toml). */
export const PAGINA = 1000
/** Id per richiesta: 100 UUID stanno in un indirizzo di circa 4000 caratteri. */
export const GRUPPO = 100
/** Richieste insieme: abbastanza per non aspettare, poche per non ingolfare il database. */
const INSIEME = 6

interface Risposta<T> {
  data: T[] | null
  error: unknown
}

export interface Lettura<T> {
  data: T[]
  /** true se almeno una richiesta non è riuscita: i dati sono parziali. */
  error: boolean
}

/**
 * Tutte le righe di una richiesta, una pagina alla volta. La richiesta deve avere un ordine
 * stabile (con un id alla fine), altrimenti tra una pagina e l'altra si perdono o ripetono righe.
 */
export async function tutteLeRighe<T>(pagina: (da: number, a: number) => PromiseLike<Risposta<T>>): Promise<Lettura<T>> {
  const data: T[] = []
  for (;;) {
    const res = await pagina(data.length, data.length + PAGINA - 1)
    if (res.error) return { data, error: true }
    const righe = res.data ?? []
    data.push(...righe)
    if (righe.length < PAGINA) return { data, error: false }
  }
}

/** Come tutteLeRighe, per un filtro `in` con tanti id: li divide in gruppi, senza ripetizioni. */
export async function righePerId<T>(
  ids: (string | null | undefined)[],
  pagina: (gruppo: string[], da: number, a: number) => PromiseLike<Risposta<T>>,
): Promise<Lettura<T>> {
  const unici = [...new Set(ids.filter((x): x is string => Boolean(x)))]
  const gruppi: string[][] = []
  for (let i = 0; i < unici.length; i += GRUPPO) gruppi.push(unici.slice(i, i + GRUPPO))
  const out: Lettura<T> = { data: [], error: false }
  for (let i = 0; i < gruppi.length; i += INSIEME) {
    const parti = await Promise.all(gruppi.slice(i, i + INSIEME).map((g) => tutteLeRighe<T>((da, a) => pagina(g, da, a))))
    for (const p of parti) {
      out.data.push(...p.data)
      out.error ||= p.error
    }
  }
  return out
}
