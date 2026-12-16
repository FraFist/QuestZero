// Classi del formatore (RF-31): elenco e creazione. Una classe ha un nome e uno scenario;
// gli studenti si iscrivono dalla pagina della classe. L'amministratore le vede tutte.
import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { supabase } from '../../lib/supabase'
import { staffLabel } from '../../lib/admin'
import { loadScenarioNames } from '../../lib/sessions'
import { createClass, loadClasses } from '../../lib/classesData'
import { membersLabel, validateClassName, type ClassItem } from '../../lib/classes'
import { formatDate } from '../../lib/format'

export function Classi() {
  const auth = useAuth()
  const isTrainer = auth.status === 'signed_in' && auth.profile.role === 'trainer'
  const [classes, setClasses] = useState<ClassItem[] | null>(null)
  const [names, setNames] = useState<Map<string, string>>(new Map())
  const [loadError, setLoadError] = useState(false)
  // Amministratore: nome del formatore su ogni classe e filtro per formatore (RF-22).
  const [trainers, setTrainers] = useState<Map<string, string>>(new Map())
  const [trainerFilter, setTrainerFilter] = useState('')

  useEffect(() => {
    let current = true
    void Promise.all([
      loadClasses(),
      loadScenarioNames(),
      isTrainer ? Promise.resolve(null) : supabase.from('profiles').select('id, display_name').eq('role', 'trainer'),
    ]).then(([c, n, t]) => {
      if (!current) return
      setClasses(c.classes)
      setLoadError(c.error)
      setNames(n)
      if (t) setTrainers(new Map((t.data ?? []).map((p) => [p.id, staffLabel(p.display_name, p.id)])))
    })
    return () => {
      current = false
    }
  }, [isTrainer])

  const shown = classes?.filter((c) => !trainerFilter || c.trainer_id === trainerFilter) ?? null
  const trainerOptions = [...trainers.entries()]
    .filter(([id]) => classes?.some((c) => c.trainer_id === id))
    .sort((a, b) => a[1].localeCompare(b[1], 'it'))

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Classi</h1>
          <p>Dividi gli studenti per gruppo e scenario: ogni classe ha i suoi risultati, il suo studio e il suo riepilogo.</p>
        </div>
      </div>

      {isTrainer && <NuovaClasse scenarios={names} />}

      <section className="sezione">
        <div className="sezione-testa">
          <h2>{isTrainer ? 'Le tue classi' : 'Tutte le classi'}</h2>
          {!isTrainer && trainerOptions.length > 1 && (
            <div className="campo filtro-classe">
              <label htmlFor="filtro-formatore-classi">Formatore</label>
              <select
                id="filtro-formatore-classi"
                className="select"
                value={trainerFilter}
                onChange={(e) => setTrainerFilter(e.target.value)}
              >
                <option value="">Tutti i formatori</option>
                {trainerOptions.map(([id, label]) => (
                  <option key={id} value={id}>
                    {label}
                  </option>
                ))}
              </select>
            </div>
          )}
        </div>
        {loadError ? (
          <div className="avviso avviso-errore" role="alert">
            Classi non caricate: controlla la connessione e ricarica la pagina.
          </div>
        ) : shown === null ? (
          <p className="muted">Caricamento…</p>
        ) : shown.length === 0 ? (
          <div className="carta vuoto">
            <h3>Nessuna classe</h3>
            <p>{isTrainer ? 'Crea la prima con il modulo qui sopra.' : 'I formatori non hanno ancora creato classi.'}</p>
          </div>
        ) : (
          <ul className="elenco-classi">
            {shown.map((c) => (
              <li key={c.id}>
                <Link className="carta classe-carta" to={`/classi/${c.id}`}>
                  <span className="classe-nome">{c.name}</span>
                  <span className="muted">{names.get(c.scenario_id) ?? c.scenario_id}</span>
                  {!isTrainer && <span className="muted">{trainers.get(c.trainer_id) ?? 'Formatore'}</span>}
                  <span className="muted">
                    {membersLabel(c.memberIds.length)} · dal {formatDate(c.created_at)}
                  </span>
                  {c.archived_at && <span className="esito esito-neutro">Archiviata</span>}
                </Link>
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function NuovaClasse({ scenarios }: { scenarios: Map<string, string> }) {
  const auth = useAuth()
  const navigate = useNavigate()
  const [name, setName] = useState('')
  const [scenarioId, setScenarioId] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const chosen = scenarioId || ([...scenarios.keys()][0] ?? '')

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in') return
    const invalid = validateClassName(name)
    if (invalid || !chosen) {
      setError(invalid ?? 'Scegli lo scenario.')
      return
    }
    setSending(true)
    const id = await createClass(auth.session.user.id, name, chosen)
    setSending(false)
    if (!id) {
      setError('Classe non creata. Riprova tra poco.')
      return
    }
    navigate(`/classi/${id}`)
  }

  return (
    <section className="carta sezione">
      <div>
        <h2>Nuova classe</h2>
        <p className="muted">Ad esempio il gruppo di un'azienda in un mese. Lo scenario non si cambia dopo.</p>
      </div>
      <form className="modulo-riga" onSubmit={(e) => void onSubmit(e)} noValidate>
        <div className="campo">
          <label htmlFor="classe-nome">Nome</label>
          <input
            id="classe-nome"
            className="input"
            value={name}
            maxLength={80}
            placeholder="Magazzino Rossi, gennaio"
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? 'classe-errore' : undefined}
            onChange={(e) => setName(e.target.value)}
          />
          {error && (
            <span id="classe-errore" className="errore-campo">
              {error}
            </span>
          )}
        </div>
        <div className="campo">
          <label htmlFor="classe-scenario">Scenario</label>
          <select id="classe-scenario" className="select" value={chosen} onChange={(e) => setScenarioId(e.target.value)}>
            {[...scenarios.entries()].map(([id, label]) => (
              <option key={id} value={id}>
                {label}
              </option>
            ))}
          </select>
        </div>
        <button className="btn btn-primario" type="submit" disabled={sending}>
          {sending ? 'Creazione…' : 'Crea classe'}
        </button>
      </form>
    </section>
  )
}
