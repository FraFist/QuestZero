// Creazione di account dall'amministratore (RF-35): formatori e amministratori con l'Edge
// Function "create-staff". Controlli e messaggi sono funzioni pure, testate in accounts.test.ts.
import { FunctionsFetchError, FunctionsHttpError } from '@supabase/supabase-js'
import { supabase } from './supabase'
import { validateStaffName, type StaffRole } from './admin'

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
export const PASSWORD_MIN = 8

/** Stesse regole dell'Edge Function: null se va bene o se è vuota (password facoltativa). */
export function passwordError(password: string): string | null {
  if (!password) return null
  if (password.length < PASSWORD_MIN) return `Almeno ${PASSWORD_MIN} caratteri.`
  if (password.length > 72) return 'Al massimo 72 caratteri.'
  return null
}

/** Password iniziale leggibile da dettare: 10 caratteri senza quelli che si confondono (0/O, 1/l). */
export function suggestPassword(random: (n: number) => number = (n) => crypto.getRandomValues(new Uint32Array(1))[0] % n): string {
  const chars = 'abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'
  return Array.from({ length: 10 }, () => chars[random(chars.length)]).join('')
}

export interface StaffFormErrors {
  name?: string
  email?: string
  password?: string
}

export function validateStaffForm(name: string, email: string, password: string): StaffFormErrors {
  const errors: StaffFormErrors = {}
  const n = validateStaffName(name)
  if (n) errors.name = n
  if (!EMAIL.test(email.trim())) errors.email = 'Scrivi un indirizzo email completo, con la @.'
  const p = passwordError(password)
  if (p) errors.password = p
  return errors
}

export type CreateStaffResult = { ok: true; invited: boolean } | { ok: false; field?: keyof StaffFormErrors; message: string }

export function staffErrorFromResponse(status: number, code: string | undefined, message?: string): CreateStaffResult {
  if (code === 'email_taken') return { ok: false, field: 'email', message: 'Esiste già un account con questa email.' }
  if (code === 'bad_request') return { ok: false, message: message ? `Dati non accettati: ${message}.` : 'Controlla i dati.' }
  if (status === 401) return { ok: false, message: 'La sessione di accesso è scaduta: esci e rientra.' }
  if (status === 403) return { ok: false, message: 'Solo un amministratore può creare formatori.' }
  return { ok: false, message: 'Account non creato. Riprova tra poco.' }
}

export async function createStaff(input: {
  name: string
  email: string
  password: string
  role: StaffRole
  /** Ente del formatore (RF-36); null = senza ente. */
  organizationId?: string | null
}): Promise<CreateStaffResult> {
  const body: Record<string, string> = { displayName: input.name.trim(), email: input.email.trim(), role: input.role }
  if (input.password) body.password = input.password
  if (input.role === 'trainer' && input.organizationId) body.organizationId = input.organizationId
  const { data, error } = await supabase.functions.invoke('create-staff', { body })
  if (!error) return { ok: true, invited: Boolean((data as { invited?: boolean }).invited) }
  if (error instanceof FunctionsHttpError) {
    const response = error.context as Response
    const payload = (await response.json().catch(() => ({}))) as { error?: string; message?: string }
    return staffErrorFromResponse(response.status, payload.error, payload.message)
  }
  if (error instanceof FunctionsFetchError) return { ok: false, message: 'Il server non risponde. Controlla la connessione e riprova.' }
  return { ok: false, message: 'Account non creato. Riprova tra poco.' }
}
