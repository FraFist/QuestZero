// Date dette come le diciamo a voce ("domani alle 9:00", "Venerdì 18 dicembre"), sempre nel
// fuso di Roma. Usate dalle pagine del formatore. Funzioni pure, testate in quando.test.ts.

const ZONE = 'Europe/Rome'
const keyFmt = new Intl.DateTimeFormat('en-CA', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone: ZONE })
const clockFmt = new Intl.DateTimeFormat('it-IT', { hour: 'numeric', minute: '2-digit', timeZone: ZONE })
const dmFmt = new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'long', timeZone: ZONE })
const dmyFmt = new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'long', year: 'numeric', timeZone: ZONE })
const wdFmt = new Intl.DateTimeFormat('it-IT', { weekday: 'long', day: 'numeric', month: 'long', timeZone: ZONE })
const wdyFmt = new Intl.DateTimeFormat('it-IT', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric', timeZone: ZONE })

/** Giorno a Roma, "2026-12-21": per raggruppare e confrontare giorni. */
export function dayKey(d: string | Date): string {
  return keyFmt.format(new Date(d))
}

/** Giorni di calendario da `from` a `to` (chiavi "AAAA-MM-GG"). */
function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T12:00:00Z`) - Date.parse(`${from}T12:00:00Z`)) / 86400000)
}

const cap = (s: string) => s.charAt(0).toUpperCase() + s.slice(1)

/** "9:00" */
export function clock(iso: string): string {
  return clockFmt.format(new Date(iso))
}

/** "21 dicembre 2026" */
export function longDate(iso: string): string {
  return dmyFmt.format(new Date(iso))
}

/** "oggi", "domani", "ieri", "18 dicembre" (con l'anno se non è quello di adesso). */
export function relDay(iso: string, now: Date): string {
  const k = dayKey(iso)
  const today = dayKey(now)
  const diff = daysBetween(today, k)
  if (diff === 0) return 'oggi'
  if (diff === 1) return 'domani'
  if (diff === -1) return 'ieri'
  return k.slice(0, 4) === today.slice(0, 4) ? dmFmt.format(new Date(iso)) : dmyFmt.format(new Date(iso))
}

/** "domani alle 9:00", "7 gennaio alle 14:00". */
export function whenAt(iso: string, now: Date): string {
  return `${relDay(iso, now)} alle ${clock(iso)}`
}

/** Titolo di un gruppo per giorno: "Oggi", "Ieri", "Venerdì 18 dicembre". */
export function dayTitle(iso: string, now: Date): string {
  const r = relDay(iso, now)
  if (r === 'oggi' || r === 'ieri' || r === 'domani') return cap(r)
  const sameYear = dayKey(iso).slice(0, 4) === dayKey(now).slice(0, 4)
  return cap((sameYear ? wdFmt : wdyFmt).format(new Date(iso)))
}

/** "martedì 22 dicembre", per schede ed elenchi del Calendario. */
export function weekdayDate(iso: string): string {
  return wdFmt.format(new Date(iso))
}
