// Calendario degli incontri del formatore (RF-41): griglia del mese, ora di Roma per il modulo,
// controlli del modulo. Funzioni pure, testate in calendario.test.ts.

const ZONE = 'Europe/Rome'
const partsFmt = new Intl.DateTimeFormat('en-GB', {
  timeZone: ZONE,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})
const monthFmt = new Intl.DateTimeFormat('it-IT', { month: 'long', year: 'numeric', timeZone: 'UTC' })

export const WEEKDAYS = ['Lunedì', 'Martedì', 'Mercoledì', 'Giovedì', 'Venerdì', 'Sabato', 'Domenica']

export interface Mese {
  year: number
  /** 0 = gennaio */
  month: number
}

const pad = (n: number) => String(n).padStart(2, '0')
const keyOfUtc = (d: Date) => `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())}`

/** "2026-12" */
export function monthKey(m: Mese): string {
  return `${m.year}-${pad(m.month + 1)}`
}

/** Il mese di un giorno "AAAA-MM-GG". */
export function monthOf(day: string): Mese {
  return { year: Number(day.slice(0, 4)), month: Number(day.slice(5, 7)) - 1 }
}

export function shiftMonth(m: Mese, n: number): Mese {
  const d = new Date(Date.UTC(m.year, m.month + n, 1))
  return { year: d.getUTCFullYear(), month: d.getUTCMonth() }
}

/** "Dicembre 2026" */
export function monthTitle(m: Mese): string {
  const s = monthFmt.format(new Date(Date.UTC(m.year, m.month, 15)))
  return s.charAt(0).toUpperCase() + s.slice(1)
}

/** Settimane del mese da lunedì a domenica, con i giorni dei mesi vicini che le completano. */
export function monthGrid(m: Mese): string[][] {
  const first = new Date(Date.UTC(m.year, m.month, 1))
  const start = new Date(first)
  start.setUTCDate(1 - ((first.getUTCDay() + 6) % 7))
  const last = keyOfUtc(new Date(Date.UTC(m.year, m.month + 1, 0)))
  const weeks: string[][] = []
  const d = start
  do {
    const week: string[] = []
    for (let i = 0; i < 7; i++) {
      week.push(keyOfUtc(d))
      d.setUTCDate(d.getUTCDate() + 1)
    }
    weeks.push(week)
  } while (keyOfUtc(d) <= last)
  return weeks
}

/** Giorno e ora a Roma di un istante, per riempire il modulo: { day: "2026-12-22", time: "09:00" }. */
export function romeParts(iso: string): { day: string; time: string } {
  const p = Object.fromEntries(partsFmt.formatToParts(new Date(iso)).map((x) => [x.type, x.value]))
  return { day: `${p.year}-${p.month}-${p.day}`, time: `${p.hour}:${p.minute}` }
}

/** Istante preciso (ISO) di un giorno e un'ora detti a Roma, con l'ora legale giusta. */
export function romeInstant(day: string, time: string): string {
  const [y, mo, d] = day.split('-').map(Number)
  const [h, mi] = time.split(':').map(Number)
  const wanted = Date.UTC(y, mo - 1, d, h, mi)
  let t = wanted
  // Due passaggi bastano: lo scarto di Roma è +1 o +2 ore.
  for (let i = 0; i < 2; i++) {
    const p = romeParts(new Date(t).toISOString())
    const [py, pmo, pd] = p.day.split('-').map(Number)
    const [ph, pmi] = p.time.split(':').map(Number)
    t += wanted - Date.UTC(py, pmo - 1, pd, ph, pmi)
  }
  return new Date(t).toISOString()
}

export type CampoIncontro = 'day' | 'time' | 'place'

/** Controllo del modulo dell'incontro: il primo campo sbagliato e il messaggio, o null. */
export function checkMeeting(
  v: { day: string; time: string; place: string },
  today: string,
): { field: CampoIncontro; message: string } | null {
  if (!v.day) return { field: 'day', message: 'Scegli il giorno.' }
  if (v.day < today) return { field: 'day', message: 'Il giorno è già passato: scegline un altro.' }
  if (!v.time) return { field: 'time', message: "Scegli l'ora." }
  if (!v.place.trim()) return { field: 'place', message: 'Scrivi il luogo.' }
  return null
}
