// Cambio della propria password (RF-40): prima si rifà l'accesso con la password attuale, così
// si controlla davvero, poi si salva quella nuova.
import { supabase } from './supabase'
import { passwordChangeError, type PasswordField } from './password'

export async function changePassword(
  email: string,
  current: string,
  next: string,
): Promise<{ field: PasswordField; message: string } | null> {
  const check = await supabase.auth.signInWithPassword({ email, password: current })
  if (check.error) return passwordChangeError('verify', check.error)
  const update = await supabase.auth.updateUser({ password: next })
  if (update.error) return passwordChangeError('update', update.error)
  return null
}
