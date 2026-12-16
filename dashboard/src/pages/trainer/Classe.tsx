// Pagina di una classe (RF-31): iscritti con studio (RF-26) ed esito dell'ultima simulazione
// nella classe, iscrizione e uscita degli studenti, sessione e riepilogo della classe.
// Solo il formatore della classe modifica; l'amministratore consulta (RLS, RF-22).
import { useCallback, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadScenarioNames } from '../../lib/sessions'
import { addMember, removeMember, setArchived } from '../../lib/classesData'
import { membersLabel } from '../../lib/classes'
import { loadMaterials, loadProgress } from '../../lib/studyData'
import { studyLine, summarizeStudy, type ProgressRow, type StudyMaterial } from '../../lib/study'
import { OUTCOME_CLASSES, OUTCOME_LABELS, outcomeOf, type AttemptOverview } from '../../lib/results'
import { formatDate, formatDateTime } from '../../lib/format'

interface Data {
  cls: { id: string; name: string; scenario_id: string; trainer_id: string; archived_at: string | null; created_at: string }
  scenarioName: string
  members: { id: string; code: string }[]
  /** Studenti del formatore non ancora iscritti (per il menu "Aggiungi"). */
  others: { id: string; code: string }[]
  material: StudyMaterial | null
  progress: ProgressRow[]
  lastAttempt: Map<string, AttemptOverview>
}

