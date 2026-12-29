// Elenco delle sessioni del formatore (punto 10 di docs/da-fare.md): esito dell'ultimo tentativo
// (deciso da Francesco), sessioni dal vivo in alto, le altre divise per giorno.
// Funzioni pure, testate in elencoSessioni.test.ts. L'esito è quello del visore (RF-8).
import { outcomeOf } from './results'
import type { AttemptSummary } from './sessionList'
import { dayKey } from './quando'

/** Una sessione resta "aperta" per 2 ore dall'ultimo segnale: una dimenticata non resta accesa. */
export const OPEN_WINDOW_MS = 2 * 60 * 60 * 1000

/** 'gu': solo partita guidata completata, senza esito (RF-50). */
export type Esito = 'ok' | 'ko' | 'in' | 'gu' | 'no'

export const ESITI: { value: Esito; label: string }[] = [
  { value: 'ok', label: 'Superata' },
  { value: 'ko', label: 'Da ripetere' },
  { value: 'in', label: 'Interrotta' },
  { value: 'gu', label: 'Con la guida' },
  { value: 'no', label: 'Mai iniziata' },
]

/** Esito di una sessione non più dal vivo, dal suo ultimo tentativo. */
export function esitoDi(attempt: Pick<AttemptSummary, 'ended_at' | 'end_reason' | 'outcome'> | undefined): Esito {
  if (!attempt) return 'no'
  const o = outcomeOf(attempt)
  if (o === 'superato') return 'ok'
  if (o === 'non-superato') return 'ko'
  if (o === 'guidata') return 'gu'
  // Un tentativo rimasto a metà in una sessione ferma conta come interrotto.
  return 'in'
}

/** "Superata, 2 errori", "Interrotta", "Mai iniziata". */
export function esitoTesto(e: Esito, errors: number): string {
  const label = ESITI.find((x) => x.value === e)?.label ?? ''
  if ((e === 'ok' || e === 'ko') && errors > 0) return `${label}, ${errors} ${errors === 1 ? 'errore' : 'errori'}`
  return label
}

/** Dal vivo: aperta e con un segnale del visore (o creata) nelle ultime 2 ore, come nel menu. */
export function isLive(s: { status: string; last_activity_at: string }, now: number): boolean {
  return s.status !== 'closed' && now - Date.parse(s.last_activity_at) <= OPEN_WINDOW_MS
}

/** Gruppi per giorno (fuso di Roma), dal più recente; dentro il giorno l'ordine resta quello dato. */
export function perGiorno<T extends { createdAt: string }>(items: T[]): { day: string; items: T[] }[] {
  const groups: { day: string; items: T[] }[] = []
  for (const it of items) {
    const day = dayKey(it.createdAt)
    const last = groups[groups.length - 1]
    if (last && last.day === day) last.items.push(it)
    else groups.push({ day, items: [it] })
  }
  return groups
}

/** "1:04", "12:30", "1:02:05": da quanto è in corso. */
export function durata(ms: number): string {
  const s = Math.max(0, Math.floor(ms / 1000))
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  const ss = String(s % 60).padStart(2, '0')
  return h ? `${h}:${String(m).padStart(2, '0')}:${ss}` : `${m}:${ss}`
}
