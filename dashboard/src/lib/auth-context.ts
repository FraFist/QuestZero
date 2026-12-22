import { createContext, useContext } from 'react'
import type { Session } from '@supabase/supabase-js'
import type { UserRole } from './supabase'

export interface Profile {
  id: string
  role: UserRole
  participant_code: string | null
  display_name: string | null
  /** Nome e cognome (migrazioni 17 e 20); per formatori e amministratori formano display_name. */
  first_name: string | null
  last_name: string | null
  /** Immagine del profilo nello spazio file profili (punto 7); null = iniziali. */
  avatar_path?: string | null
  /** Studente: il formatore che segue (RF-36); il nome si legge dalla migrazione 23. */
  trainer_id?: string | null
}

export type AuthState =
  | { status: 'loading' }
  | { status: 'signed_out' }
  /** Login riuscito ma nessuna riga in profiles: account creato a mano senza ruolo. */
  | { status: 'no_profile'; session: Session }
  /** Login riuscito ma profilo non arrivato (rete o server): non è un account senza ruolo. */
  | { status: 'error'; session: Session }
  | { status: 'signed_in'; session: Session; profile: Profile }

export const AuthContext = createContext<AuthState>({ status: 'loading' })

export function useAuth(): AuthState {
  return useContext(AuthContext)
}

/** Rilegge il profilo dal database, per esempio dopo aver cambiato il proprio nome (punto 6). */
export const ReloadProfileContext = createContext<() => Promise<void>>(async () => {})

export function useReloadProfile(): () => Promise<void> {
  return useContext(ReloadProfileContext)
}
