// Scheda dello studente nella parte del formatore (punto 17 di docs/da-fare.md, RF-17): prove nel
// visore, errori da rivedere insieme e classi. Niente avanzamento nelle lezioni (punto 8).
// Esito e indicatori sono quelli del visore (RF-8). Funzioni pure, testate in schedaStudente.test.ts.
import { esitoDi, esitoTesto, type Esito } from './elencoSessioni'
import { plural } from './cerca'
import type { AttemptError, AttemptOverview } from './results'

export interface Prova {
  attemptId: string
  sessionId: string
  scenarioId: string
  startedAt: string
  esito: Esito | 'on'
  errors: number
  /** Durata in millisecondi, null se il visore non l'ha mandata. */
  ms: number | null
  points: number
  /** Partita guidata (RF-50): senza esito, con gli aiuti ricevuti. */
  guided: boolean
  helps: number
}

/** Prove dalla più recente; un tentativo non finito è "in corso" (on). */
export function prove(attempts: AttemptOverview[]): Prova[] {
  return [...attempts]
    .filter((a) => a.attempt_id && a.session_id && a.started_at)
    .sort((a, b) => (b.started_at ?? '').localeCompare(a.started_at ?? ''))
    .map((a) => ({
      attemptId: a.attempt_id as string,
      sessionId: a.session_id as string,
      scenarioId: a.scenario_id ?? '',
      startedAt: a.started_at as string,
      esito: a.ended_at ? esitoDi(a) : 'on',
      errors: a.errors_total ?? 0,
      ms: a.completion_time_ms ?? (a.ended_at && a.started_at ? Date.parse(a.ended_at) - Date.parse(a.started_at) : null),
      points: a.points_total ?? 0,
      guided: a.guided === true,
      helps: a.helps_total ?? 0,
    }))
}

/** "5 prove: 2 superate, 2 da ripetere, 1 interrotta. In più 1 con la guida." */
export function fraseProve(tutte: Prova[]): string {
  if (!tutte.length) return ''
  const list = tutte.filter((p) => !p.guided)
  const guidate = tutte.length - list.length
  if (!list.length) return `${plural(guidate, 'partita', 'partite')} con la guida, ancora nessuna prova senza.`
  const n = (e: Prova['esito']) => list.filter((p) => p.esito === e).length
  const parts = [
    n('ok') && plural(n('ok'), 'superata', 'superate'),
    n('ko') && `${n('ko')} da ripetere`,
    n('in') && plural(n('in'), 'interrotta', 'interrotte'),
    n('on') && `${n('on')} in corso`,
  ].filter(Boolean)
  return `${plural(list.length, 'prova', 'prove')}: ${parts.join(', ')}.${guidate ? ` In più ${plural(guidate, 'partita', 'partite')} con la guida.` : ''}`
}

/** "Superata, 2 errori", "In corso", "Con la guida, completata". */
export function testoEsito(p: Prova): string {
  if (p.guided) return `Con la guida, ${p.esito === 'on' ? 'in corso' : p.esito === 'in' ? 'interrotta' : 'completata'}`
  return p.esito === 'on' ? 'In corso' : esitoTesto(p.esito, p.errors)
}

/** "2:41 minuti" o "1:02:05 ore". */
export function tempoProva(ms: number | null): string | null {
  if (ms === null || ms < 0) return null
  const s = Math.floor(ms / 1000)
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  const ss = String(s % 60).padStart(2, '0')
  return h ? `${h}:${String(m).padStart(2, '0')}:${ss} ore` : `${m}:${ss} minuti`
}

/** Errori ripetuti nelle prove, dal più frequente: i primi `max` da rivedere insieme. */
export function daRivedere(errors: AttemptError[], max = 5): { key: string; label: string; volte: number }[] {
  const counts = new Map<string, { key: string; label: string; volte: number }>()
  for (const e of errors) {
    if (!e.code) continue
    const key = `${e.kind}:${e.code}`
    const c = counts.get(key) ?? { key, label: e.label ?? e.code, volte: 0 }
    c.volte++
    counts.set(key, c)
  }
  return [...counts.values()].sort((a, b) => b.volte - a.volte || a.label.localeCompare(b.label, 'it')).slice(0, max)
}
