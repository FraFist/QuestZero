// Lettura di nome e codice degli studenti (punto 1). La RLS restituisce solo quelli del formatore.
import { supabase } from './supabase'
import { PERSON_COLUMNS, personaDa, type Persona } from './nomi'

/** Gli studenti che il formatore vede (RLS: i suoi), con nome e codice. */
export async function loadPersone(): Promise<Map<string, Persona>> {
  const { data } = await supabase.from('profiles').select(PERSON_COLUMNS).eq('role', 'participant')
  return new Map((data ?? []).map((r) => [r.id, personaDa(r)]))
}
