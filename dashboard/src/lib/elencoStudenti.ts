// Elenco Studenti del formatore (punto 16 di docs/da-fare.md): esito dell'ultima prova, gruppi
// secondo "Ordina per", filtri. Funzioni pure, testate in elencoStudenti.test.ts.
// Nome e cognome arrivano con il punto 1: finché mancano si usa il codice (decisione di Francesco).
import { esitoDi, OPEN_WINDOW_MS, type Esito } from './elencoSessioni'
import { matchesWords } from './cerca'
import { dayKey, relDay } from './quando'

export interface RigaStudente {
  id: string
  code: string
  firstName: string | null
  lastName: string | null
  /** Classi dello studente, già ordinate per nome. */
  /** Classi dello studente, con l'aspetto salvato per il tondo con le iniziali. */
  classes: { id: string; name: string; cover_tint?: number; cover_drawing?: number }[]
  esito: Esito
  errors: number
  /** Inizio dell'ultima prova, null se mai provato. */
  lastAt: string | null
}

export type Ordine = 'cognome' | 'nome' | 'classe' | 'recente' | 'esito'

export const ORDINI: { value: Ordine; label: string }[] = [
  { value: 'cognome', label: 'Cognome' },
  { value: 'nome', label: 'Nome' },
  { value: 'classe', label: 'Classe' },
  { value: 'recente', label: 'Prova più recente' },
  { value: 'esito', label: 'Esito' },
]

export const ESITI_STUDENTE: Record<Esito, string> = {
  ok: 'Superata',
  ko: 'Da ripetere',
  in: 'Interrotta',
  gu: 'Solo con la guida',
  no: 'Mai provato',
}

const ORDINE_ESITI: Esito[] = ['ko', 'in', 'gu', 'no', 'ok']
const cap = (s: string) => s.charAt(0).toUpperCase() + s.slice(1)

/** "Rossi Mario" (per cognome), "Mario Rossi" (per nome), oppure il codice se il nome manca. */
export function nomeDi(s: Pick<RigaStudente, 'code' | 'firstName' | 'lastName'>, byFirst = false): string {
  const f = s.firstName?.trim() ?? ''
  const l = s.lastName?.trim() ?? ''
  if (!f && !l) return s.code
  return (byFirst ? `${f} ${l}` : `${l} ${f}`).trim()
}

/** Iniziali per il tondo: "MR", oppure le prime due lettere del codice. */
export function sigla(s: Pick<RigaStudente, 'code' | 'firstName' | 'lastName'>): string {
  const f = s.firstName?.trim() ?? ''
  const l = s.lastName?.trim() ?? ''
  if (f || l) return `${f.charAt(0)}${l.charAt(0)}`.toUpperCase()
  return s.code.replace(/[^A-Za-z0-9]/g, '').slice(0, 2).toUpperCase()
}

/**
 * Ultima prova di ogni studente, dalla più recente. Una prova ancora in corso (iniziata da meno di
 * 2 ore e non finita) non conta: vale quella prima. Una partita guidata vale solo per chi non ne ha
 * fatta nessuna da solo (RF-50).
 */
export function ultimaProva<
  T extends { participant_id: string | null; started_at: string; ended_at: string | null; end_reason: string | null; outcome: string | null; errors_total: number; guided: boolean },
>(attempts: T[], now: number): Map<string, { esito: Esito; errors: number; at: string }> {
  const out = new Map<string, { esito: Esito; errors: number; at: string }>()
  const sorted = [...attempts].sort((a, b) => Number(a.guided) - Number(b.guided) || b.started_at.localeCompare(a.started_at))
  for (const a of sorted) {
    if (!a.participant_id || out.has(a.participant_id)) continue
    if (!a.ended_at && now - Date.parse(a.started_at) < OPEN_WINDOW_MS) continue
    out.set(a.participant_id, { esito: esitoDi(a), errors: a.errors_total, at: a.started_at })
  }
  return out
}

export interface Filtri {
  /** '' tutte, 'x' senza classe, altrimenti l'id della classe. */
  classe: string
  esito: Esito | ''
  cerca: string
}

export function filtra(list: RigaStudente[], f: Filtri): RigaStudente[] {
  return list.filter(
    (s) =>
      (f.classe === '' || (f.classe === 'x' ? s.classes.length === 0 : s.classes.some((c) => c.id === f.classe))) &&
      (f.esito === '' || s.esito === f.esito) &&
      matchesWords(`${s.firstName ?? ''} ${s.lastName ?? ''} ${s.code}`, f.cerca),
  )
}

export interface Gruppo {
  key: string
  title: string
  rows: RigaStudente[]
}

/**
 * Gruppi secondo l'ordine scelto. Per classe chi è in più classi compare sotto ognuna (con una
 * classe scelta nel filtro, solo sotto quella). Per esito: prima chi deve ripetere, con più errori
 * in alto, poi Interrotta, Mai provato, Superata.
 */
export function raggruppa(list: RigaStudente[], ordine: Ordine, classeScelta: string, now: Date): Gruppo[] {
  const byFirst = ordine === 'nome'
  const alfa = (a: RigaStudente, b: RigaStudente) => nomeDi(a, byFirst).localeCompare(nomeDi(b, byFirst), 'it')
  const voci: { sort: string; title: string; s: RigaStudente }[] = []
  for (const s of list) {
    if (ordine === 'cognome' || ordine === 'nome') {
      const l = nomeDi(s, byFirst).charAt(0).toUpperCase()
      voci.push({ sort: l, title: l, s })
    } else if (ordine === 'classe') {
      const cls = classeScelta && classeScelta !== 'x' ? s.classes.filter((c) => c.id === classeScelta) : s.classes
      if (cls.length === 0) voci.push({ sort: '\uffff', title: 'Senza classe', s })
      else for (const c of cls) voci.push({ sort: `${c.name}\u0000${c.id}`, title: c.name, s })
    } else if (ordine === 'recente') {
      if (!s.lastAt) voci.push({ sort: '0', title: ESITI_STUDENTE.no, s })
      else voci.push({ sort: `1${dayKey(s.lastAt)}`, title: cap(relDay(s.lastAt, now)), s })
    } else {
      voci.push({ sort: String(ORDINE_ESITI.indexOf(s.esito)), title: ESITI_STUDENTE[s.esito], s })
    }
  }
  const dentro = ordine === 'esito' ? (a: RigaStudente, b: RigaStudente) => b.errors - a.errors || alfa(a, b) : alfa
  // La prova più recente va dalla più nuova; gli altri gruppi in ordine crescente.
  const desc = ordine === 'recente'
  voci.sort((a, b) => (desc ? b.sort.localeCompare(a.sort) : a.sort.localeCompare(b.sort, 'it')) || dentro(a.s, b.s))
  const groups: Gruppo[] = []
  for (const v of voci) {
    const last = groups[groups.length - 1]
    if (last && last.key === v.sort) last.rows.push(v.s)
    else groups.push({ key: v.sort, title: v.title, rows: [v.s] })
  }
  return groups
}

/** Taglia i gruppi alle prime `max` righe (contando anche i doppioni per classe). */
export function primi(groups: Gruppo[], max: number): { groups: Gruppo[]; more: boolean } {
  const out: Gruppo[] = []
  let left = max
  for (const g of groups) {
    if (left <= 0) return { groups: out, more: true }
    out.push({ ...g, rows: g.rows.slice(0, left) })
    if (g.rows.length > left) return { groups: out, more: true }
    left -= g.rows.length
  }
  return { groups: out, more: false }
}
