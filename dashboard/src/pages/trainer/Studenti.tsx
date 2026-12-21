// Studenti del formatore: elenco e registrazione (RF-20, RF-22).
// L'elenco legge profiles: la regola RLS restituisce solo gli studenti di chi ha fatto il login.
// Nessuna email in pagina: resta nel sistema di login (RNF-19).
import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { supabase } from '../../lib/supabase'
import { formatDate } from '../../lib/format'
import { RegistraStudente } from '../../components/RegistraStudente'
import { loadMaterials, loadProgress } from '../../lib/studyData'
import { loadClasses } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { searchByCode } from '../../lib/students'
import { studyShort, type ProgressRow, type StudyMaterial } from '../../lib/study'

interface Student {
  id: string
  participant_code: string | null
  created_at: string
}

export function Studenti() {
  const [students, setStudents] = useState<Student[] | null>(null)
  const [loadError, setLoadError] = useState(false)
  // Cambiarlo fa ricaricare l'elenco (dopo una registrazione).
  const [version, setVersion] = useState(0)
  // Avanzamento nello studio (RF-26): si carica a parte, l'elenco non lo aspetta.
  const [study, setStudy] = useState<{ materials: StudyMaterial[]; rows: ProgressRow[] } | null>(null)
  // Classi (RF-31): filtro dell'elenco e colonna con le classi di ogni studente.
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [classFilter, setClassFilter] = useState('')
  const [query, setQuery] = useState('')

  useEffect(() => {
    void loadClasses().then((c) => setClasses(c.classes))
  }, [version])

  useEffect(() => {
    let current = true
    void Promise.all([loadMaterials(), loadProgress()]).then(([m, p]) => {
      if (current) setStudy({ materials: m.materials, rows: p.rows })
    })
    return () => {
      current = false
    }
  }, [version])

  useEffect(() => {
    let current = true
    void supabase
      .from('profiles')
      .select('id, participant_code, created_at')
      .eq('role', 'participant')
      .order('created_at', { ascending: false })
      .then(({ data, error }) => {
        if (!current) return
        setLoadError(Boolean(error))
        setStudents(data ?? [])
      })
    return () => {
      current = false
    }
  }, [version])

  const load = useCallback(() => setVersion((v) => v + 1), [])

  const shown = searchByCode(students ?? [], query).filter(
    (s) => !classFilter || classes.find((c) => c.id === classFilter)?.memberIds.includes(s.id),
  )

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Studenti</h1>
          <p>Registra chi deve fare la simulazione, poi crea la sua sessione.</p>
        </div>
      </div>

      <RegistraStudente onRegistered={load} />

      <section className="sezione">
        <div className="sezione-testa">
          <h2>I tuoi studenti</h2>
        </div>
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
          {classes.length > 0 && (
            <>
              <label className="sr-only" htmlFor="filtro-classe">
                Classe
              </label>
              <select id="filtro-classe" className="select input-strumenti" value={classFilter} onChange={(e) => setClassFilter(e.target.value)}>
                <option value="">Tutte le classi</option>
                {classes.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                    {c.archived_at ? ' (archiviata)' : ''}
                  </option>
                ))}
              </select>
            </>
          )}
          <span className="conteggio" aria-live="polite">
            {students && (shown.length === students.length ? `${students.length} studenti` : `${shown.length} di ${students.length} studenti`)}
          </span>
        </div>
        {loadError ? (
          <div className="avviso avviso-errore" role="alert">
            Elenco non caricato: controlla la connessione e ricarica la pagina.
          </div>
        ) : students === null ? (
          <p className="muted">Caricamento…</p>
        ) : students.length === 0 ? (
          <div className="carta vuoto">
            <h3>Nessuno studente registrato</h3>
            <p>Usa il modulo qui sopra: basta il codice dello studente.</p>
          </div>
        ) : shown.length === 0 ? (
          <div className="vuoto-elenco">Nessuno studente con questi filtri. Cambia la ricerca o la classe.</div>
        ) : (
          <div className="tabella-contenitore">
            <table className="tabella tabella-carte">
              <thead>
                <tr>
                  <th scope="col">Codice studente</th>
                  <th scope="col">Registrato il</th>
                  <th scope="col">Classi</th>
                  <th scope="col">Studio</th>
                  <th scope="col">
                    <span className="sr-only">Azioni</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {shown.map((s) => (
                  <tr key={s.id}>
                    <td>
                      <Link className="codice link-codice" to={`/studenti/${s.id}`} aria-label={`Risultati di ${s.participant_code}`}>
                        {s.participant_code}
                      </Link>
                    </td>
                    <td data-label="Registrato il" className="muted">{formatDate(s.created_at)}</td>
                    <td data-label="Classi" className="muted">
                      {classes
                        .filter((c) => c.memberIds.includes(s.id))
                        .map((c) => c.name)
                        .join(', ') || '—'}
                    </td>
                    <td data-label="Studio" className="muted">{study ? studyShort(study.materials, study.rows, s.id) : ''}</td>
                    <td className="azioni">
                      <Link className="btn btn-secondario btn-piccolo" to={`/sessioni/nuova?studente=${s.id}`}>
                        Crea sessione
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
