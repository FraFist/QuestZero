// Ente scelto dall'amministratore in alto nella pagina (RF-36). Per formatore e studente il
// contesto non c'è: tutto rientra sempre nel filtro.
import { createContext, useContext } from 'react'
import { ALL_ORGS, trainerInScope, type Organization } from './ente'

export interface EnteState {
  /** Vero solo per l'amministratore: mostra la scelta dell'ente. */
  enabled: boolean
  orgs: Organization[]
  selected: string
  setSelected: (value: string) => void
  /** Ente di ogni formatore. */
  trainerOrgs: ReadonlyMap<string, string | null>
  /** Da chiamare dopo aver cambiato enti o formatori. */
  reload: () => void
}

export const EnteContext = createContext<EnteState>({
  enabled: false,
  orgs: [],
  selected: ALL_ORGS,
  setSelected: () => {},
  trainerOrgs: new Map(),
  reload: () => {},
})

export function useEnte(): EnteState & { inScope: (trainerId: string | null | undefined) => boolean } {
  const state = useContext(EnteContext)
  return {
    ...state,
    inScope: (trainerId) => !state.enabled || trainerInScope(trainerId, state.selected, state.trainerOrgs),
  }
}
