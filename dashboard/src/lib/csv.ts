// Export CSV dei tentativi (RF-29), da aprire con Excel o caricare in un gestionale.
// Funzioni pure, testate in csv.test.ts. Codice, nome e cognome dello studente (punto 1), mai
// l'email (RNF-19).
// Formato pensato per Excel in italiano: separatore ";" e BOM UTF-8 (lettere accentate corrette).
import { outcomeOf, type AttemptOverview } from './results'
import { daSolo } from './guida'
import type { Persona } from './nomi'

const OUTCOME_CSV = {
  superato: 'superato',
  'non-superato': 'non superato',
  interrotto: 'interrotto',
  'in-corso': 'in corso',
  guidata: 'con la guida',
} as const

export const CSV_HEADER = [
  'codice_studente',
  'nome',
  'cognome',
  'scenario',
  'versione_scenario',
  'tentativo',
  'inizio',
  'fine',
  'esito',
  'errori',
  'tempo_secondi',
  'sequenza_rispettata',
  'obiettivi_completati',
  'obiettivi_totali',
  'punti',
  'livello',
  'errori_critici',
  'scenario_giocato',
] as const

/** Un valore in una cella: tra virgolette se contiene ; " o a capo. */
export function csvCell(value: string | number | boolean | null | undefined): string {
  if (value === null || value === undefined) return ''
  const s = typeof value === 'boolean' ? (value ? 'si' : 'no') : String(value)
  return /[;"\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
}

export function toCsv(rows: (string | number | boolean | null | undefined)[][]): string {
  return '﻿' + rows.map((r) => r.map(csvCell).join(';')).join('\r\n') + '\r\n'
}

/**
 * Tentativi → righe CSV, dal più vecchio al più recente. Niente avanzamento nelle lezioni: il
 * formatore non lo vede (punto 8, deciso il 21/12/2026). Né le partite guidate, che non sono prove (RF-50).
 */
export function attemptsCsv(attempts: AttemptOverview[], people: Map<string, Persona> = new Map()): string {
  const sorted = daSolo(attempts).sort((a, b) => a.started_at.localeCompare(b.started_at))
  const rows = sorted.map((a) => {
    const p = a.participant_id ? people.get(a.participant_id) : undefined
    return [
      a.participant_code,
      p?.firstName ?? null,
      p?.lastName ?? null,
      a.scenario_name ?? a.scenario_id,
      a.scenario_version,
      a.attempt_number,
      a.started_at,
      a.ended_at,
      OUTCOME_CSV[outcomeOf(a)],
      a.errors_total,
      a.completion_time_ms !== null ? Math.round(a.completion_time_ms / 1000) : null,
      a.sequence_respected,
      a.objectives_completed,
      a.objectives_total,
      a.points_total,
      a.level,
      a.critical_errors,
      a.situation_label,
    ]
  })
  return toCsv([[...CSV_HEADER], ...rows])
}

/** Scarica un testo come file, dal browser. */
export function downloadText(fileName: string, text: string, type = 'text/csv;charset=utf-8'): void {
  const url = URL.createObjectURL(new Blob([text], { type }))
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  a.click()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}
