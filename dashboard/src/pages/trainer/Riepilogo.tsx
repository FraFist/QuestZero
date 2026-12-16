// Riepilogo per l'azienda (RF-29, RF-30): i risultati di un gruppo in un periodo, da scaricare
// in CSV (Excel, gestionali) o in PDF per il fascicolo del corso. Il formatore vede i propri
// studenti, l'amministratore tutti (RLS, RF-22). Solo codici studente (RNF-19).
import { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadScenarioNames } from '../../lib/sessions'
import { loadMaterials, loadProgress } from '../../lib/studyData'
import { attemptsCsv, downloadText } from '../../lib/csv'
import { buildGroupSummary, dayRange } from '../../lib/riepilogo'
import { formatDate } from '../../lib/format'
import { loadClasses } from '../../lib/classesData'
import { useEnte } from '../../lib/ente-context'
import { trainerInScope } from '../../lib/ente'
import type { ClassItem } from '../../lib/classes'
import type { AttemptError, AttemptOverview } from '../../lib/results'
import type { ProgressRow, StudyMaterial } from '../../lib/study'

/** "2026-12-16" di oggi e di 30 giorni fa, nel fuso del browser. */
function isoDay(d: Date): string {
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10)
}

interface Data {
  attempts: AttemptOverview[]
  errors: AttemptError[]
  materials: StudyMaterial[]
  progress: ProgressRow[]
  error: boolean
}

/** Classe fissa: il riepilogo dentro la pagina della classe, senza scelta di classe e scenario. */
export interface FixedClass {
  id: string
  name: string
  scenario_id: string
  created_at: string
}

