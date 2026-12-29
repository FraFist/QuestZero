// Scheda dello studente del formatore (punto 17 di docs/da-fare.md, RF-17), sul modello di
// anteprime/definitive/scheda-studente.html: nome e codice, prove nel visore, errori da rivedere
// insieme e classi. Nome e cognome si cambiano con "Modifica dati" (RF-20, funzione
// set_student_name); il codice no, perché collega lo studente alle sue prove. Niente avanzamento
// nelle lezioni (punto 8). Uno studente si toglie da una classe solo dalla pagina della classe.
// La RLS restituisce solo gli studenti e le sessioni del formatore (RF-22).
import { useEffect, useRef, useState, type CSSProperties, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { righePerId, tutteLeRighe } from '../../lib/righe'
import { loadAiuti, loadErrori } from '../../lib/studentData'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import { addMember } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { loadSituations, type SituationOption } from '../../lib/sessions'
import { NAME_MAX, saveStudentName } from '../../lib/students'
import { etichetta, nomeCompleto, personaDa, type Persona } from '../../lib/nomi'
import { sigla } from '../../lib/elencoStudenti'
import { passiConAiuto, type Aiuto } from '../../lib/guida'
import { daRivedere, fraseProve, prove, tempoProva, testoEsito, type Prova } from '../../lib/schedaStudente'
import type { AttemptError, AttemptOverview } from '../../lib/results'
import { plural } from '../../lib/cerca'
import { whenAt } from '../../lib/quando'
import { lookOf, situationLook, tintVars } from '../../lib/tinte'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'
import { Menu } from '../../components/formatore/Menu'
import { useAvviso } from '../../components/formatore/avviso-context'

interface Dati extends Persona {
  trainerId: string | null
  attempts: AttemptOverview[]
  errors: AttemptError[]
  helps: Aiuto[]
  /** Situazione di ogni sessione (RF-37), per titolo e disegno della prova. */
  situationOf: Map<string, string | null>
  situations: Map<string, SituationOption[]>
  classes: ClassItem[]
}

export function Studente() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const avviso = useAvviso()
  const auth = useAuth()
  const me = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [dati, setDati] = useState<Dati | null | undefined>(undefined)
  const [error, setError] = useState(false)
  const [version, setVersion] = useState(0)
  const [now, setNow] = useState(() => new Date())
  const [modifica, setModifica] = useState(false)
  const [aggiungi, setAggiungi] = useState(false)

  useEffect(() => {
    let current = true
    void (async () => {
      const [p, a, c] = await Promise.all([
        supabase
          .from('profiles')
          .select('id, participant_code, first_name, last_name, trainer_id')
          .eq('id', id)
          .eq('role', 'participant')
          .maybeSingle(),
        tutteLeRighe((da, fino) =>
          supabase.from('attempt_overview').select('*').eq('participant_id', id).order('started_at').order('attempt_id').range(da, fino),
        ),
        loadClasses(),
      ])
      if (!p.data) {
        if (current) {
          setDati(null)
          setError(Boolean(p.error))
        }
        return
      }
      const attempts = a.data
      const scenarioIds = [...new Set(attempts.map((x) => x.scenario_id).filter((x): x is string => Boolean(x)))]
      const [e, h, s, sit] = await Promise.all([
        loadErrori(attempts.map((x) => x.attempt_id)),
        loadAiuti(attempts),
        righePerId(
          attempts.map((x) => x.session_id),
          (ids, da, fino) => supabase.from('sessions').select('id, situation_id').in('id', ids).order('id').range(da, fino),
        ),
        Promise.all(scenarioIds.map(async (x) => [x, await loadSituations(x)] as const)),
      ])
      if (!current) return
      setDati({
        ...personaDa(p.data),
        trainerId: p.data.trainer_id,
        attempts,
        errors: e.data,
        helps: h.data,
        situationOf: new Map(s.data.map((x) => [x.id, x.situation_id])),
        situations: new Map(sit),
        classes: [...c.classes].sort((x, y) => x.name.localeCompare(y.name, 'it')),
      })
      setError(a.error || c.error || e.error || h.error || s.error)
      setNow(new Date())
    })()
    return () => {
      current = false
    }
  }, [id, version])

  if (dati === undefined) {
    return (
      <div className="f-dentro">
        <p className="f-gr" role="status">
          Caricamento…
        </p>
      </div>
    )
  }
  if (dati === null) {
    return (
      <div className="f-dentro">
        <Link className="f-torna" to="/studenti">
          <FIcona name="indietro" />
          Studenti
        </Link>
        <h1 className="f-h1">Studente non trovato</h1>
        <p className="f-gr">{error ? 'Non è stato possibile caricare la scheda: riprova tra poco.' : 'Lo studente non esiste o non è tra i tuoi.'}</p>
      </div>
    )
  }

  const mine = dati.trainerId === me
  const list = prove(dati.attempts)
  const rivedere = daRivedere(dati.errors)
  // Passi della partita guidata finita più di recente, da ripassare insieme (RF-50).
  const ultimaGuida = list.find((p) => p.guided && p.esito !== 'on')
  const aiutati = passiConAiuto(dati.helps.filter((h) => h.attempt_id === ultimaGuida?.attemptId))
  const sue = dati.classes.filter((c) => c.memberIds.includes(id))
  const libere = dati.classes.filter((c) => !c.archived_at && c.trainer_id === dati.trainerId && !c.memberIds.includes(id))
  const nome = nomeCompleto(dati)
  const first = sue.find((c) => !c.archived_at) ?? sue[0]
  const nameOf = new Map(dati.attempts.map((a) => [a.scenario_id, a.scenario_name]))

  function titolo(p: Prova): string {
    const situation = dati?.situationOf.get(p.sessionId) ?? null
    const label = situation ? dati?.situations.get(p.scenarioId)?.find((s) => s.id === situation)?.label : null
    return label ?? nameOf.get(p.scenarioId) ?? p.scenarioId
  }

  return (
    <div className="f-dentro f-sch">
      <Link className="f-torna" to="/studenti">
        <FIcona name="indietro" />
        Studenti
      </Link>
      {error && (
        <p className="f-errp" role="alert">
          Una parte dei dati non si è caricata: riprova tra poco.
        </p>
      )}
      <div className="f-sch-capo">
        <span className="f-tond" style={first ? (tintVars(lookOf(first).tinta) as CSSProperties) : undefined} aria-hidden="true">
          {sigla(dati)}
        </span>
        <div>
          <h1 className="f-h1">{etichetta(dati)}</h1>
          <p>{nome ? dati.code : 'Nome non ancora inserito'}</p>
        </div>
        {mine && (
          <div className="f-az">
            <button className="f-btn" type="button" onClick={() => navigate(`/sessioni/nuova?studente=${id}`)}>
              <FIcona name="visore" />
              Avvia sessione VR
            </button>
            <Menu label="Altre azioni" className="f-grande">
              <button type="button" onClick={() => setModifica(true)}>
                Modifica dati
              </button>
            </Menu>
          </div>
        )}
      </div>

      <div className="f-colo">
        <section aria-labelledby="f-pr-tit">
          <h2 id="f-pr-tit">Prove nel visore</h2>
          {list.length > 0 ? (
            <>
              <p className="f-som">{fraseProve(list)}</p>
              <ul className="f-prove">
                {list.map((p) => {
                  const tempo = tempoProva(p.ms)
                  return (
                    <li key={p.attemptId}>
                      <Link to={`/sessioni/${p.sessionId}`}>
                        <Copertina aspetto={situationLook(dati.situationOf.get(p.sessionId))} />
                        <div>
                          <strong>{titolo(p)}</strong>
                          <p>{capitalize(whenAt(p.startedAt, now))}</p>
                        </div>
                        <div className="f-de">
                          <span className={`f-es f-${p.esito}`}>{testoEsito(p)}</span>
                          {p.esito !== 'on' && (
                            <p>
                              {[tempo, p.guided ? plural(p.helps, 'aiuto', 'aiuti') : p.esito === 'in' ? null : plural(p.points, 'punto', 'punti')]
                                .filter(Boolean)
                                .join(', ')}
                            </p>
                          )}
                        </div>
                      </Link>
                    </li>
                  )
                })}
              </ul>
            </>
          ) : (
            <div className="f-nul">
              <strong>Ancora nessuna prova</strong>
              <p>{mine ? 'Avvia una sessione VR: esito' : 'Esito'}, tempo ed errori compaiono qui appena la prova finisce.</p>
            </div>
          )}
        </section>

        <div className="f-lat">
          {rivedere.length > 0 && (
            <section className="f-riv" aria-labelledby="f-riv-tit">
              <h2 id="f-riv-tit">Da rivedere insieme</h2>
              <ul>
                {rivedere.map((r) => (
                  <li key={r.key}>
                    {r.label}
                    <span>{r.volte === 1 ? '1 volta' : `${r.volte} volte`}</span>
                  </li>
                ))}
              </ul>
            </section>
          )}
          {aiutati.length > 0 && (
            <section className="f-riv f-riv-g" aria-labelledby="f-aiu-tit">
              <h2 id="f-aiu-tit">Dove è servito aiuto</h2>
              <p className="f-gr">Ultima partita con la guida</p>
              <ul>
                {aiutati.map((p) => (
                  <li key={p.key}>
                    {p.label}
                    {p.aiuti.map((t) => (
                      <span key={t}>{t}</span>
                    ))}
                  </li>
                ))}
              </ul>
            </section>
          )}
          <section className="f-cls" aria-labelledby="f-cls-tit">
            <h2 id="f-cls-tit">Classi</h2>
            {sue.length > 0 ? (
              <ul>
                {sue.map((c) => (
                  <li key={c.id}>
                    <Link to={`/classi/${c.id}/partecipanti`}>
                      <Copertina aspetto={lookOf(c)} />
                      <strong>{c.name}</strong>
                      {c.archived_at && <small>Archiviata</small>}
                    </Link>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="f-gr">Non è in nessuna classe.</p>
            )}
            {mine && libere.length > 0 && (
              <button className="f-agg" type="button" onClick={() => setAggiungi(true)}>
                Aggiungi a una classe
              </button>
            )}
          </section>
        </div>
      </div>

      <Finestra open={modifica} onClose={() => setModifica(false)} labelledBy="f-mod-tit" closeOnBackdrop={false}>
        {modifica && (
          <ModificaDati
            studentId={id}
            persona={dati}
            onCancel={() => setModifica(false)}
            onSaved={() => {
              setModifica(false)
              avviso('Dati aggiornati.')
              setVersion((v) => v + 1)
            }}
          />
        )}
      </Finestra>
      <Finestra open={aggiungi} onClose={() => setAggiungi(false)} labelledBy="f-acl-tit" closeOnBackdrop={false}>
        {aggiungi && (
          <AggiungiClasse
            studentId={id}
            who={etichetta(dati)}
            classes={libere}
            onCancel={() => setAggiungi(false)}
            onSaved={(name) => {
              setAggiungi(false)
              avviso(`Aggiunto a ${name}.`)
              setVersion((v) => v + 1)
            }}
          />
        )}
      </Finestra>
    </div>
  )
}

function capitalize(s: string): string {
  return s.charAt(0).toUpperCase() + s.slice(1)
}

/** "Modifica dati": nome e cognome, obbligatori tutti e due. Il codice non si cambia. */
function ModificaDati({
  studentId,
  persona,
  onCancel,
  onSaved,
}: {
  studentId: string
  persona: Persona
  onCancel: () => void
  onSaved: () => void
}) {
  const [firstName, setFirstName] = useState(persona.firstName ?? '')
  const [lastName, setLastName] = useState(persona.lastName ?? '')
  const [bad, setBad] = useState<'first' | 'last' | null>(null)
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  const firstRef = useRef<HTMLInputElement>(null)
  const lastRef = useRef<HTMLInputElement>(null)

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (busy) return
    const which = !firstName.trim() ? 'first' : !lastName.trim() ? 'last' : null
    setBad(which)
    if (which) {
      setMessage(which === 'first' ? 'Scrivi il nome.' : 'Scrivi il cognome.')
      ;(which === 'first' ? firstRef : lastRef).current?.focus()
      return
    }
    setBusy(true)
    setMessage('')
    const ok = await saveStudentName(studentId, firstName, lastName)
    setBusy(false)
    if (ok) onSaved()
    else setMessage('Non è stato possibile salvare: riprova tra poco.')
  }

  return (
    <form className="f-form" onSubmit={(e) => void submit(e)} noValidate>
      <h2 id="f-mod-tit">Modifica dati</h2>
      <div className="f-due2">
        <label>
          Nome
          <input
            ref={firstRef}
            value={firstName}
            maxLength={NAME_MAX}
            autoComplete="off"
            autoFocus
            aria-invalid={bad === 'first'}
            onChange={(e) => setFirstName(e.target.value)}
          />
        </label>
        <label>
          Cognome
          <input
            ref={lastRef}
            value={lastName}
            maxLength={NAME_MAX}
            autoComplete="off"
            aria-invalid={bad === 'last'}
            onChange={(e) => setLastName(e.target.value)}
          />
        </label>
      </div>
      <p className="f-aiu">Il codice {persona.code} non si cambia: collega lo studente alle sue prove.</p>
      <p className="f-err" role="alert">
        {message}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={busy}>
          {busy ? 'Salvataggio…' : 'Salva'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
    </form>
  )
}

/** "Aggiungi a una classe": solo le classi attive del formatore dove lo studente non è già. */
function AggiungiClasse({
  studentId,
  who,
  classes,
  onCancel,
  onSaved,
}: {
  studentId: string
  who: string
  classes: ClassItem[]
  onCancel: () => void
  onSaved: (name: string) => void
}) {
  const [classId, setClassId] = useState(classes[0]?.id ?? '')
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (busy || !classId) return
    setBusy(true)
    setMessage('')
    const ok = await addMember(classId, studentId)
    setBusy(false)
    if (ok) onSaved(classes.find((c) => c.id === classId)?.name ?? 'la classe')
    else setMessage('Non è stato possibile aggiungerlo: riprova tra poco.')
  }

  return (
    <form className="f-form" onSubmit={(e) => void submit(e)}>
      <h2 id="f-acl-tit">Aggiungi {who} a una classe</h2>
      <label>
        Classe
        <select value={classId} autoFocus onChange={(e) => setClassId(e.target.value)}>
          {classes.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </label>
      <p className="f-err" role="alert">
        {message}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={busy}>
          {busy ? 'Aggiunta…' : 'Aggiungi'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
    </form>
  )
}
