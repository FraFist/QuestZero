// Date, durate e tempi in italiano, sempre nel fuso di Roma (dove si tiene la formazione).
// Funzioni pure, testate in format.test.ts.

const ZONE = 'Europe/Rome'

const dateFmt = new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'short', year: 'numeric', timeZone: ZONE })
const dateTimeFmt = new Intl.DateTimeFormat('it-IT', {
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
  timeZone: ZONE,
})
const dayMonthFmt = new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'short', timeZone: ZONE })
const timeFmt = new Intl.DateTimeFormat('it-IT', { hour: '2-digit', minute: '2-digit', timeZone: ZONE })

/** "25 nov 2026" */
export function formatDate(iso: string): string {
  return dateFmt.format(new Date(iso))
}

/** "25 nov", per le colonne strette */
export function formatDayMonth(iso: string): string {
  return dayMonthFmt.format(new Date(iso))
}

/** "25 nov, 14:05" */
export function formatDateTime(iso: string): string {
  return dateTimeFmt.format(new Date(iso))
}

const fullFmt = new Intl.DateTimeFormat('it-IT', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  timeZone: ZONE,
})

/** "25 nov 2026, 14:05" (documenti da archiviare, es. il report PDF) */
export function formatDateTimeFull(iso: string): string {
  return fullFmt.format(new Date(iso))
}

const clockFmt = new Intl.DateTimeFormat('it-IT', {
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  timeZone: ZONE,
})

/** "14:05:32" (elenco degli eventi dal vivo) */
export function formatClock(iso: string): string {
  return clockFmt.format(new Date(iso))
}

/** "14:05" */
export function formatTime(iso: string): string {
  return timeFmt.format(new Date(iso))
}

/** Durata in millisecondi → "4:07" (minuti:secondi) o "1:02:07" oltre l'ora. Negativa → "0:00". */
export function formatDuration(ms: number): string {
  const total = Math.max(0, Math.floor(ms / 1000))
  const h = Math.floor(total / 3600)
  const m = Math.floor((total % 3600) / 60)
  const s = total % 60
  const ss = String(s).padStart(2, '0')
  return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${ss}` : `${m}:${ss}`
}

/**
 * Sigla per l'avatar: le iniziali di nome e cognome ("Anna Bianchi" → "AB"), oppure le ultime
 * cifre di un codice studente ("MR-004" → "04"). Mai dati personali in più di quelli mostrati.
 */
export function initials(label: string): string {
  const t = label.trim()
  if (!t) return '·'
  const digits = t.match(/(\d{1,2})\D*$/)
  if (/^[A-Za-z]{0,4}[-_]?\d+$/.test(t) && digits) return digits[1].padStart(2, '0')
  const words = t.split(/\s+/).filter((w) => /[A-Za-zÀ-ÿ]/.test(w[0]))
  if (words.length === 0) return t.slice(0, 2).toUpperCase()
  return (words[0][0] + (words.length > 1 ? words[words.length - 1][0] : (words[0][1] ?? ''))).toUpperCase()
}

/** Saluto secondo l'ora del giorno. */
export function greeting(now: Date): string {
  const h = now.getHours()
  if (h < 13) return 'Buongiorno'
  if (h < 18) return 'Buon pomeriggio'
  return 'Buonasera'
}
