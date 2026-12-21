// Ricerca nelle pagine del formatore: tutte le parole scritte devono comparire, senza badare
// a maiuscole e accenti ("cosi" trova "così"). Funzione pura, testata in cerca.test.ts.
const norm = (s: string) => s.toLocaleLowerCase('it').normalize('NFD').replace(/[\u0300-\u036f]/g, '')

export function matchesWords(text: string, query: string): boolean {
  const words = norm(query).trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return true
  const t = norm(text)
  return words.every((w) => t.includes(w))
}

/** "1 studente", "12 studenti". */
export function plural(n: number, one: string, many: string): string {
  return `${n} ${n === 1 ? one : many}`
}
