// Studenti del formatore (RF-20, RF-22, RF-31; punto 16 di docs/da-fare.md), sul modello di
// anteprime/definitive/studenti.html: elenco a gruppi secondo "Ordina per", 25 alla volta, con
// classi, esito dell'ultima prova e il visore che apre Nuova sessione VR con lo studente già
// scelto. La registrazione è in un pop-up. La RLS restituisce solo gli studenti del formatore.
// Niente avanzamento nelle lezioni (punto 8) e nessuna email in pagina (RNF-19).
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { supabase } from '../../lib/supabase'
import { tutteLeRighe } from '../../lib/righe'
import { useAuth } from '../../lib/auth-context'
import { loadClasses, addMember } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { NAME_MAX, registerStudent, validateStudentForm, type StudentFormErrors } from '../../lib/students'
import {
  ESITI_STUDENTE,
  filtra,
  nomeDi,
  ORDINI,
  primi,
  raggruppa,
  sigla,
  ultimaProva,
  type Ordine,
  type RigaStudente,
} from '../../lib/elencoStudenti'
import { esitoTesto, type Esito } from '../../lib/elencoSessioni'
import { relDay } from '../../lib/quando'
import { plural } from '../../lib/cerca'
import { lookOf, tintVars } from '../../lib/tinte'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'
import { useAvviso } from '../../components/formatore/avviso-context'

const PAGE = 25
const ORDER_KEY = 'qz-ordine-studenti'

function savedOrder(): Ordine {
  try {
    const v = localStorage.getItem(ORDER_KEY)
    if (ORDINI.some((o) => o.value === v)) return v as Ordine
  } catch {
    // Senza localStorage si parte dal cognome.
  }
  return 'cognome'
}

