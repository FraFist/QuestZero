// Link delle email di Supabase (invito e recupero della password). Riportano alla dashboard con i dati
// dopo il "#": "type=invite" o "type=recovery" se il link è buono, "error_code=..." se è scaduto o già usato.

export type PasswordDaScegliere = 'invite' | 'recovery'

export function leggiLink(hash: string): { tipo: PasswordDaScegliere | null; errore: string | null } {
  const p = new URLSearchParams(hash.replace(/^#/, ''))
  if (p.has('error') || p.has('error_code')) {
    return {
      tipo: null,
      errore:
        p.get('error_code') === 'otp_expired'
          ? 'Il link non è più valido: è scaduto o è già stato usato. Chiedine uno nuovo da «Password dimenticata?».'
          : 'Il link non ha funzionato. Chiedine uno nuovo da «Password dimenticata?».',
    }
  }
  const tipo = p.get('type')
  return { tipo: tipo === 'invite' || tipo === 'recovery' ? tipo : null, errore: null }
}

// Il link apre già una sessione: finché la password non è scelta va ricordato in localStorage, come la
// sessione, altrimenti basterebbe aprire un'altra scheda per entrare senza sceglierla.
const CHIAVE = 'qz-imposta-password'
const ascoltatori = new Set<() => void>()
const avvisa = () => ascoltatori.forEach((f) => f())

export function passwordDaScegliere(): PasswordDaScegliere | null {
  const v = localStorage.getItem(CHIAVE)
  return v === 'invite' || v === 'recovery' ? v : null
}

export function ricordaPassword(tipo: PasswordDaScegliere): void {
  localStorage.setItem(CHIAVE, tipo)
  avvisa()
}

/** Password scelta, oppure sessione chiusa: non c'è più niente da scegliere. */
export function dimenticaPassword(): void {
  localStorage.removeItem(CHIAVE)
  avvisa()
}

/** Per useSyncExternalStore: avvisa anche quando cambia in un'altra scheda. */
export function ascoltaPassword(f: () => void): () => void {
  ascoltatori.add(f)
  window.addEventListener('storage', f)
  return () => {
    ascoltatori.delete(f)
    window.removeEventListener('storage', f)
  }
}
