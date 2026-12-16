// Sessioni della classe (RF-31): lo storico con esito, punti ed errori, filtrabile.
import { useEffect, useState } from 'react'
import { useClasse } from './contesto'
import { supabase } from '../../../lib/supabase'
import { SESSION_COLUMNS, type SessionRow } from '../../../lib/sessions'
import { ElencoSessioni } from '../../../components/ElencoSessioni'
import type { SessionListItem } from '../../../lib/sessionList'

export function SessioniClasse() {
  const { data } = useClasse()
  const classId = data.cls.id
  const [items, setItems] = useState<SessionListItem[] | null>(null)
  const [loadError, setLoadError] = useState(false)

  useEffect(() => {
    let current = true
    void supabase
      .from('sessions')
      .select(SESSION_COLUMNS)
      .eq('class_id', classId)
      .order('created_at', { ascending: false })
      .then((res) => {
        if (!current) return
        setLoadError(Boolean(res.error))
        setItems(
          ((res.data ?? []) as unknown as SessionRow[]).map((s) => ({
            id: s.id,
            status: s.status,
            scenarioId: s.scenario_id,
            createdAt: s.created_at,
            participantCode: s.participant?.participant_code ?? 'Studente spostato',
          })),
        )
      })
    return () => {
      current = false
    }
  }, [classId])

  if (loadError) {
    return (
      <div className="avviso avviso-errore" role="alert">
        Sessioni non caricate: controlla la connessione e ricarica la pagina.
      </div>
    )
  }
  if (items === null) return <p className="muted">Caricamento…</p>
  return (
    <section className="sezione">
      <h2 className="sr-only">Sessioni della classe</h2>
      <ElencoSessioni sessions={items} scenarioNames={new Map([[data.cls.scenario_id, data.scenarioName]])} />
    </section>
  )
}
