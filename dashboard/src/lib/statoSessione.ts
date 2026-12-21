// A che punto è una sessione, per la pagina della sessione del formatore (RF-11, RF-16, RF-23,
// punto 11 di docs/da-fare.md). Funzioni pure, testate in statoSessione.test.ts.
import type { LiveAttempt } from './live'

export type Stato = 'codice' | 'collegato' | 'viva' | 'ok' | 'ko' | 'in' | 'annullata'

export interface TentativoBreve extends LiveAttempt {
  end_reason: string | null
  outcome: string | null
}

/**
 * - codice: in attesa del visore;
 * - collegato: visore abbinato, scenario non ancora iniziato;
 * - viva: tentativo in corso (in una sessione aperta);
 * - ok / ko / in: esito dell'ultimo tentativo (deciso da Francesco);
 * - annullata: chiusa senza che lo scenario sia mai iniziato.
 */
export function statoDi(status: string, last: TentativoBreve | undefined): Stato {
  if (!last) {
    if (status === 'closed') return 'annullata'
    return status === 'waiting' ? 'codice' : 'collegato'
  }
  if (!last.ended_at) return status === 'closed' ? 'in' : 'viva'
  if (last.end_reason === 'aborted_by_participant') return 'in'
  return last.outcome === 'passed' ? 'ok' : 'ko'
}

/** Errori massimi del criterio di superamento, dal catalogo dello scenario (RF-14); null se non c'è. */
export function maxErrorsOf(catalog: unknown): number | null {
  const c = catalog && typeof catalog === 'object' ? (catalog as Record<string, unknown>).passCriteria : undefined
  const m = c && typeof c === 'object' ? (c as Record<string, unknown>).maxErrors : undefined
  return typeof m === 'number' ? m : null
}

/** Obiettivi dello scenario nell'ordine del catalogo, con quelli raggiunti nel tentativo. */
export function obiettivi(
  catalogObjectives: Map<string, string>,
  done: Set<string>,
): { id: string; label: string; done: boolean }[] {
  return [...catalogObjectives.entries()].map(([id, label]) => ({ id, label, done: done.has(id) }))
}

/** "3 errori, il massimo è 2." */
export function frasErrori(errors: number, max: number | null): string {
  const n = `${errors} ${errors === 1 ? 'errore' : 'errori'}`
  return max === null ? `${n}.` : `${n}, il massimo è ${max}.`
}
