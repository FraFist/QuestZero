// A che punto è una sessione, per la pagina della sessione del formatore (RF-11, RF-16, RF-23,
// punto 11 di docs/da-fare.md). Funzioni pure, testate in statoSessione.test.ts.
import type { Catalog, LiveAttempt } from './live'

export type Stato = 'codice' | 'collegato' | 'viva' | 'ok' | 'ko' | 'in' | 'gu' | 'annullata'

export interface TentativoBreve extends LiveAttempt {
  end_reason: string | null
  outcome: string | null
}

/**
 * - codice: in attesa del visore;
 * - collegato: visore abbinato, scenario non ancora iniziato;
 * - viva: tentativo in corso (in una sessione aperta);
 * - ok / ko / in: esito dell'ultimo tentativo (deciso da Francesco);
 * - gu: partita guidata completata, senza esito (RF-50);
 * - annullata: chiusa senza che lo scenario sia mai iniziato.
 */
export function statoDi(status: string, last: TentativoBreve | undefined): Stato {
  if (!last) {
    if (status === 'closed') return 'annullata'
    return status === 'waiting' ? 'codice' : 'collegato'
  }
  if (!last.ended_at) return status === 'closed' ? 'in' : 'viva'
  if (last.end_reason === 'aborted_by_participant') return 'in'
  if (last.outcome === null) return 'gu'
  return last.outcome === 'passed' ? 'ok' : 'ko'
}

/** Errori massimi del criterio di superamento, dal catalogo dello scenario (RF-14); null se non c'è. */
export function maxErrorsOf(catalog: unknown): number | null {
  const c = catalog && typeof catalog === 'object' ? (catalog as Record<string, unknown>).passCriteria : undefined
  const m = c && typeof c === 'object' ? (c as Record<string, unknown>).maxErrors : undefined
  return typeof m === 'number' ? m : null
}

/**
 * Obiettivi con quelli raggiunti nel tentativo. Se il catalogo elenca quelli della situazione
 * giocata valgono quelli, nel loro ordine, altrimenti tutti. `total` è il totale mandato dal
 * visore a prova finita: se li ha fatti tutti, quelli rimasti non erano richiesti (per esempio
 * chi evacua subito non deve spegnere) e non si mostrano come mancanti.
 */
export function obiettivi(
  catalog: Pick<Catalog, 'objectives' | 'situationObjectives'>,
  done: Set<string>,
  situationId: string | null = null,
  total: number | null = null,
): { id: string; label: string; done: boolean }[] {
  const previsti = (situationId && catalog.situationObjectives.get(situationId)) || [...catalog.objectives.keys()]
  const ids = [...previsti, ...[...done].filter((id) => !previsti.includes(id))]
  const list = ids.map((id) => ({ id, label: catalog.objectives.get(id) ?? id, done: done.has(id) }))
  return total !== null && total > 0 && done.size >= total ? list.filter((o) => o.done) : list
}

/** "3 errori, il massimo è 2." Un errore critico basta da solo (RF-14), quindi si dice per primo. */
export function frasErrori(errors: number, max: number | null, critical: number | null = null): string {
  if (critical) return critical === 1 ? 'Un errore critico: basta quello per ripetere la prova.' : `${critical} errori critici: ne basta uno per ripetere la prova.`
  const n = `${errors} ${errors === 1 ? 'errore' : 'errori'}`
  return max === null ? `${n}.` : `${n}, il massimo è ${max}.`
}
