// Sessioni VR del formatore (RF-16, RF-17, punto 10 di docs/da-fare.md). In alto le sessioni
// dal vivo, con il tempo che scorre; sotto le altre, divise per giorno, 20 alla volta, con
// l'esito dell'ultimo tentativo e gli errori. Filtri per classe, esito e ricerca.
// Si aggiorna con Realtime quando cambia una sessione o un tentativo.
import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { supabase } from '../../lib/supabase'
import { SESSION_COLUMNS, loadSituations, participantLabel, participantName, type SessionRow, type SituationOption } from '../../lib/sessions'
import { latestAttempts, type AttemptSummary } from '../../lib/sessionList'
import { ESITI, durata, esitoDi, esitoTesto, isLive, perGiorno, type Esito } from '../../lib/elencoSessioni'
import { clock, dayTitle } from '../../lib/quando'
import { matchesWords } from '../../lib/cerca'
import { situationLook } from '../../lib/tinte'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'

type Row = SessionRow & { last_activity_at: string }

const PASSO = 20
const SENZA = '-'

export function Sessioni() {
  const navigate = useNavigate()
  const [rows, setRows] = useState<Row[] | null>(null)
  const [error, setError] = useState(false)
  const [attempts, setAttempts] = useState<Map<string, AttemptSummary>>(new Map())
  const [situations, setSituations] = useState<Map<string, SituationOption[]>>(new Map())
  const [version, setVersion] = useState(0)
  const [now, setNow] = useState(() => Date.now())
  const [classe, setClasse] = useState('')
  const [esito, setEsito] = useState<Esito | ''>('')
  const [query, setQuery] = useState('')
  const [max, setMax] = useState(PASSO)

  useEffect(() => {
    let current = true
    void supabase
      .from('sessions')
      .select(`${SESSION_COLUMNS}, last_activity_at`)
      .order('created_at', { ascending: false })
      .limit(1000)
      .then(async (s) => {
        const list = (s.data ?? []) as unknown as Row[]
        const ids = list.map((r) => r.id)
        const scenarios = [...new Set(list.map((r) => r.scenario_id))]
        const [a, sit] = await Promise.all([
          ids.length
            ? supabase
                .from('attempt_overview')
                .select('session_id, attempt_number, ended_at, end_reason, outcome, points_total, errors_total, completion_time_ms')
                .in('session_id', ids)
            : Promise.resolve({ data: [], error: null }),
          Promise.all(scenarios.map(async (id) => [id, await loadSituations(id)] as const)),
        ])
        if (!current) return
        setRows(list)
        setError(Boolean(s.error || a.error))
        setAttempts(latestAttempts((a.data ?? []) as AttemptSummary[]))
        setSituations(new Map(sit))
        setNow(Date.now())
      })
    return () => {
      current = false
    }
  }, [version])

  useEffect(() => {
    const reload = () => setVersion((v) => v + 1)
    const channel = supabase
      .channel('sessioni-formatore')
      .on('postgres_changes', { event: '*', schema: 'public', table: 'sessions' }, reload)
      .on('postgres_changes', { event: '*', schema: 'public', table: 'attempts' }, reload)
      .subscribe()
    return () => {
      void supabase.removeChannel(channel)
    }
  }, [])

  const live = useMemo(() => (rows ?? []).filter((r) => isLive(r, now)), [rows, now])
  const past = useMemo(
    () =>
      (rows ?? [])
        .filter((r) => !isLive(r, now))
        .map((r) => {
          const a = attempts.get(r.id)
          return { row: r, createdAt: r.created_at, esito: esitoDi(a), errors: a?.errors_total ?? 0 }
        }),
    [rows, now, attempts],
  )
  const classes = useMemo(() => {
    const m = new Map<string, string>()
    for (const r of rows ?? []) if (r.class_id && r.cls) m.set(r.class_id, r.cls.name)
    return [...m.entries()].sort((a, b) => a[1].localeCompare(b[1], 'it'))
  }, [rows])
  const hasNoClass = (rows ?? []).some((r) => !r.class_id)

  const situationLabel = (r: Row) => {
    if (!r.situation_id) return null
    return situations.get(r.scenario_id)?.find((s) => s.id === r.situation_id)?.label ?? null
  }
  const found = past.filter(
    (p) =>
      (!classe || (classe === SENZA ? !p.row.class_id : p.row.class_id === classe)) &&
      (!esito || p.esito === esito) &&
      matchesWords(`${participantName(p.row)} ${participantLabel(p.row)} ${p.row.cls?.name ?? ''}`, query),
  )
  const shown = found.slice(0, max)
  const filtered = Boolean(classe || esito || query.trim())
  const reset = (fn: () => void) => {
    fn()
    setMax(PASSO)
  }
  const empty = rows !== null && rows.length === 0

  return (
    <div className="f-dentro">
      <div className="f-box">
        <div className="f-capo">
          <h1 className="f-h1">Sessioni</h1>
          {!empty && (
            <Link className="f-btn" to="/sessioni/nuova">
              <FIcona name="piu" />
              Nuova sessione VR
            </Link>
          )}
        </div>

        {error && <p className="f-errp">Sessioni non caricate del tutto: controlla la connessione e ricarica la pagina.</p>}

        {live.map((r) => (
          <DalVivo key={r.id} row={r} situation={situationLabel(r)} />
        ))}

        {rows === null ? (
          <p className="f-gr" style={{ marginTop: 32 }}>
            Caricamento…
          </p>
        ) : empty ? (
          <section className="f-pri">
            <Copertina aspetto={situationLook(null)} />
            <div>
              <h2>Ancora nessuna sessione</h2>
              <p>Scegli chi entra nel visore e lo scenario. Ricevi un codice di 6 cifre e segui la prova da qui.</p>
              <Link className="f-btn" to="/sessioni/nuova">
                Crea la prima sessione
              </Link>
            </div>
          </section>
        ) : past.length > 0 ? (
          <>
            <div className="f-filtri" role="search">
              <label>
                Classe
                <select className="f-campo" value={classe} onChange={(e) => reset(() => setClasse(e.target.value))}>
                  <option value="">Tutte le classi</option>
                  {classes.map(([id, name]) => (
                    <option key={id} value={id}>
                      {name}
                    </option>
                  ))}
                  {hasNoClass && <option value={SENZA}>Senza classe</option>}
                </select>
              </label>
              <label>
                Esito
                <select className="f-campo" value={esito} onChange={(e) => reset(() => setEsito(e.target.value as Esito | ''))}>
                  <option value="">Tutti</option>
                  {ESITI.map((x) => (
                    <option key={x.value} value={x.value}>
                      {x.label}
                    </option>
                  ))}
                </select>
              </label>
              <label className="f-tutta">
                Cerca
                <input
                  className="f-campo"
                  type="search"
                  placeholder="Studente o classe"
                  value={query}
                  onChange={(e) => reset(() => setQuery(e.target.value))}
                />
              </label>
              <span className="f-conta" role="status">
                {found.length === past.length ? `${past.length} ${past.length === 1 ? 'sessione' : 'sessioni'}` : `${found.length} di ${past.length}`}
              </span>
            </div>

            {found.length === 0 ? (
              <p className="f-nes">
                Nessuna sessione con questi filtri.{' '}
                <button
                  type="button"
                  onClick={() =>
                    reset(() => {
                      setClasse('')
                      setEsito('')
                      setQuery('')
                    })
                  }
                >
                  Togli i filtri
                </button>
              </p>
            ) : (
              <table className="f-el" aria-label={filtered ? 'Sessioni trovate' : 'Sessioni passate'}>
                <colgroup>
                  <col style={{ width: 84 }} />
                  <col style={{ width: '30%' }} />
                  <col />
                  <col style={{ width: '23%' }} />
                </colgroup>
                {perGiorno(shown).map((g) => (
                  <tbody key={g.day}>
                    <tr className="f-g">
                      <th colSpan={4} scope="rowgroup">
                        {dayTitle(g.items[0].createdAt, new Date(now))}
                      </th>
                    </tr>
                    {g.items.map((p) => (
                      <tr key={p.row.id} className="f-r" onClick={() => navigate(`/sessioni/${p.row.id}`)}>
                        <td>{clock(p.row.created_at)}</td>
                        <td>
                          <Link to={`/sessioni/${p.row.id}`} onClick={(e) => e.stopPropagation()}>
                            {participantName(p.row)}
                          </Link>
                          {participantName(p.row) !== participantLabel(p.row) && <small>{participantLabel(p.row)}</small>}
                        </td>
                        <td>
                          {p.row.cls?.name ?? 'Senza classe'}
                          {situationLabel(p.row) && <small>{situationLabel(p.row)}</small>}
                        </td>
                        <td>
                          <span className={`f-es f-${p.esito}`}>{esitoTesto(p.esito, p.errors)}</span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                ))}
              </table>
            )}
            {found.length > max && (
              <button className="f-btn f-due f-piu" type="button" onClick={() => setMax((m) => m + PASSO)}>
                Mostra altre sessioni
              </button>
            )}
          </>
        ) : null}
      </div>
    </div>
  )
}

/** Una sessione dal vivo: chi è nel visore, da quanto, e il pulsante per seguirla. */
function DalVivo({ row, situation }: { row: Row; situation: string | null }) {
  const navigate = useNavigate()
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    if (!row.started_at) return
    const t = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(t)
  }, [row.started_at])
  const look = situationLook(row.situation_id)
  const where = [situation, row.cls?.name ?? (row.participant_id ? 'Senza classe' : null)].filter(Boolean).join(', ')
  return (
    <section className="f-ora" aria-label="Sessione aperta" onClick={() => navigate(`/sessioni/${row.id}`)}>
      <Copertina aspetto={look} />
      <div>
        <p className={row.started_at ? 'f-viv' : 'f-viv f-att'}>
          <i aria-hidden="true" />
          <span>{row.started_at ? `In corso da ${durata(now - Date.parse(row.started_at))}` : 'In attesa del visore'}</span>
        </p>
        <h2>{participantName(row)}</h2>
        {where && <p>{where}</p>}
      </div>
      <Link className="f-btn" to={`/sessioni/${row.id}`} onClick={(e) => e.stopPropagation()}>
        {row.started_at ? 'Guarda dal vivo' : 'Apri la sessione'}
      </Link>
    </section>
  )
}
