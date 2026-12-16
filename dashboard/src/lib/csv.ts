// Export CSV dei tentativi (RF-29), da aprire con Excel o caricare in un gestionale.
// Funzioni pure, testate in csv.test.ts. Solo il codice dello studente, mai l'email (RNF-19).
// Formato pensato per Excel in italiano: separatore ";" e BOM UTF-8 (lettere accentate corrette).
import { outcomeOf, type AttemptOverview } from './results'
import { summarizeStudy, type ProgressRow, type StudyMaterial } from './study'

const OUTCOME_CSV = {
  superato: 'superato',
  'non-superato': 'non superato',
  interrotto: 'interrotto',
  'in-corso': 'in corso',
} as const

export const CSV_HEADER = [
  'codice_studente',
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
  'lezioni_completate',
  'lezioni_totali',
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
 * Tentativi → righe CSV, dal più vecchio al più recente. Lo studio (RF-24) è quello di oggi
 * sul materiale dello scenario del tentativo, se esiste.
 */
export function attemptsCsv(attempts: AttemptOverview[], materials: StudyMaterial[], progress: ProgressRow[]): string {
  const sorted = [...attempts].sort((a, b) => a.started_at.localeCompare(b.started_at))
  const rows = sorted.map((a) => {
    const material = materials.find((m) => m.scenarioId === a.scenario_id)
    const study = material ? summarizeStudy(material, progress.filter((p) => p.participant_id === a.participant_id)) : null
    return [
      a.participant_code,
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
      study?.completed ?? null,
      study?.lessons ?? null,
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
