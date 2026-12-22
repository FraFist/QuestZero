// Date dette come le diciamo a voce, sempre nel fuso di Roma: l'unico posto che scrive le date
// delle pagine (docs/da-fare-studente.md, punto 1b). "oggi alle 9", "domani alle 14:30",
// "giovedì alle 14" nei sette giorni dopo, poi "giovedì 7 gennaio alle 14"; l'anno solo se non è
// quello in corso. Funzioni pure, testate in quando.test.ts.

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

/** "9:00", per le colonne degli orari. */
export function clock(iso: string): string {
  return clockFmt.format(new Date(iso))
}

/** "9" o "14:30": l'ora dentro una frase ("alle 9"), senza ":00" sulle ore piene. */
export function ora(iso: string): string {
  return clock(iso).replace(/:00$/, '')
}

const wdOnlyFmt = new Intl.DateTimeFormat('it-IT', { weekday: 'long', timeZone: ZONE })

/** "21 dicembre 2026" */
export function longDate(iso: string): string {
  return dmyFmt.format(new Date(iso))
}

/**
 * "oggi", "domani", "ieri"; nei sette giorni dopo il giorno della settimana ("giovedì"); più
 * avanti giorno e data ("giovedì 7 gennaio"); prima di ieri la data ("18 dicembre"). L'anno solo
 * se non è quello di adesso.
 */
export function relDay(iso: string, now: Date): string {
  const k = dayKey(iso)
  const today = dayKey(now)
  const diff = daysBetween(today, k)
  if (diff === 0) return 'oggi'
  if (diff === 1) return 'domani'
  if (diff === -1) return 'ieri'
  const sameYear = k.slice(0, 4) === today.slice(0, 4)
  if (diff > 1 && diff < 7) return wdOnlyFmt.format(new Date(iso))
  if (diff >= 7) return (sameYear ? wdFmt : wdyFmt).format(new Date(iso))
  return sameYear ? dmFmt.format(new Date(iso)) : dmyFmt.format(new Date(iso))
}

/** "domani alle 9", "giovedì alle 14:30", "giovedì 7 gennaio alle 14". */
export function whenAt(iso: string, now: Date): string {
  return `${relDay(iso, now)} alle ${ora(iso)}`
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
