// Amministratore: tutti gli studenti, registrazione per un formatore (RF-35) e spostamento tra formatori (RF-22).
// Solo l'amministratore può aggiornare i profili (regola profiles_update_admin nel database).
// La scelta dell'ente in alto (RF-36) mostra solo gli studenti dei formatori di quell'ente.
import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { supabase } from '../../lib/supabase'
import { formatDate } from '../../lib/format'
import { staffLabel } from '../../lib/admin'
import { searchByCode } from '../../lib/students'
import { RegistraStudente } from '../../components/RegistraStudente'
import { useEnte } from '../../lib/ente-context'

interface Student {
  id: string
  participant_code: string | null
  created_at: string
  trainer_id: string | null
}
interface Trainer {
  id: string
  label: string
}

export function AdminStudenti() {
  const [students, setStudents] = useState<Student[] | null>(null)
  const [trainers, setTrainers] = useState<Trainer[]>([])
  const [loadError, setLoadError] = useState(false)
  const [status, setStatus] = useState<{ kind: 'ok' | 'errore'; text: string } | null>(null)
  const [version, setVersion] = useState(0)
  const ente = useEnte()
  const [query, setQuery] = useState('')

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase
        .from('profiles')
        .select('id, participant_code, created_at, trainer_id')
        .eq('role', 'participant')
        .order('participant_code'),
      supabase.from('profiles').select('id, display_name').eq('role', 'trainer'),
    ]).then(([st, tr]) => {
      if (!current) return
      setLoadError(Boolean(st.error || tr.error))
      setStudents(st.data ?? [])
      setTrainers(
        (tr.data ?? [])
          .map((t) => ({ id: t.id, label: staffLabel(t.display_name, t.id) }))
          .sort((a, b) => a.label.localeCompare(b.label, 'it')),
      )
    })
    return () => {
      current = false
    }
  }, [version])

  async function move(student: Student, trainerId: string) {
    setStatus(null)
    const { error } = await supabase.from('profiles').update({ trainer_id: trainerId }).eq('id', student.id)
    if (error) {
      setStatus({ kind: 'errore', text: `${student.participant_code} non spostato: riprova.` })
      return
    }
    setStudents((list) => list?.map((s) => (s.id === student.id ? { ...s, trainer_id: trainerId } : s)) ?? null)
    const to = trainers.find((t) => t.id === trainerId)?.label ?? 'il nuovo formatore'
    setStatus({ kind: 'ok', text: `${student.participant_code} ora è di ${to}. Le sue sessioni passate restano al formatore che le ha create.` })
  }

  const shown = students?.filter((s) => ente.inScope(s.trainer_id)) ?? null
  const trainersInScope = trainers.filter((t) => ente.inScope(t.id))

  const found = searchByCode(shown ?? [], query)

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Studenti</h1>
          <p>Tutti gli studenti. Registrane uno per un formatore, oppure cambia il formatore per spostarlo.</p>
        </div>
      </div>

      <RegistraStudente trainers={trainersInScope} onRegistered={() => setVersion((v) => v + 1)} />

      {loadError && (
        <div className="avviso avviso-errore" role="alert">
          Studenti non caricati: controlla la connessione e ricarica la pagina.
        </div>
      )}
      <p className={`stato-modulo${status ? ` ${status.kind}` : ''}`} role="status">
        {status?.text ?? ''}
      </p>

      {shown === null ? (
        <p className="muted">Caricamento…</p>
      ) : shown.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessuno studente</h2>
          <p>Registrali qui sopra, oppure li registrano i formatori dalla loro pagina Studenti.</p>
        </section>
      ) : (
        <>
        <div className="strumenti" role="search">
          <label className="sr-only" htmlFor="cerca-studenti">
            Cerca per codice studente
          </label>
          <input
            id="cerca-studenti"
            className="input input-strumenti"
            type="search"
            placeholder="Cerca codice studente"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
          <span className="conteggio" aria-live="polite">
            {found.length === shown.length ? `${shown.length} studenti` : `${found.length} di ${shown.length} studenti`}
          </span>
        </div>
        {found.length === 0 ? (
          <div className="vuoto-elenco">Nessuno studente corrisponde a “{query.trim()}”.</div>
        ) : (
        <div className="tabella-contenitore">
          <table className="tabella tabella-carte">
            <thead>
              <tr>
                <th scope="col">Codice studente</th>
                <th scope="col">Registrato il</th>
                <th scope="col">Formatore</th>
              </tr>
            </thead>
            <tbody>
              {found.map((s) => (
                <tr key={s.id}>
                  <td>
                    <Link className="codice link-codice" to={`/studenti/${s.id}`} aria-label={`Risultati di ${s.participant_code}`}>
                      {s.participant_code}
                    </Link>
                  </td>
                  <td data-label="Registrato il" className="muted">{formatDate(s.created_at)}</td>
                  <td data-label="Formatore">
                    <label className="sr-only" htmlFor={`formatore-${s.id}`}>
                      Formatore di {s.participant_code}
                    </label>
                    <select
                      id={`formatore-${s.id}`}
                      className="select select-tabella"
                      value={s.trainer_id ?? ''}
                      onChange={(e) => void move(s, e.target.value)}
                    >
                      {trainers.filter((t) => t.id === s.trainer_id || ente.inScope(t.id)).map((t) => (
                        <option key={t.id} value={t.id}>
                          {t.label}
                        </option>
                      ))}
                    </select>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        )}
        </>
      )}
    </>
  )
}
