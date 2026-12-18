// Sessioni del formatore: stati, codice di abbinamento, lettura dal database.
// Le funzioni pure in alto sono testate in sessions.test.ts.
import { supabase, type Tables } from './supabase'
import type { IconName } from './icons'

export type SessionStatus = Tables<'sessions'>['status']

const STATUS_LABELS: Record<SessionStatus, string> = {
  waiting: 'In attesa del visore',
  active: 'In corso',
  closed: 'Chiusa',
}

export function statusLabel(status: SessionStatus): string {
  return STATUS_LABELS[status]
}

/** "482913" → "482 913": due gruppi da tre cifre si leggono e si dettano meglio. */
export function formatPairingCode(code: string): string {
  return code.length === 6 ? `${code.slice(0, 3)} ${code.slice(3)}` : code
}

/** Millisecondi mancanti alla scadenza del codice (mai negativi). */
export function msUntil(expiresAt: string, now: number): number {
  return Math.max(0, new Date(expiresAt).getTime() - now)
}

// ---------------------------------------------------------------------------
// Lettura dal database (la RLS limita alle sessioni del formatore, RF-22)
// ---------------------------------------------------------------------------
export const SESSION_COLUMNS =
  'id, status, scenario_id, situation_id, situation_random, participant_id, class_id, created_at, started_at, closed_at, participant:profiles!sessions_participant_id_fkey(participant_code), cls:classes(name)'

export interface SessionRow {
  id: string
  status: SessionStatus
  scenario_id: string
  /** Situazione della sessione (RF-37); null se lo scenario non ne ha. */
  situation_id: string | null
  /** true se il formatore ha scelto "Casuale" e la situazione l'ha estratta il database. */
  situation_random: boolean
  /** null = ospite senza account (RF-38). */
  participant_id: string | null
  /** Classe della sessione (RF-31); null per le sessioni di prova o fatte prima delle classi. */
  class_id: string | null
  created_at: string
  started_at: string | null
  closed_at: string | null
  participant: { participant_code: string | null } | null
  cls: { name: string } | null
}

/** Chi è nel visore: il codice dello studente, "Ospite" (RF-38) o uno studente spostato ad altri. */
export function participantLabel(row: {
  participant_id: string | null
  participant: { participant_code: string | null } | null
}): string {
  if (row.participant_id === null) return 'Ospite'
  return row.participant?.participant_code ?? 'Studente spostato'
}

/** Nomi degli scenari pubblicati (dal catalogo nel database, RNF-14). */
export async function loadScenarioNames(): Promise<Map<string, string>> {
  const { data } = await supabase.from('scenarios_latest').select('scenario_id, name')
  return new Map((data ?? []).map((s) => [s.scenario_id, s.name ?? s.scenario_id]))
}

export interface SituationOption {
  id: string
  label: string
  description: string | null
}

/** Situazioni del catalogo (RF-37): campo facoltativo "situations"; voci malformate ignorate. */
export function situationsOf(catalog: unknown): SituationOption[] {
  const list = catalog && typeof catalog === 'object' ? (catalog as Record<string, unknown>).situations : undefined
  if (!Array.isArray(list)) return []
  return list.flatMap((item) => {
    if (!item || typeof item !== 'object') return []
    const { id, label, description } = item as Record<string, unknown>
    if (typeof id !== 'string' || typeof label !== 'string') return []
    return [{ id, label, description: typeof description === 'string' ? description : null }]
  })
}

/**
 * Situazioni proponibili in una sessione (RF-39): quelle abilitate per la classe, nell'ordine
 * del catalogo; senza classe o senza limiti, tutte.
 */
export function allowedSituations(situations: SituationOption[], classSituationIds: string[] | null | undefined): SituationOption[] {
  if (!classSituationIds) return situations
  return situations.filter((s) => classSituationIds.includes(s.id))
}

/** Icona di una situazione, dedotta dal suo id (il catalogo non ne ha una sua). */
export function situationIcon(id: string): IconName {
  if (/ciabatta|presa|ricarica|batteri/.test(id)) return 'presa'
  if (/quadro|elettric/.test(id)) return 'fulmine'
  if (/liquid|solvent/.test(id)) return 'goccia'
  return 'fiamma'
}

