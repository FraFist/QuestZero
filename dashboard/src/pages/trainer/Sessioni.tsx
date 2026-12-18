// Tutte le sessioni VR del formatore (o dell'ente, per l'amministratore), di ogni classe e senza
// classe, con ricerca e filtri. Da qui il formatore crea una nuova sessione (RF-11).
// Si aggiorna con Realtime quando cambia una sessione.
import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { supabase } from '../../lib/supabase'
import { staffLabel } from '../../lib/admin'
import { useEnte } from '../../lib/ente-context'
import { trainerInScope } from '../../lib/ente'
import { SESSION_COLUMNS, loadScenarioNames, participantLabel, type SessionRow } from '../../lib/sessions'
import type { SessionListItem } from '../../lib/sessionList'
import { ElencoSessioni } from '../../components/ElencoSessioni'
import { Icona } from '../../components/Icona'

type Row = SessionRow & { trainer_id: string; trainer: { display_name: string | null } | null }

export function Sessioni() {
  const auth = useAuth()
  const isTrainer = auth.status === 'signed_in' && auth.profile.role === 'trainer'
  // Valori semplici come dipendenze: l'oggetto di useEnte cambia a ogni render.
  const { enabled: scoped, selected: orgSel, trainerOrgs } = useEnte()
  const [rows, setRows] = useState<Row[] | null>(null)
  const [names, setNames] = useState<Map<string, string>>(new Map())
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase
        .from('sessions')
        .select(`${SESSION_COLUMNS}, trainer_id, trainer:profiles!sessions_trainer_id_fkey(display_name)`)
        .order('created_at', { ascending: false })
        .limit(500),
      loadScenarioNames(),
    ]).then(([s, n]) => {
      if (!current) return
      setRows((s.data ?? []) as unknown as Row[])
      setNames(n)
    })
    return () => {
      current = false
    }
  }, [version])

  useEffect(() => {
    const channel = supabase
      .channel('sessioni-elenco')
      .on('postgres_changes', { event: '*', schema: 'public', table: 'sessions' }, () => setVersion((v) => v + 1))
      .subscribe()
    return () => {
      void supabase.removeChannel(channel)
    }
  }, [])

  const items = useMemo<SessionListItem[]>(
    () =>
      (rows ?? [])
        .filter((s) => !scoped || trainerInScope(s.trainer_id, orgSel, trainerOrgs))
        .map((s) => ({
          id: s.id,
          status: s.status,
          scenarioId: s.scenario_id,
          createdAt: s.created_at,
          participantCode: participantLabel(s),
          className: s.cls?.name ?? null,
          trainerName: isTrainer ? undefined : staffLabel(s.trainer?.display_name, s.trainer_id),
        })),
    [rows, scoped, orgSel, trainerOrgs, isTrainer],
  )

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Sessioni VR</h1>
          <p>Tutte le sessioni nel visore, di ogni classe. Apri una riga per vederla dal vivo o il suo esito.</p>
        </div>
        {isTrainer && (
          <Link className="btn btn-primario" to="/sessioni/nuova">
            <Icona name="visore" />
            Nuova sessione VR
          </Link>
        )}
      </div>

      {rows === null ? (
        <p className="muted">Caricamento…</p>
      ) : items.length === 0 ? (
        <section className="carta vuoto">
          <h2>Ancora nessuna sessione</h2>
          <p>{isTrainer ? 'Crea la prima: scegli chi entra nel visore e ricevi il codice di 6 cifre.' : 'I formatori non hanno ancora creato sessioni.'}</p>
        </section>
      ) : (
        <ElencoSessioni sessions={items} showClass showTrainer={!isTrainer} scenarioNames={names} />
      )}
    </>
  )
}
