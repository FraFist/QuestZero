// Pagina della classe del formatore (RF-31), sul modello di anteprime/definitive/classe.html:
// il riassunto della scheda Risultati.
// Niente avanzamento nelle lezioni (punto 8). Funzioni pure, testate in paginaClasse.test.ts.
import { outcomeOf } from './results'

interface ProvaLike {
  participant_id: string | null
  started_at: string
  ended_at: string | null
  end_reason: string | null
  outcome: string | null
  guided: boolean
}

export interface RisultatiClasse {
  iscritti: number
  superato: number
  daRipetere: number
  daFare: number
}

/**
 * Superato: almeno una prova superata nella classe. Da ripetere: ha finito almeno una prova ma
 * nessuna superata. Ancora da fare: tutti gli altri, anche chi ha solo prove interrotte o con la guida.
 */
export function risultatiClasse(memberIds: string[], attempts: ProvaLike[]): RisultatiClasse {
  const passed = new Set<string>()
  const failed = new Set<string>()
  for (const a of attempts) {
    if (!a.participant_id || !a.ended_at || a.guided) continue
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