/** A che punto è uno studente con lo scenario della sessione da creare. */
export type StudentStatus = 'da-fare' | 'da-ripetere' | 'completato'

export const STUDENT_STATUS_LABELS: Record<StudentStatus, string> = {
  'da-fare': 'Da fare',
  'da-ripetere': 'Da ripetere',
  completato: 'Completato',
}

type AttemptForStatus = {
  participant_id: string | null
  scenario_id: string
  ended_at: string | null
  end_reason: string | null
  outcome: string | null
}

/**
 * Stato di ogni studente per uno scenario: completato se almeno un tentativo è superato, da
 * ripetere se ne ha conclusi ma nessuno superato (anche interrotti), altrimenti da fare.
 * Gli studenti assenti dalla mappa sono "da fare".
 */
export function studentStatuses(attempts: AttemptForStatus[], scenarioId: string): Map<string, StudentStatus> {
  const out = new Map<string, StudentStatus>()
  for (const a of attempts) {
    if (!a.participant_id || a.scenario_id !== scenarioId || !a.ended_at) continue
    const passed = a.end_reason !== 'aborted_by_participant' && a.outcome === 'passed'
    if (passed) out.set(a.participant_id, 'completato')
    else if (out.get(a.participant_id) !== 'completato') out.set(a.participant_id, 'da-ripetere')
  }
  return out
}

const STATUS_ORDER: Record<StudentStatus, number> = { 'da-fare': 0, 'da-ripetere': 1, completato: 2 }

/** Prima chi deve ancora fare lo scenario, poi chi deve ripeterlo, in fondo chi l'ha completato. */
export function sortByStatus<T extends { id: string; label: string }>(list: T[], statuses: Map<string, StudentStatus>): T[] {
  const st = (id: string) => STATUS_ORDER[statuses.get(id) ?? 'da-fare']
  return [...list].sort((a, b) => st(a.id) - st(b.id) || a.label.localeCompare(b.label, 'it'))
}

/** Testo della situazione per la pagina della sessione, es. "Quadro elettrico in fiamme (estratta a caso)". */
export function situationText(
  situationId: string | null,
  random: boolean,
  situations: SituationOption[],
): string | null {
  if (!situationId) return null
  const label = situations.find((s) => s.id === situationId)?.label ?? situationId
  return random ? `${label} (estratta a caso)` : label
}

/**
 * Situazioni di uno scenario in tutte le versioni del catalogo, dalla più recente: una sessione
 * vecchia può avere una situazione che l'ultima versione non elenca più.
 */
export async function loadSituations(scenarioId: string): Promise<SituationOption[]> {
  const { data } = await supabase
    .from('scenarios')
    .select('catalog')
    .eq('scenario_id', scenarioId)
    .order('published_at', { ascending: false })
  const seen = new Set<string>()
  return (data ?? []).flatMap((row) =>
    situationsOf(row.catalog).filter((s) => !seen.has(s.id) && Boolean(seen.add(s.id))),
  )
}

/** Genera un nuovo codice di 6 cifre (valido 10 minuti, annulla il precedente). */
export async function createPairingCode(
  sessionId: string,
): Promise<{ ok: true; code: string; expiresAt: string } | { ok: false; message: string }> {
  const { data, error } = await supabase.rpc('create_pairing_code', { p_session_id: sessionId })
  const row = data?.[0]
  if (error || !row) {
    if (error?.code === 'QZ409') return { ok: false, message: 'La sessione è chiusa: non serve un nuovo codice.' }
    return { ok: false, message: 'Codice non generato. Riprova tra poco.' }
  }
  return { ok: true, code: row.pairing_code, expiresAt: row.pairing_expires_at }
}

/** Chiude la sessione (RF-23): i codici non usati si annullano, il visore non può più inviare. */
export async function closeSession(sessionId: string): Promise<boolean> {
  const { error } = await supabase.from('sessions').update({ status: 'closed' }).eq('id', sessionId)
  return !error
}
