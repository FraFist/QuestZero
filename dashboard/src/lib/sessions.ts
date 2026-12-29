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
  'id, status, trainer_id, scenario_id, situation_id, situation_random, guided, participant_id, class_id, created_at, started_at, closed_at, participant:profiles!sessions_participant_id_fkey(participant_code, first_name, last_name), cls:classes(name)'

export interface SessionRow {
  id: string
  status: SessionStatus
  trainer_id: string
  scenario_id: string
  /** Situazione della sessione (RF-37); null se lo scenario non ne ha. */
  situation_id: string | null
  /** true se il formatore ha scelto "Casuale" e la situazione l'ha estratta il database. */
  situation_random: boolean
  /** Comincia con la guida (RF-49); vale per il primo tentativo. */
  guided: boolean
  /** null = ospite senza account (RF-38). */
  participant_id: string | null
  /** Classe della sessione (RF-31); null per le sessioni di prova o fatte prima delle classi. */
  class_id: string | null
  created_at: string
  started_at: string | null
  closed_at: string | null
  participant: { participant_code: string | null; first_name?: string | null; last_name?: string | null } | null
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

/** Come sopra, ma con nome e cognome dello studente se li ha (punto 1): mai nel visore. */
export function participantName(row: {
  participant_id: string | null
  participant: { participant_code: string | null; first_name?: string | null; last_name?: string | null } | null
}): string {
  const f = row.participant?.first_name?.trim()
  const l = row.participant?.last_name?.trim()
  return f && l ? `${f} ${l}` : participantLabel(row)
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

/**
 * Classe a cui legare la sessione (RF-31). Con una classe nel filtro è quella; con "Tutte le
 * classi" è quella dello studente, se ne ha una sola. In più classi non si indovina (`scegli`):
 * la prova finirebbe nei Risultati di una classe a caso. Senza classi la sessione resta senza.
 */
export function classeDellaSessione<T extends { id: string; memberIds: string[] }>(
  classes: T[],
  filtro: string,
  studentId: string,
): { cls: T | undefined; scegli: boolean } {
  const scelta = classes.find((c) => c.id === filtro)
  if (scelta) return { cls: scelta, scegli: false }
  const sue = studentId ? classes.filter((c) => c.memberIds.includes(studentId)) : []
  return { cls: sue.length === 1 ? sue[0] : undefined, scegli: sue.length > 1 }
}

/** Icona di una situazione, dedotta dal suo id (il catalogo non ne ha una sua). */
export function situationIcon(id: string): IconName {
  if (/ciabatta|presa|ricarica|batteri/.test(id)) return 'presa'
  if (/quadro|elettric/.test(id)) return 'fulmine'
  if (/liquid|solvent/.test(id)) return 'goccia'
  if (/incend|fuoco|fiamm|carton|rifiut|scaffal/.test(id)) return 'fiamma'
  return 'visore' // corsi diversi dall'antincendio: nessuna fiamma
}

/** Testo della situazione per la pagina della sessione, es. "Quadro elettrico in fiamme (estratto a caso)". */
export function situationText(
  situationId: string | null,
  random: boolean,
  situations: SituationOption[],
): string | null {
  if (!situationId) return null
  const label = situations.find((s) => s.id === situationId)?.label ?? situationId
  return random ? `${label} (estratto a caso)` : label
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