export function Studenti() {
  const avviso = useAvviso()
  const navigate = useNavigate()
  // "I tuoi studenti": quelli visti solo grazie a una classe condivisa restano in quella classe (RF-46).
  const auth = useAuth()
  const me = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [rows, setRows] = useState<RigaStudente[] | null>(null)
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [error, setError] = useState(false)
  const [version, setVersion] = useState(0)
  const [now] = useState(() => new Date())
  const [classe, setClasse] = useState('')
  const [esito, setEsito] = useState<Esito | ''>('')
  const [ordine, setOrdine] = useState<Ordine>(savedOrder)
  const [cerca, setCerca] = useState('')
  const [max, setMax] = useState(PAGE)
  const [nuovo, setNuovo] = useState(false)

  useEffect(() => {
    if (!me) return
    let current = true
    void (async () => {
      const [p, c, a] = await Promise.all([
        tutteLeRighe((da, fino) =>
          supabase
            .from('profiles')
            .select('id, participant_code, first_name, last_name')
            .eq('role', 'participant')
            .eq('trainer_id', me)
            .order('id')
            .range(da, fino),
        ),
        loadClasses(),
        tutteLeRighe((da, fino) =>
          supabase
            .from('attempt_overview')
            .select('participant_id, started_at, ended_at, end_reason, outcome, errors_total, guided')
            .not('participant_id', 'is', null)
            .order('started_at')
            .order('attempt_id')
            .range(da, fino),
        ),
      ])
      if (!current) return
      const last = ultimaProva(a.data, Date.now())
      const sorted = c.classes.filter((x) => x.trainer_id === me).sort((x, y) => x.name.localeCompare(y.name, 'it'))
      setClasses(sorted)
      setRows(
        p.data.map((s) => {
          const l = last.get(s.id)
          return {
            id: s.id,
            code: s.participant_code ?? '',
            firstName: s.first_name,
            lastName: s.last_name,
            classes: sorted.filter((k) => k.memberIds.includes(s.id)).map((k) => ({ id: k.id, name: k.name, cover_tint: k.cover_tint, cover_drawing: k.cover_drawing })),
            esito: l?.esito ?? 'no',
            errors: l?.errors ?? 0,
            lastAt: l?.at ?? null,
          }
        }),
      )
      setError(p.error || c.error || a.error)
    })()
    return () => {
      current = false
    }
  }, [version, me])

  function changeOrder(o: Ordine) {
    setOrdine(o)
    setMax(PAGE)
    try {
      localStorage.setItem(ORDER_KEY, o)
    } catch {
      // L'ordine resta solo per questa visita.
    }
  }

  const all = rows ?? []
  const shown = filtra(all, { classe, esito, cerca })
  const { groups, more } = primi(raggruppa(shown, ordine, classe, now), max)
  const active = classes.filter((c) => !c.archived_at)

  function resetFilters() {
    setClasse('')
    setEsito('')
    setCerca('')
    setMax(PAGE)
  }

  return (
    <div className="f-dentro f-stu">
      <div className="f-box">
        <div className="f-capo">
          <h1 className="f-h1">Studenti</h1>
          {all.length > 0 && (
            <button className="f-btn" type="button" onClick={() => setNuovo(true)}>
              <FIcona name="piu" />
              Nuovo studente
            </button>
          )}
        </div>

        {error && <p className="f-errp">Elenco non caricato del tutto: controlla la connessione e ricarica la pagina.</p>}

        {rows === null ? (
          <p className="f-gr" style={{ marginTop: 32 }}>
            Caricamento…
          </p>
        ) : all.length === 0 ? (
          <section className="f-spri">
            <h2>Ancora nessuno studente</h2>
            <p>Aggiungi chi deve fare la simulazione: basta il codice. Poi puoi metterlo in una classe e avviare la sua sessione.</p>
            <button className="f-btn" type="button" onClick={() => setNuovo(true)}>
              Aggiungi il primo studente
            </button>
          </section>
        ) : (
          <>
            <div className="f-filtri" role="search">
              <label>
                Classe
                <select
                  className="f-campo"
                  value={classe}
                  onChange={(e) => {
                    setClasse(e.target.value)
                    setMax(PAGE)
                  }}
                >
                  <option value="">Tutte le classi</option>
                  {classes.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                      {c.archived_at ? ' (archiviata)' : ''}
                    </option>
                  ))}
                  <option value="x">Senza classe</option>
                </select>
              </label>
              <label>
                Ultima prova
                <select
                  className="f-campo"
                  value={esito}
                  onChange={(e) => {
                    setEsito(e.target.value as Esito | '')
                    setMax(PAGE)
                  }}
                >
                  <option value="">Tutte</option>
                  {(['ok', 'ko', 'in', 'gu', 'no'] as const).map((k) => (
                    <option key={k} value={k}>
                      {ESITI_STUDENTE[k]}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Ordina per
                <select className="f-campo" value={ordine} onChange={(e) => changeOrder(e.target.value as Ordine)}>
                  {ORDINI.map((o) => (
                    <option key={o.value} value={o.value}>
                      {o.label}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Cerca
                <input
                  className="f-campo"
                  type="search"
                  placeholder="Nome, cognome o codice"
                  value={cerca}
                  onChange={(e) => {
                    setCerca(e.target.value)
                    setMax(PAGE)
                  }}
                />
              </label>
              <span className="f-conta" role="status">
                {shown.length === all.length ? plural(all.length, 'studente', 'studenti') : `${shown.length} di ${all.length}`}
              </span>
            </div>

            {shown.length === 0 ? (
              <p className="f-nes">
                Nessuno studente con questi filtri.{' '}
                <button type="button" onClick={resetFilters}>
                  Togli i filtri
                </button>
              </p>
            ) : (
              <table className="f-st" aria-label="Studenti">
                <colgroup>
                  <col style={{ width: '34%' }} />
                  <col />
                  <col style={{ width: '24%' }} />
                  <col style={{ width: 52 }} />
                </colgroup>
                {groups.map((g) => (
                  <tbody key={g.key}>
                    <tr className="f-g">
                      <th colSpan={4} scope="rowgroup">
                        {g.title}
                      </th>
                    </tr>
                    {g.rows.map((s) => (
                      <Riga
                        key={s.id}
                        s={s}
                        byFirst={ordine === 'nome'}
                        now={now}
                        onOpen={() => navigate(`/studenti/${s.id}`)}
                        onVisore={() => navigate(`/sessioni/nuova?studente=${s.id}`)}
                      />
                    ))}
                  </tbody>
                ))}
              </table>
            )}
            {more && (
              <button className="f-btn f-due f-piu" type="button" onClick={() => setMax((m) => m + PAGE)}>
                Mostra altri studenti
              </button>
            )}
          </>
        )}
      </div>

      <Finestra open={nuovo} onClose={() => setNuovo(false)} labelledBy="f-nst-tit" closeOnBackdrop={false}>
        <NuovoStudente
          classes={active}
          defaultClass={classe !== 'x' && active.some((c) => c.id === classe) ? classe : ''}
          onCancel={() => setNuovo(false)}
          onDone={(code, message) => {
            setNuovo(false)
            resetFilters()
            setCerca(code)
            setVersion((v) => v + 1)
            avviso(message)
          }}
        />
      </Finestra>
    </div>
  )
}

function Riga({
  s,
  byFirst,
  now,
  onOpen,
  onVisore,
}: {
  s: RigaStudente
  byFirst: boolean
  now: Date
  onOpen: () => void
  onVisore: () => void
}) {
  const name = nomeDi(s, byFirst)
  const hasName = name !== s.code
  const first = s.classes[0]
  return (
    <tr className="f-r" onClick={onOpen}>
      <td>
        <div className="f-pers">
          <span className="f-tond" style={first ? tintVars(lookOf(first).tinta) : undefined} aria-hidden="true">
            {sigla(s)}
          </span>
          <div>
            <Link to={`/studenti/${s.id}`} onClick={(e) => e.stopPropagation()}>
              {name}
            </Link>
            {hasName && <small>{s.code}</small>}
          </div>
        </div>
      </td>
      <td>
        {s.classes.length > 0 ? (
          s.classes.map((c, i) => (
            <span key={c.id}>
              {i > 0 && <br />}
              {c.name}
            </span>
          ))
        ) : (
          <span className="f-gr">Senza classe</span>
        )}
      </td>
      <td>
        <span className={`f-es f-${s.esito}`}>
          {s.esito === 'no' ? ESITI_STUDENTE.no : esitoTesto(s.esito, s.errors)}
        </span>
        {s.lastAt && <small>{relDay(s.lastAt, now)}</small>}
      </td>
      <td>
        <button
          className="f-vis"
          type="button"
          aria-label={`Avvia una sessione VR per ${name}`}
          title="Avvia sessione VR"
          onClick={(e) => {
            e.stopPropagation()
            onVisore()
          }}
        >
          <FIcona name="visore" />
        </button>
      </td>
    </tr>
  )
}

/** Pop-up "Nuovo studente" (RF-20): nome, cognome, codice, classe facoltativa, email e password facoltative. */
function NuovoStudente({
  classes,
  defaultClass,
  onCancel,
  onDone,
}: {
  classes: ClassItem[]
  defaultClass: string
  onCancel: () => void
  onDone: (code: string, message: string) => void
}) {
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [code, setCode] = useState('')
  const [classId, setClassId] = useState(defaultClass)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<StudentFormErrors>({})
  const [failure, setFailure] = useState('')
  const [sending, setSending] = useState(false)
  const refs = {
    firstName: useRef<HTMLInputElement>(null),
    lastName: useRef<HTMLInputElement>(null),
    participantCode: useRef<HTMLInputElement>(null),
    email: useRef<HTMLInputElement>(null),
    password: useRef<HTMLInputElement>(null),
  }
  const withEmail = email.trim() !== ''

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setFailure('')
    const found = validateStudentForm(code, email, withEmail ? password : '', { firstName, lastName })
    setErrors(found)
    const firstBad = (['firstName', 'lastName', 'participantCode', 'email', 'password'] as const).find((k) => found[k])
    if (firstBad) return refs[firstBad].current?.focus()

    setSending(true)
    const result = await registerStudent(code, email, { password: withEmail ? password : '', firstName, lastName })
    if (!result.ok) {
      setSending(false)
      if (result.field) {
        setErrors({ [result.field]: result.message })
        refs[result.field].current?.focus()
      } else setFailure(result.message)
      return
    }
    // La classe si assegna dopo la registrazione: se non riesce lo diciamo, lo studente c'è già.
    const inClass = classId ? await addMember(classId, result.participantId) : true
    setSending(false)
    const who = `${firstName.trim()} ${lastName.trim()}`
    const base = withEmail && !password ? `${who} riceverà un'email per scegliere la password.` : `${who} aggiunto.`
    onDone(
      result.participantCode,
      inClass ? base : `${who} aggiunto, ma non è entrato nella classe: aggiungilo dalla pagina della classe.`,
    )
  }

  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-nst-tit">Nuovo studente</h2>
      <div className="f-due2">
        <label>
          Nome
          <input
            ref={refs.firstName}
            value={firstName}
            maxLength={NAME_MAX}
            autoComplete="off"
            autoFocus
            aria-invalid={Boolean(errors.firstName)}
            onChange={(e) => setFirstName(e.target.value)}
          />
        </label>
        <label>
          Cognome
          <input
            ref={refs.lastName}
            value={lastName}
            maxLength={NAME_MAX}
            autoComplete="off"
            aria-invalid={Boolean(errors.lastName)}
            onChange={(e) => setLastName(e.target.value)}
          />
        </label>
      </div>
      <div className="f-due2">
        <label>
          Codice
          <input
            ref={refs.participantCode}
            value={code}
            maxLength={32}
            autoComplete="off"
            spellCheck={false}
            placeholder="P-0042"
            aria-invalid={Boolean(errors.participantCode)}
            onChange={(e) => setCode(e.target.value)}
          />
        </label>
        <label>
          Classe (facoltativa)
          <select value={classId} onChange={(e) => setClassId(e.target.value)}>
            <option value="">Nessuna</option>
            {classes.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </label>
      </div>
      <label>
        Email (facoltativa)
        <input
          ref={refs.email}
          type="email"
          value={email}
          autoComplete="off"
          aria-invalid={Boolean(errors.email)}
          onChange={(e) => setEmail(e.target.value)}
        />
      </label>
      {withEmail ? (
        <label>
          Password iniziale (facoltativa)
          <input
            ref={refs.password}
            value={password}
            autoComplete="new-password"
            spellCheck={false}
            aria-invalid={Boolean(errors.password)}
            onChange={(e) => setPassword(e.target.value)}
          />
          <small>Senza password riceve un&apos;email per sceglierla. Con la password, comunicagliela tu.</small>
        </label>
      ) : (
        <p className="f-aiu">
          Con l&apos;email lo studente può entrare e vedere lezioni e risultati. Senza, puoi comunque avviare le sue sessioni.
        </p>
      )}
      <p className="f-err" role="alert">
        {errors.firstName ?? errors.lastName ?? errors.participantCode ?? errors.email ?? errors.password ?? failure}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Aggiunta…' : 'Aggiungi studente'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
    </form>
  )
}
