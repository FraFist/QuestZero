// Report del formatore in una pagina sola (punto 18 di docs/da-fare.md; RF-18, RF-29, RF-30),
// sul modello di anteprime/definitive/report.html: filtri per classe e periodo, una frase di
// riassunto, le classi (o gli studenti di una classe) e gli errori più frequenti. "Scarica Excel"
// (un CSV, che Excel apre) e "Scarica PDF" seguono i filtri. La RLS restituisce solo le prove dei
// propri studenti (RF-22); "Tutti i formatori" usa frequent_errors, che dà solo conteggi.
// Niente avanzamento nelle lezioni (punto 8).
import { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { tutteLeRighe } from '../../lib/righe'
import { loadErrori } from '../../lib/studentData'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { loadScenarioNames } from '../../lib/sessions'
import type { AttemptError, AttemptOverview } from '../../lib/results'
import { attemptsCsv, downloadText } from '../../lib/csv'
import { buildGroupSummary } from '../../lib/riepilogo'
import { toBars, type Bar } from '../../lib/frequent'
import {
  buildReport,
  frasePeriodo,
  fraseRiassunto,
  giorniDel,
  istantiDel,
  PERIODI,
  type Periodo,
} from '../../lib/reportFormatore'
import { ESITI_STUDENTE } from '../../lib/elencoStudenti'
import { esitoTesto } from '../../lib/elencoSessioni'
import { dayKey, longDate } from '../../lib/quando'
import { plural } from '../../lib/cerca'
import { etichetta, nomeCompleto, type Persona } from '../../lib/nomi'
import { loadPersone } from '../../lib/nomiData'
import { classLook, lookOf } from '../../lib/tinte'
import { Copertina } from '../../components/formatore/Disegni'

const PAGE = 12

interface Dati {
  attempts: AttemptOverview[]
  errors: AttemptError[]
  error: boolean
}

export function Report() {
  const auth = useAuth()
  const author = auth.status === 'signed_in' ? (auth.profile.display_name?.trim() || 'Formatore') : ''
  const [today] = useState(() => dayKey(new Date()))
  const [params, setParams] = useSearchParams()
  const classId = params.get('classe') ?? ''
  const [periodo, setPeriodo] = useState<Periodo>('30')
  const [d1, setD1] = useState(() => `${today.slice(0, 8)}01`)
  const [d2, setD2] = useState(today)
  const [classes, setClasses] = useState<ClassItem[] | null>(null)
  const lookFor = (id: string) => {
    const c = classes?.find((x) => x.id === id)
    return c ? lookOf(c) : classLook(id)
  }
  const [people, setPeople] = useState<Map<string, Persona>>(new Map())
  const [scenarios, setScenarios] = useState<Map<string, string>>(new Map())
  const [scenarioSel, setScenarioSel] = useState('')
  const [dati, setDati] = useState<Dati | null>(null)
  const [tutti, setTutti] = useState(false)
  const [frequenti, setFrequenti] = useState<Bar[] | null>(null)
  const [max, setMax] = useState(PAGE)
  const [pdfBusy, setPdfBusy] = useState(false)
  const [pdfError, setPdfError] = useState(false)

  const giorni = giorniDel(periodo, today, d1, d2)
  const range = 'error' in giorni ? null : giorni
  const scenarioId = scenarioSel || ([...scenarios.keys()][0] ?? '')

  useEffect(() => {
    let current = true
    void Promise.all([
      loadClasses(),
      loadPersone(),
      loadScenarioNames(),
    ]).then(([c, p, n]) => {
      if (!current) return
      setClasses([...c.classes].sort((a, b) => a.name.localeCompare(b.name, 'it')))
      setPeople(p)
      setScenarios(n)
    })
    return () => {
      current = false
    }
  }, [])

  const from = range?.from
  const to = range?.to
  useEffect(() => {
    if (!from || !to || !scenarioId) return
    let current = true
    const { fromIso, toIso } = istantiDel(from, to)
    void (async () => {
      const a = await tutteLeRighe((da, fino) =>
        supabase
          .from('attempt_overview')
          .select('*')
          .eq('scenario_id', scenarioId)
          .gte('started_at', fromIso)
          .lt('started_at', toIso)
          .not('ended_at', 'is', null)
          .order('started_at')
          .order('attempt_id')
          .range(da, fino),
      )
      const e = await loadErrori(a.data.map((x) => x.attempt_id))
      if (!current) return
      setDati({ attempts: a.data, errors: e.data, error: a.error || e.error })
    })()
    return () => {
      current = false
    }
  }, [from, to, scenarioId])

  useEffect(() => {
    if (!tutti || !scenarioId) return
    let current = true
    void supabase.rpc('frequent_errors', { p_scenario_id: scenarioId }).then(({ data }) => {
      if (current) setFrequenti(toBars(data ?? []))
    })
    return () => {
      current = false
    }
  }, [tutti, scenarioId])

  const report = useMemo(
    () =>
      dati && classes
        ? buildReport(
            dati.attempts,
            dati.errors,
            classes.map((c) => ({ id: c.id, name: c.name, memberIds: c.memberIds })),
            classId,
            people,
          )
        : null,
    [dati, classes, classId, people],
  )
  const cls = classes?.find((c) => c.id === classId)
  const periodText = range ? frasePeriodo(range.from, range.to) : ''
  // Con dati a metà niente file: un riepilogo per l'azienda incompleto sembrerebbe giusto.
  const empty = !range || !report || report.attempts.length === 0 || Boolean(dati?.error)

  function chooseClass(id: string) {
    setParams(id ? { classe: id } : {}, { replace: true })
    setMax(PAGE)
  }

  function excel() {
    if (!report || !range) return
    const name = cls ? cls.name.toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') : 'tutte-le-classi'
    downloadText(`prove-${name || 'classe'}-${range.from}-${range.to}.csv`, attemptsCsv(report.attempts, people))
  }

  async function pdf() {
    if (!report || !range || !dati) return
    setPdfBusy(true)
    setPdfError(false)
    try {
      const { downloadGroupPdf } = await import('../../lib/riepilogoPdf')
      await downloadGroupPdf(buildGroupSummary(report.attempts, dati.errors, people), {
        scenarioName: scenarios.get(scenarioId) ?? scenarioId,
        className: cls?.name ?? 'Tutte le classi',
        from: range.from,
        to: range.to,
        periodText,
        author,
        generatedAt: new Date().toISOString(),
        classRows: cls ? undefined : report.classi,
      })
    } catch {
      setPdfError(true)
    } finally {
      setPdfBusy(false)
    }
  }

  const frase = report && range ? fraseRiassunto(report, periodText) : null
  const own = report?.errori ?? []
  const ownMax = Math.max(1, ...own.map((e) => e.occurrences))

  return (
    <div className="f-dentro f-rep">
      <div className="f-capo">
        <h1 className="f-h1">Report</h1>
        <div className="f-az">
          <button className="f-btn f-due" type="button" onClick={excel} disabled={empty}>
            Scarica Excel
          </button>
          <button className="f-btn" type="button" onClick={() => void pdf()} disabled={empty || pdfBusy}>
            {pdfBusy ? 'Preparazione…' : 'Scarica PDF'}
          </button>
        </div>
      </div>
      {pdfError && (
        <p className="f-errp" role="alert">
          PDF non creato: riprova.
        </p>
      )}

      <div className="f-filtri">
        <label>
          Classe
          <select className="f-campo" value={classId} onChange={(e) => chooseClass(e.target.value)}>
            <option value="">Tutte le classi</option>
            {(classes ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
                {c.archived_at ? ' (archiviata)' : ''}
              </option>
            ))}
          </select>
        </label>
        <label>
          Periodo
          <select
            className="f-campo"
            value={periodo}
            onChange={(e) => {
              setPeriodo(e.target.value as Periodo)
              setMax(PAGE)
            }}
          >
            {PERIODI.map((p) => (
              <option key={p.value} value={p.value}>
                {p.label}
              </option>
            ))}
          </select>
        </label>
        {periodo === 'date' && (
          <>
            <label className="f-dt">
              Dal
              <input className="f-campo" type="date" value={d1} max={today} onChange={(e) => setD1(e.target.value)} />
            </label>
            <label className="f-dt">
              Al
              <input className="f-campo" type="date" value={d2} max={today} onChange={(e) => setD2(e.target.value)} />
            </label>
          </>
        )}
        {scenarios.size > 1 && (
          <label>
            Scenario
            <select className="f-campo" value={scenarioId} onChange={(e) => setScenarioSel(e.target.value)}>
              {[...scenarios.entries()].map(([id, name]) => (
                <option key={id} value={id}>
                  {name}
                </option>
              ))}
            </select>
          </label>
        )}
      </div>
      {'error' in giorni && (
        <p className="f-fer" role="alert">
          {giorni.error}
        </p>
      )}
      {dati?.error && <p className="f-errp">Dati non caricati del tutto: controlla la connessione e ricarica la pagina.</p>}

      {!range ? null : !report ? (
        <p className="f-gr" style={{ marginTop: 32 }}>
          Caricamento…
        </p>
      ) : report.attempts.length === 0 ? (
        <div className="f-nul">
          <strong>Nessuna prova in questo periodo</strong>
          <p>Allarga il periodo o cambia classe: il report si riempie con le prove finite nel visore.</p>
        </div>
      ) : (
        <>
          {frase && (
            <p className="f-rias" role="status">
              {frase.start}
              <strong>{frase.provato}</strong> e <strong>{frase.superato}</strong>
              {frase.end}
            </p>
          )}
          <div className="f-duec">
            <section>
              <h2>{cls ? 'Studenti' : 'Classi'}</h2>
              {cls ? (
                <>
                  <table className="f-sr">
                    <thead>
                      <tr>
                        <th scope="col">Studente</th>
                        <th scope="col">Ultima prova</th>
                        <th scope="col" className="f-nu">
                          Prove
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.studenti.slice(0, max).map((s) => (
                        <tr key={s.id}>
                          <td>
                            <Link to={`/studenti/${s.id}`}>{etichetta(s)}</Link>
                            {nomeCompleto(s) && <small>{s.code}</small>}
                          </td>
                          <td>
                            <span className={`f-es f-${s.esito}`}>
                              {s.esito === 'no' ? ESITI_STUDENTE.no : esitoTesto(s.esito, s.errors)}
                            </span>
                            {s.lastAt && <small>{longDate(s.lastAt).replace(/ \d{4}$/, '')}</small>}
                          </td>
                          <td className={s.prove === 1 ? 'f-nu f-un' : 'f-nu'}>{s.prove}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                  {report.studenti.length > max && (
                    <button className="f-btn f-due f-piu" type="button" onClick={() => setMax((m) => m + PAGE)}>
                      Mostra altri studenti
                    </button>
                  )}
                </>
              ) : report.classi.length === 0 ? (
                <p className="f-gr" style={{ marginTop: 12 }}>
                  Le prove del periodo sono state fatte fuori dalle classi.
                </p>
              ) : (
                <div className="f-cl">
                  {report.classi.map((r) => (
                    <button type="button" key={r.id} onClick={() => chooseClass(r.id)}>
                      <Copertina aspetto={lookFor(r.id)} />
                      <div>
                        <strong>{r.name}</strong>
                        <small>
                          {r.senzaProve === 0
                            ? 'Hanno provato tutti'
                            : r.senzaProve === 1
                              ? '1 non ha provato'
                              : `${r.senzaProve} non hanno provato`}
                        </small>
                      </div>
                      <div className="f-q">
                        <span>
                          Superato: {r.superato} su {r.iscritti}
                        </span>
                        <span className="f-trk" aria-hidden="true">
                          <i style={{ width: `${(r.superato / Math.max(1, r.iscritti)) * 100}%` }} />
                        </span>
                      </div>
                    </button>
                  ))}
                </div>
              )}
            </section>

            <section className="f-err2">
              <h2>Errori più frequenti</h2>
              <div className="f-seg2" role="group" aria-label="Di chi sono gli errori">
                <button type="button" aria-pressed={!tutti} onClick={() => setTutti(false)}>
                  I tuoi studenti
                </button>
                <button type="button" aria-pressed={tutti} onClick={() => setTutti(true)}>
                  Tutti i formatori
                </button>
              </div>
              {tutti ? (
                <>
                  <p className="f-nt">Tutte le prove dello scenario, da sempre: non segue i filtri. Solo conteggi, nessun nome.</p>
                  {frequenti === null ? (
                    <p className="f-nt">Caricamento…</p>
                  ) : (
                    <ul>
                      {frequenti.slice(0, 10).map((b) => (
                        <li key={b.key}>
                          <p>
                            <span>{b.text}</span>
                            <b>{b.occurrences}</b>
                          </p>
                          <div className="f-bar" style={{ width: `${b.share * 100}%` }} aria-hidden="true" />
                        </li>
                      ))}
                    </ul>
                  )}
                </>
              ) : (
                <>
                  <p className="f-nt">{own.length ? 'Quante volte, nel periodo scelto.' : 'Nessun errore nel periodo scelto.'}</p>
                  <ul>
                    {own.map((e) => (
                      <li key={e.key}>
                        <p>
                          <span>
                            {e.label}
                            <i>{plural(e.students, 'studente', 'studenti')}</i>
                          </span>
                          <b>{e.occurrences}</b>
                        </p>
                        <div className="f-bar" style={{ width: `${(e.occurrences / ownMax) * 100}%` }} aria-hidden="true" />
                      </li>
                    ))}
                  </ul>
                </>
              )}
            </section>
          </div>
        </>
      )}
    </div>
  )
}