export function Classe() {
  const { id = '' } = useParams()
  const auth = useAuth()
  const isTrainer = auth.status === 'signed_in' && auth.profile.role === 'trainer'
  const [data, setData] = useState<Data | null | undefined>(undefined)
  const [version, setVersion] = useState(0)
  const [toAdd, setToAdd] = useState('')
  const [error, setError] = useState<string | null>(null)
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  useEffect(() => {
    let current = true
    void (async () => {
      const cls = await supabase
        .from('classes')
        .select('id, name, scenario_id, trainer_id, archived_at, created_at, class_members(participant_id)')
        .eq('id', id)
        .maybeSingle()
      if (!cls.data) {
        if (current) setData(null)
        return
      }
      const memberIds = (cls.data.class_members ?? []).map((m) => m.participant_id)
      const [students, names, materials, progress, attempts] = await Promise.all([
        supabase.from('profiles').select('id, participant_code').eq('role', 'participant').order('participant_code'),
        loadScenarioNames(),
        loadMaterials(),
        loadProgress(memberIds),
        supabase.from('attempt_overview').select('*').eq('class_id', id).order('started_at'),
      ])
      if (!current) return
      const all = (students.data ?? []).map((s) => ({ id: s.id, code: s.participant_code ?? s.id }))
      const lastAttempt = new Map<string, AttemptOverview>()
      for (const a of attempts.data ?? []) if (a.participant_id) lastAttempt.set(a.participant_id, a)
      const { class_members: _m, ...plain } = cls.data
      setData({
        cls: plain,
        scenarioName: names.get(cls.data.scenario_id) ?? cls.data.scenario_id,
        members: all.filter((s) => memberIds.includes(s.id)),
        // Il formatore della classe vede solo i propri studenti: sono tutti candidati.
        others: all.filter((s) => !memberIds.includes(s.id)),
        material: materials.materials.find((m) => m.scenarioId === cls.data!.scenario_id) ?? null,
        progress: progress.rows,
        lastAttempt,
      })
    })()
    return () => {
      current = false
    }
  }, [id, version])

  if (data === undefined) return <p className="muted">Caricamento…</p>
  if (data === null) {
    return (
      <section className="carta vuoto">
        <h1>Classe non trovata</h1>
        <p>Non esiste, oppure è una classe di un altro formatore.</p>
        <Link className="btn btn-secondario" to="/classi">
          Torna alle classi
        </Link>
      </section>
    )
  }

  const { cls } = data
  const canEdit = isTrainer && auth.status === 'signed_in' && cls.trainer_id === auth.session.user.id

  async function add() {
    if (!toAdd) return
    setError(null)
    if (await addMember(cls.id, toAdd)) {
      setToAdd('')
      reload()
    } else setError('Studente non aggiunto. Riprova.')
  }

  async function remove(participantId: string) {
    setError(null)
    if (await removeMember(cls.id, participantId)) reload()
    else setError('Studente non tolto. Riprova.')
  }

  async function toggleArchive() {
    if (await setArchived(cls.id, !cls.archived_at)) reload()
  }

  return (
    <>
      <div className="pagina-testa">
        <div>
          <p className="sopratitolo">
            <Link className="link" to="/classi">
              Classi
            </Link>
            {cls.archived_at && <span className="esito esito-neutro"> Archiviata</span>}
          </p>
          <h1>{cls.name}</h1>
          <p>
            {data.scenarioName} · {membersLabel(data.members.length)} · dal {formatDate(cls.created_at)}
          </p>
        </div>
        <div className="azioni-pagina">
          <Link className="btn btn-secondario" to={`/riepilogo?classe=${cls.id}`}>
            Riepilogo della classe
          </Link>
          {canEdit && (
            <button className="btn btn-secondario" type="button" onClick={() => void toggleArchive()}>
              {cls.archived_at ? 'Riattiva' : 'Archivia'}
            </button>
          )}
        </div>
      </div>

      {canEdit && !cls.archived_at && (
        <section className="carta sezione">
          <div>
            <h2>Aggiungi studenti</h2>
            <p className="muted">
              Solo i tuoi studenti. Uno studente può stare in più classi. Per registrarne uno nuovo vai su{' '}
              <Link className="link" to="/studenti">
                Studenti
              </Link>
              .
            </p>
          </div>
          {data.others.length === 0 ? (
            <p className="muted">Tutti i tuoi studenti sono già in questa classe.</p>
          ) : (
            <div className="modulo-riga modulo-riga-due">
              <div className="campo">
                <label htmlFor="aggiungi-studente">Studente</label>
                <select id="aggiungi-studente" className="select codice" value={toAdd} onChange={(e) => setToAdd(e.target.value)}>
                  <option value="">Scegli uno studente</option>
                  {data.others.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.code}
                    </option>
                  ))}
                </select>
              </div>
              <button className="btn btn-primario" type="button" disabled={!toAdd} onClick={() => void add()}>
                Aggiungi
              </button>
            </div>
          )}
          {error && (
            <p className="stato-modulo errore" role="alert">
              {error}
            </p>
          )}
        </section>
      )}

      <section className="sezione">
        <h2>Studenti della classe</h2>
        {data.members.length === 0 ? (
          <div className="carta vuoto">
            <h3>Nessuno studente</h3>
            <p>{canEdit ? 'Aggiungili con il modulo qui sopra.' : 'Il formatore non ha ancora iscritto nessuno.'}</p>
          </div>
        ) : (
          <div className="tabella-contenitore">
            <table className="tabella">
              <thead>
                <tr>
                  <th scope="col">Codice</th>
                  <th scope="col">Studio</th>
                  <th scope="col">Ultima simulazione</th>
                  <th scope="col">
                    <span className="sr-only">Azioni</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {data.members.map((m) => {
                  const last = data.lastAttempt.get(m.id)
                  const outcome = last ? outcomeOf(last) : null
                  return (
                    <tr key={m.id}>
                      <td>
                        <Link className="codice link-codice" to={`/studenti/${m.id}`}>
                          {m.code}
                        </Link>
                      </td>
                      <td className="muted">
                        {data.material ? studyLine(summarizeStudy(data.material, data.progress.filter((p) => p.participant_id === m.id))) : '—'}
                      </td>
                      <td>
                        {last && outcome ? (
                          <>
                            <span className={`esito ${OUTCOME_CLASSES[outcome]}`}>{OUTCOME_LABELS[outcome]}</span>{' '}
                            <span className="muted">{formatDateTime(last.started_at)}</span>
                          </>
                        ) : (
                          <span className="muted">Non ancora</span>
                        )}
                      </td>
                      <td className="azioni">
                        {canEdit && !cls.archived_at && (
                          <Link className="btn btn-secondario btn-piccolo" to={`/sessioni/nuova?studente=${m.id}&classe=${cls.id}`}>
                            Crea sessione
                          </Link>
                        )}
                        {canEdit && (
                          <button className="btn btn-secondario btn-piccolo" type="button" onClick={() => void remove(m.id)}>
                            Togli
                          </button>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
