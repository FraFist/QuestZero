// Client Supabase unico per tutta la dashboard.
// Indirizzo e chiave arrivano da .env.local (vedi .env.example): niente valori nel codice.
import { createClient } from '@supabase/supabase-js'
import type { Database } from './database.types'
import { leggiLink, ricordaPassword } from './linkEmail'

const url = import.meta.env.VITE_SUPABASE_URL as string | undefined
const anonKey = import.meta.env.VITE_SUPABASE_ANON_KEY as string | undefined

if (!url || !anonKey) {
  throw new Error(
    'Mancano VITE_SUPABASE_URL e VITE_SUPABASE_ANON_KEY: copia dashboard/.env.example in .env.local e riempilo.',
  )
}

// Link delle email di invito e di recupero: va letto PRIMA di creare il client, che poi pulisce l'indirizzo.
const link = leggiLink(window.location.hash)
if (link.tipo) ricordaPassword(link.tipo)
/** Link scaduto o già usato: la pagina di accesso lo spiega finché non si entra o se ne chiede un altro. */
export const avvisoLink = { testo: link.errore }

export const supabase = createClient<Database>(url, anonKey)

export type Tables<T extends keyof Database['public']['Tables']> =
  Database['public']['Tables'][T]['Row']
export type Views<T extends keyof Database['public']['Views']> =
  Database['public']['Views'][T]['Row']
export type UserRole = Database['public']['Enums']['user_role']
