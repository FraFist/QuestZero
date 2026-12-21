// Quante sessioni VR del formatore sono aperte, per il tondino blu accanto a "Sessioni".
// Aperta = non chiusa e con un segno di vita nelle ultime 2 ore: una sessione dimenticata
// con il codice scaduto non resta accesa per sempre. La RLS conta solo le sue (RF-22).
import { supabase } from './supabase'
import { OPEN_WINDOW_MS } from './elencoSessioni'

export { OPEN_WINDOW_MS }

export function openSince(now: number): string {
  return new Date(now - OPEN_WINDOW_MS).toISOString()
}

export async function countOpenSessions(now = Date.now()): Promise<number> {
  const res = await supabase
    .from('sessions')
    .select('id', { count: 'exact', head: true })
    .neq('status', 'closed')
    .gte('last_activity_at', openSince(now))
  return res.count ?? 0
}
