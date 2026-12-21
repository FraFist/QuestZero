// Cambio della propria password dalle Impostazioni (RF-40). La password attuale si controlla
// davvero: prima si rifà l'accesso con email e password attuale, poi si salva quella nuova.
// Funzioni pure, testate in password.test.ts; la chiamata al login è in passwordData.ts.

export type PasswordField = 'current' | 'next' | 'repeat'

/** Primo errore del modulo e campo da evidenziare; null se si può inviare. */
export function checkPasswordChange(
  current: string,
  next: string,
  repeat: string,
): { field: PasswordField; message: string } | null {
  if (!current) return { field: 'current', message: 'Scrivi la password attuale.' }
  if (next.length < 8) return { field: 'next', message: 'La nuova password deve avere almeno 8 caratteri.' }
  if (next !== repeat) return { field: 'repeat', message: 'Le due password non coincidono.' }
  if (next === current) return { field: 'next', message: 'La nuova password è uguale a quella attuale.' }
  return null
}

interface AuthErrorLike {
  code?: string
  status?: number
}

/** Messaggio per un errore del cambio password (mai il testo tecnico). */
export function passwordChangeError(step: 'verify' | 'update', error: AuthErrorLike): { field: PasswordField; message: string } {
  if (error.status === 429 || error.code === 'over_request_rate_limit') {
    return { field: 'current', message: 'Troppi tentativi: aspetta qualche minuto e riprova.' }
  }
  if (step === 'verify') {
    return error.code === 'invalid_credentials' || error.status === 400
      ? { field: 'current', message: 'La password attuale non è giusta.' }
      : { field: 'current', message: 'Non riesco a controllare la password. Riprova tra poco.' }
  }
  if (error.code === 'weak_password') {
    return { field: 'next', message: 'Password troppo debole: allungala o aggiungi numeri e simboli.' }
  }
  if (error.code === 'same_password') return { field: 'next', message: 'La nuova password è uguale a quella attuale.' }
  return { field: 'next', message: 'Password non salvata. Riprova tra poco.' }
}
