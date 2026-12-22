// Lettura e salvataggio dei propri contatti (RF-45, funzione set_my_contacts della migrazione 25).
import { supabase } from './supabase'
import type { Contatti } from './contatti'

/** null se il caricamento non riesce. */
export async function loadMyContacts(userId: string): Promise<Contatti | null> {
  const { data, error } = await supabase.from('profiles').select('bio, contact_email').eq('id', userId).maybeSingle()
  return error || !data ? null : { bio: data.bio ?? '', email: data.contact_email ?? '' }
}

/** true se salvati; un campo vuoto toglie il dato. */
export async function saveMyContacts(c: Contatti): Promise<boolean> {
  const { data, error } = await supabase.rpc('set_my_contacts', { p_bio: c.bio.trim(), p_contact_email: c.email.trim() })
  return !error && data === true
}
