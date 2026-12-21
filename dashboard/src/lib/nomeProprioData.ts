// Salvataggio del proprio nome (punto 6): funzione set_my_name della migrazione 20.
import { supabase } from './supabase'
import type { NomeProprio } from './nomeProprio'

/** true se salvato. */
export async function saveMyName(n: NomeProprio): Promise<boolean> {
  const { data, error } = await supabase.rpc('set_my_name', {
    p_first_name: n.firstName.trim(),
    p_last_name: n.lastName.trim(),
  })
  return !error && data === true
}
