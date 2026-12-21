// Pagina della classe del formatore (RF-31), sul modello di anteprime/definitive/classe.html:
// a che punto è ogni iscritto con la simulazione e il riassunto della scheda Risultati.
// Niente avanzamento nelle lezioni (punto 8). Funzioni pure, testate in paginaClasse.test.ts.
import { outcomeOf } from './results'
import type { Esito } from './elencoSessioni'
import { ultimaProva } from './elencoStudenti'
import { clock, relDay } from './quando'

export type StatoSimulazione = Esito | 'on'

export interface Simulazione {
  stato: StatoSimulazione
  testo: string
  /** Sessione dal vivo da guardare, se lo studente è nel visore adesso. */
  sessionId?: string
}

interface ProvaLike {
  session_id?: string | null
  participant_id: string | null
  started_at: string
  ended_at: string | null
  end_reason: string | null
  outcome: string | null
  errors_total: number
}

const PAROLE: Record<Esito, string> = { ok: 'Superata', ko: 'Da ripetere', in: 'Interrotta', no: 'Non ancora' }

/**
 * Per ogni iscritto: "In corso, iniziata alle 10:42" se sta facendo una prova in una sessione
 * dal vivo (`liveSessionIds`), altrimenti l'esito dell'ultima prova con il giorno
 * ("Superata, 18 dicembre"), o "Non ancora".
 */
export function simulazioni(
  memberIds: string[],
  attempts: ProvaLike[],
  liveSessionIds: Set<string>,
  now: Date,
): Map<string, Simulazione> {
  const last = ultimaProva(attempts, now.getTime())
  const out = new Map<string, Simulazione>()
  for (const id of memberIds) {
    const a = attempts.find((x) => x.participant_id === id && !x.ended_at && x.session_id && liveSessionIds.has(x.session_id))
    if (a) {
      out.set(id, { stato: 'on', testo: `In corso, iniziata alle ${clock(a.started_at)}`, sessionId: a.session_id! })
      continue
    }
    const l = last.get(id)
    out.set(id, l ? { stato: l.esito, testo: `${PAROLE[l.esito]}, ${relDay(l.at, now)}` } : { stato: 'no', testo: PAROLE.no })
  }
  return out
}

export interface RisultatiClasse {
  iscritti: number
  superato: number
  daRipetere: number
  daFare: number
}

/**
 * Superato: almeno una prova superata nella classe. Da ripetere: ha finito almeno una prova ma
 * nessuna superata. Ancora da fare: tutti gli altri, anche chi ha solo prove interrotte.
 */
export function risultatiClasse(memberIds: string[], attempts: ProvaLike[]): RisultatiClasse {
  const passed = new Set<string>()
  const failed = new Set<string>()
  for (const a of attempts) {
    if (!a.participant_id || !a.ended_at) continue
    const o = outcomeOf(a)
    if (o === 'superato') passed.add(a.participant_id)
    else if (o === 'non-superato') failed.add(a.participant_id)
  }
  const superato = memberIds.filter((id) => passed.has(id)).length
  const daRipetere = memberIds.filter((id) => !passed.has(id) && failed.has(id)).length
  return { iscritti: memberIds.length, superato, daRipetere, daFare: memberIds.length - superato - daRipetere }
}

/** "7 studenti su 12 hanno superato lo scenario", "1 studente su 3 ha superato lo scenario". */
export function fraseRisultati(r: RisultatiClasse): string {
  if (r.iscritti === 0) return 'Ancora nessuno studente nella classe'
  if (r.superato === 0) return r.iscritti === 1 ? 'Lo studente non ha ancora superato lo scenario' : `Nessuno dei ${r.iscritti} studenti ha ancora superato lo scenario`
  if (r.superato === r.iscritti) return r.iscritti === 1 ? 'Lo studente ha superato lo scenario' : `Tutti i ${r.iscritti} studenti hanno superato lo scenario`
  return `${r.superato} ${r.superato === 1 ? 'studente' : 'studenti'} su ${r.iscritti} ${r.superato === 1 ? 'ha' : 'hanno'} superato lo scenario`
}