export function Riepilogo({ fixedClass }: { fixedClass?: FixedClass } = {}) {
  const auth = useAuth()
  const author =
    auth.status === 'signed_in' ? (auth.profile.display_name ?? (auth.profile.role === 'admin' ? 'Amministratore' : 'Formatore')) : ''
  // Nella classe si parte dalla sua creazione: prima non può avere tentativi.
  const [from, setFrom] = useState(() =>
    isoDay(fixedClass ? new Date(fixedClass.created_at) : new Date(Date.now() - 30 * 86400000)),
  )
  const [to, setTo] = useState(() => isoDay(new Date()))
  const [scenarioSel, setScenarioId] = useState('')
  // Classe (RF-31): se scelta, il riepilogo è il fascicolo di quella classe.
  const [params, setParams] = useSearchParams()
  const classId = fixedClass?.id ?? params.get('classe') ?? ''
  const [classes, setClasses] = useState<ClassItem[]>([])
  const cls = fixedClass ?? classes.find((c) => c.id === classId)
  const scenarioId = cls ? cls.scenario_id : scenarioSel
  const [names, setNames] = useState<Map<string, string>>(new Map())
  const [data, setData] = useState<Data | null>(null)
  const [pdfBusy, setPdfBusy] = useState(false)
  const [pdfError, setPdfError] = useState(false)
  // Amministratore: solo le classi e i tentativi dell'ente scelto in alto (RF-36).
  const ente = useEnte()
  const { enabled: scoped, selected: orgSel, trainerOrgs } = ente
  const classOptions = classes.filter((c) => ente.inScope(c.trainer_id))

  useEffect(() => {
    if (!fixedClass) void loadClasses().then((c) => setClasses(c.classes))
  }, [fixedClass])

  useEffect(() => {
    void loadScenarioNames().then((n) => {
      setNames(n)
      setScenarioId((s) => s || ([...n.keys()][0] ?? ''))
    })
  }, [])

  useEffect(() => {
    if (!scenarioId || !from || !to || from > to) return
    let current = true
    const { fromIso, toIso } = dayRange(from, to)
    void (async () => {
      let query = supabase
        .from('attempt_overview')
        .select('*')
        .eq('scenario_id', scenarioId)
        .gte('started_at', fromIso)
        .lt('started_at', toIso)
      if (classId) query = query.eq('class_id', classId)
      const attempts = await query.order('started_at').limit(5000)
      const list = (attempts.data ?? []).filter((a) => !scoped || trainerInScope(a.trainer_id, orgSel, trainerOrgs))
      const ids = list.map((a) => a.attempt_id)
      const pids = [...new Set(list.map((a) => a.participant_id).filter((x): x is string => Boolean(x)))]
      const [errors, m, p] = await Promise.all([
        ids.length ? supabase.from('attempt_errors').select('*').in('attempt_id', ids) : Promise.resolve({ data: [], error: null }),
        loadMaterials(),
        loadProgress(pids),
      ])
      if (!current) return
      setData({
        attempts: list,
        errors: errors.data ?? [],
        materials: m.materials,
        progress: p.rows,
        error: Boolean(attempts.error || errors.error),
      })
    })()
    return () => {
      current = false
    }
  }, [scenarioId, from, to, classId, scoped, orgSel, trainerOrgs])

  const material = data?.materials.find((m) => m.scenarioId === scenarioId) ?? null
  const summary = useMemo(
    () => (data ? buildGroupSummary(data.attempts, data.errors, material, data.progress) : null),
    [data, material],
  )
  const scenarioName = names.get(scenarioId) ?? scenarioId

  function csv() {
    if (!data) return
    downloadText(`tentativi-${cls ? 'classe' : scenarioId}-${from}-${to}.csv`, attemptsCsv(data.attempts, data.materials, data.progress))
  }

  async function pdf() {
    if (!summary) return
    setPdfBusy(true)
    setPdfError(false)
    try {
      const { downloadGroupPdf } = await import('../../lib/riepilogoPdf')
      await downloadGroupPdf(summary, {
        scenarioName,
        className: cls?.name,
        from,
        to,
        author,
        generatedAt: new Date().toISOString(),
      })
    } catch {
      setPdfError(true)
    } finally {
      setPdfBusy(false)
    }
  }

  const empty = !summary || summary.attempts === 0

  return (
    <>
      <div className={fixedClass ? 'sezione-testa' : 'pagina-testa'}>
        <div>
          {fixedClass ? (
            <h2>Risultati della classe</h2>
          ) : (
            <h1>{cls ? `Riepilogo: ${cls.name}` : "Riepilogo per l'azienda"}</h1>
          )}
          <p className={fixedClass ? 'muted' : undefined}>
            I risultati di un gruppo in un periodo, da allegare al fascicolo del corso o da caricare in un gestionale.
          </p>
        </div>
        <div className="azioni-pagina">
          <button className="btn btn-secondario" type="button" onClick={csv} disabled={empty}>
            Scarica CSV (Excel)
          </button>
          <button className="btn btn-primario" type="button" onClick={() => void pdf()} disabled={empty || pdfBusy}>
            {pdfBusy ? 'Preparazione…' : 'Scarica riepilogo PDF'}
          </button>
          {pdfError && (
            <span className="errore-campo" role="alert">
              PDF non creato: riprova.
            </span>
          )}
        </div>
      </div>

      <form className={`carta filtri-riepilogo${classOptions.length ? ' con-classe' : ''}${fixedClass ? ' solo-date' : ''}`} onSubmit={(e) => e.preventDefault()}>
        {!fixedClass && classOptions.length > 0 && (
          <div className="campo">
            <label htmlFor="riepilogo-classe">Classe</label>
            <select
              id="riepilogo-classe"
              className="select"
              value={classId}
              onChange={(e) => setParams(e.target.value ? { classe: e.target.value } : {}, { replace: true })}
            >
              <option value="">Tutte (per scenario)</option>
              {classOptions.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                  {c.archived_at ? ' (archiviata)' : ''}
                </option>
              ))}
            </select>
          </div>
        )}
        {!fixedClass && (
        <div className="campo">
          <label htmlFor="riepilogo-scenario">Scenario</label>
          <select
            id="riepilogo-scenario"
            className="select"
            value={scenarioId}
            disabled={Boolean(cls)}
            onChange={(e) => setScenarioId(e.target.value)}
          >
            {[...names.entries()].map(([id, name]) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </select>
        </div>
        )}
        <div className="campo">
          <label htmlFor="riepilogo-dal">Dal</label>
          <input id="riepilogo-dal" className="input" type="date" value={from} max={to} onChange={(e) => setFrom(e.target.value)} />
        </div>
        <div className="campo">
          <label htmlFor="riepilogo-al">Al</label>
          <input id="riepilogo-al" className="input" type="date" value={to} min={from} onChange={(e) => setTo(e.target.value)} />
        </div>
      </form>

      {data?.error && (
        <div className="avviso avviso-errore" role="alert">
          Dati non caricati del tutto: controlla la connessione e ricarica la pagina.
        </div>
      )}

      {!summary ? (
        <p className="muted">Caricamento…</p>
      ) : summary.attempts === 0 ? (
        <section className="carta vuoto">
          <h2>Nessun tentativo nel periodo</h2>
          <p>{fixedClass ? 'Cambia le date, oppure crea una sessione per la classe.' : 'Cambia le date o lo scenario.'}</p>
        </section>
      ) : (
        <>
          <dl className="cifre-riepilogo">
            <div>
              <dt>Studenti</dt>
              <dd className="num">{summary.students}</dd>
            </div>
            <div>
              <dt>Hanno superato lo scenario</dt>
              <dd className="num">
                {summary.studentsPassed}
                <span className="misura-totale"> di {summary.students}</span>
              </dd>
            </div>
            <div>
              <dt>Tentativi</dt>
              <dd className="num">{summary.attempts}</dd>
            </div>
            <div>
              <dt>Interrotti</dt>
              <dd className="num">{summary.attemptsAborted}</dd>
            </div>
          </dl>

          <section className="sezione">
            <h2>Studenti</h2>
            <div className="tabella-contenitore">
              <table className="tabella">
                <thead>
                  <tr>
                    <th scope="col">Codice</th>
                    <th scope="col" className="num">Tentativi</th>
                    <th scope="col">Ultimo esito</th>
                    <th scope="col">Ultimo tentativo</th>
                    <th scope="col" className="num">Tempo migliore</th>
                    <th scope="col" className="num">Errori</th>
                    <th scope="col">Studio</th>
                  </tr>
                </thead>
                <tbody>
                  {summary.rows.map((r) => (
                    <tr key={r.participantId}>
                      <td>
                        <Link className="codice link-codice" to={`/studenti/${r.participantId}`}>
                          {r.code}
                        </Link>
                      </td>
                      <td className="num">{r.attempts}</td>
                      <td>{r.lastOutcome}</td>
                      <td className="muted">{formatDate(r.lastDate)}</td>
                      <td className="num">{r.bestTime}</td>
                      <td className="num">{r.errors}</td>
                      <td className="muted">{r.study}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="sezione">
            <h2>Errori più frequenti nel gruppo</h2>
            {summary.topErrors.length === 0 ? (
              <p className="muted">Nessun errore nel periodo.</p>
            ) : (
              <div className="tabella-contenitore">
                <table className="tabella">
                  <thead>
                    <tr>
                      <th scope="col">Errore</th>
                      <th scope="col">Tipo</th>
                      <th scope="col" className="num">Volte</th>
                      <th scope="col" className="num">Studenti</th>
                    </tr>
                  </thead>
                  <tbody>
                    {summary.topErrors.map((e) => (
                      <tr key={`${e.kind}-${e.label}`}>
                        <td>{e.label}</td>
                        <td className="muted">{e.kind === 'zona' ? 'Zona di pericolo' : 'Errore'}</td>
                        <td className="num">{e.occurrences}</td>
                        <td className="num">{e.students}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      )}
    </>
  )
}
