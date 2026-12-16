// Persone della classe (RF-31): il formatore e gli studenti iscritti, con iscrizione e uscita,
// studio di ciascuno (RF-26) ed esito dell'ultima simulazione nella classe.
import { useState } from 'react'
import { Link } from 'react-router'
import { useClasse } from './contesto'
import { addMember, removeMember } from '../../../lib/classesData'
import { studyLine, summarizeStudy } from '../../../lib/study'
import { OUTCOME_CLASSES, OUTCOME_LABELS, outcomeOf, type AttemptOverview } from '../../../lib/results'
import { formatDateTime, initials } from '../../../lib/format'

export function Persone() {
  const { data, canEdit, reload } = useClasse()
  const { cls } = data
  const [toAdd, setToAdd] = useState('')
  const [error, setError] = useState<string | null>(null)
  const lastAttempt = new Map<string, AttemptOverview>()
  for (const a of data.attempts) if (a.participant_id) lastAttempt.set(a.participant_id, a)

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

  return (
    <>
      <section className="sezione">
        <h2>Formatore</h2>
        <p className="persona persona-formatore">
          <span className="avatar" aria-hidden="true">
            {initials(data.trainerName)}
          </span>
          {data.trainerName}
        </p>
      </section>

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
        <h2>Studenti ({data.members.length})</h2>
        {data.members.length === 0 ? (
          <div className="carta vuoto">
            <h3>Nessuno studente</h3>
            <p>{canEdit ? 'Aggiungili con il modulo qui sopra.' : 'Il formatore non ha ancora iscritto nessuno.'}</p>
          </div>
        ) : (
          <div className="tabella-contenitore">
            <table className="tabella tabella-carte">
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
                  const last = lastAttempt.get(m.id)
                  const outcome = last ? outcomeOf(last) : null
                  return (
                    <tr key={m.id}>
                      <td>
                        <Link className="codice link-codice" to={`/studenti/${m.id}`}>
                          {m.code}
                        </Link>
                      </td>
                      <td data-label="Studio" className="muted">
                        {data.material ? studyLine(summarizeStudy(data.material, data.progress.filter((p) => p.participant_id === m.id))) : '—'}
                      </td>
                      <td data-label="Ultima simulazione">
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
