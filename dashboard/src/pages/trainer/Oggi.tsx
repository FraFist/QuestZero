// Pagina iniziale di formatore e amministratore: le sessioni aperte in alto (vista della sessione
// in 1 clic, RNF-8), le classi attive e le ultime sessioni da rivedere con il debriefing.
// Si aggiorna da sola quando cambia una sessione (Realtime). L'amministratore vede le sessioni
// di tutti i formatori ma non ne crea (RF-22).
import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { formatDateTime } from '../../lib/format'
import { staffLabel } from '../../lib/admin'
import { ElencoSessioni } from '../../components/ElencoSessioni'
import type { SessionListItem } from '../../lib/sessionList'
import { SESSION_COLUMNS, loadScenarioNames, statusLabel, type SessionRow } from '../../lib/sessions'
import { loadClasses } from '../../lib/classesData'
import { membersLabel, type ClassItem } from '../../lib/classes'

type Row = SessionRow & { trainer_id: string; trainer: { display_name: string | null } | null }

export function Oggi() {
  const auth = useAuth()
  const isAdmin = auth.status === 'signed_in' && auth.profile.role === 'admin'
  const [sessions, setSessions] = useState<Row[] | null>(null)
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [names, setNames] = useState<Map<string, string>>(new Map())
  const [loadError, setLoadError] = useState(false)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase
        .from('sessions')
        .select(`${SESSION_COLUMNS}, trainer_id, trainer:profiles!sessions_trainer_id_fkey(display_name)`)
        .order('created_at', { ascending: false })
        .limit(isAdmin ? 200 : 50),
      loadScenarioNames(),
      loadClasses(),
    ]).then(([res, n, cl]) => {
      if (!current) return
      setLoadError(Boolean(res.error))
      setSessions((res.data ?? []) as unknown as Row[])
      setNames(n)
      setClasses(cl.classes.filter((c) => !c.archived_at))
    })
    return () => {
      current = false
    }
  }, [version, isAdmin])

  // Ogni cambio alle sessioni visibili (la RLS filtra anche Realtime) ricarica la pagina.
  useEffect(() => {
    const channel = supabase
      .channel('sessioni-oggi')
      .on('postgres_changes', { event: '*', schema: 'public', table: 'sessions' }, () => setVersion((v) => v + 1))
      .subscribe()
    return () => {
      void supabase.removeChannel(channel)
    }
  }, [])

  const open = sessions?.filter((s) => s.status !== 'closed') ?? []
  const items = useMemo<SessionListItem[]>(
    () =>
      (sessions ?? []).map((s) => ({
        id: s.id,
        status: s.status,
        scenarioId: s.scenario_id,
        createdAt: s.created_at,
        // Studente spostato a un altro formatore: la sessione resta di chi l'ha creata (RF-22).
        participantCode: s.participant?.participant_code ?? 'Studente spostato',
        trainerName: isAdmin ? staffLabel(s.trainer?.display_name, s.trainer_id) : undefined,
        className: s.cls?.name ?? null,
      })),
    [sessions, isAdmin],
  )
  const scenario = (id: string) => names.get(id) ?? id

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Oggi</h1>
          <p>{isAdmin ? 'Le sessioni di tutti i formatori.' : 'Le sessioni da seguire adesso e le ultime da rivedere.'}</p>
        </div>
        {!isAdmin && (
          <Link className="btn btn-primario" to="/sessioni/nuova">
            Nuova sessione
          </Link>
        )}
      </div>

      {loadError && (
        <div className="avviso avviso-errore" role="alert">
          Sessioni non caricate: controlla la connessione e ricarica la pagina.
        </div>
      )}

      {sessions === null ? (
        <p className="muted">Caricamento…</p>
      ) : (
        <>
          <section className="sezione">
            <h2>Aperte adesso</h2>
            {open.length === 0 ? (
              <p className="vuoto-elenco">
                {isAdmin
                  ? 'Nessuna sessione aperta in questo momento.'
                  : 'Nessuna sessione aperta. Con Nuova sessione ricevi il codice da inserire nel visore.'}
              </p>
            ) : (
              <div className="elenco-sessioni">
                {open.map((s) => (
                  <Link key={s.id} className="carta sessione-carta" to={`/sessioni/${s.id}`}>
                    <span className={`esito ${s.status === 'active' ? 'esito-attivo' : 'esito-neutro'}`}>
                      {statusLabel(s.status)}
                    </span>
                    <h3 className="codice">{s.participant?.participant_code ?? 'Studente spostato'}</h3>
                    <p className="muted">
                      {s.cls ? `${s.cls.name} · ` : 'Sessione di prova · '}
                      {scenario(s.scenario_id)}
                      <br />
                      {isAdmin && `${staffLabel(s.trainer?.display_name, s.trainer_id)} · `}
                      Creata il {formatDateTime(s.created_at)}
                    </p>
                  </Link>
                ))}
              </div>
            )}
          </section>

          {!isAdmin && (
            <section className="sezione">
              <div className="sezione-testa">
                <h2>Le tue classi</h2>
                <Link className="link" to="/classi">
                  {classes.length > 0 ? 'Tutte le classi' : 'Crea una classe'}
                </Link>
              </div>
              {classes.length === 0 ? (
                <p className="vuoto-elenco">
                  Nessuna classe attiva. Con le classi tieni insieme studenti, sessioni e riepilogo di un gruppo.
                </p>
              ) : (
                <ul className="elenco-classi">
                  {classes.slice(0, 6).map((c) => (
                    <li key={c.id}>
                      <Link className="carta classe-carta" to={`/classi/${c.id}`}>
                        <span className="classe-nome">{c.name}</span>
                        <span className="muted">
                          {scenario(c.scenario_id)} · {membersLabel(c.memberIds.length)}
                        </span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          )}

          {items.length > 0 && (
            <section className="sezione">
              <h2>Ultime sessioni</h2>
              <ElencoSessioni sessions={items} showTrainer={isAdmin} showClass scenarioNames={names} />
            </section>
          )}
        </>
      )}
    </>
  )
}
