// Risultati della classe dello studente (docs/da-fare-studente.md, punto 3; RF-21, RF-25, RF-26):
// "Prove nel visore" in una tabella, dalla più recente; un clic sulla riga apre il pop-up con i
// numeri della prova accanto a quelli della precedente e gli errori con la lezione che li spiega.
// Sotto, i traguardi calcolati dai dati che ci sono già. La RLS restituisce solo i tentativi dello
// studente. Punti e livello non entrano mai nell'esito (RF-8); niente classifiche.
import { useState } from 'react'
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { lessonLink } from '../../lib/navigation'
import { formatDuration } from '../../lib/format'
import { whenAt } from '../../lib/quando'
import { erroriProva, esitoProva, guidaFatta, passiDaRipassare, provaPrecedente, titoloProva, traguardi } from '../../lib/classeStudente'
import { daSolo } from '../../lib/guida'
import type { AttemptOverview } from '../../lib/results'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'

const tempo = (a: AttemptOverview) => (a.completion_time_ms != null ? formatDuration(a.completion_time_ms) : '—')
const maiuscola = (s: string) => s.charAt(0).toUpperCase() + s.slice(1)

export function CorsoRisultati() {
  const { attempts, errors, helps, material, progress, quiz, model, course, base } = useCorso()
  const [now] = useState(() => new Date())
  const [aperta, setAperta] = useState<number | null>(null)
  const back = `${base}/risultati`
  const finished = daSolo(attempts).filter((a) => a.ended_at)
  const record = Math.max(0, ...finished.map((a) => a.points_total ?? 0))
  const tr = traguardi({
    material,
    progress,
    quiz,
    hasQuiz: Boolean(model && model.entryQuiz.length > 0),
    attempts,
    errors,
  })

  const v = aperta !== null ? attempts[aperta] : null
  const w = v ? provaPrecedente(attempts, v) : null
  // Cosa ripassare: gli errori della prova o, con la guida, i passi in cui è servito aiuto (RF-50).
  const ve = !v
    ? []
    : v.guided
      ? passiDaRipassare(material, helps.filter((h) => h.attempt_id === v.attempt_id))
      : erroriProva(material, errors.filter((e) => e.attempt_id === v.attempt_id)).map((x) => ({ ...x, detail: '' }))
  const riga = (label: string, f: (a: AttemptOverview) => string | number) =>
    v && (
      <tr>
        <th scope="row">{label}</th>
        <td>{f(v)}</td>
        {w && <td>{f(w)}</td>}
      </tr>
    )

  return (
    <div className="f-rz">
      <h2 className="f-rz-h">Prove nel visore</h2>
      {guidaFatta(attempts) && (
        <p className="f-rz-g">
          <strong>Hai completato la guida.</strong> Ora prova senza: la simulazione risulta da fare finché non finisci una prova senza guida.
        </p>
      )}
      {attempts.length === 0 ? (
        <div className="f-rz-v">
          <p>
            <strong>Nessuna prova ancora.</strong>
          </p>
          <p>Le prove si fanno nel visore durante un incontro, con il formatore. Qui troverai esito, errori e lezioni da ripassare.</p>
        </div>
      ) : (
        <table className="f-rz-t">
          <thead>
            <tr>
              <th scope="col">Prova</th>
              <th scope="col">Esito</th>
              <th scope="col" className="f-rz-pc">
                Tempo
              </th>
              <th scope="col">Errori</th>
              <th scope="col" className="f-rz-pc">
                Punti
              </th>
            </tr>
          </thead>
          <tbody>
            {attempts.map((a, i) => {
              const e = esitoProva(a)
              return (
                <tr key={a.attempt_id ?? i}>
                  <td>
                    <button type="button" aria-haspopup="dialog" onClick={() => setAperta(i)}>
                      <strong>{titoloProva(attempts, a)}</strong>
                      <span>{maiuscola(whenAt(a.started_at ?? '', now))}</span>
                    </button>
                  </td>
                  <td>
                    <span className={e.ok ? 'f-rz-e' : 'f-rz-e f-rz-no'}>{a.guided ? e.text.replace('Con la guida, ', '').replace(/^./, (c) => c.toUpperCase()) : e.text}</span>
                  </td>
                  <td className="f-rz-pc">{tempo(a)}</td>
                  <td>{a.guided ? '—' : (a.errors_total ?? '—')}</td>
                  <td className="f-rz-pc">
                    {a.guided ? '—' : (a.points_total ?? '—')}
                    {finished.length > 1 && !a.guided && a.ended_at && a.points_total === record && record > 0 && <small>il tuo record</small>}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      )}

      <h2 className="f-rz-h f-rz-h2">Traguardi</h2>
      <ul className="f-rz-tr">
        {tr.map((t) => (
          <li key={t.id} className={t.at ? 'f-si' : undefined}>
            <FIcona name={t.icon} />
            <div>
              <strong>{t.title}</strong>
              <p>{t.text}</p>
            </div>
            <span>{t.at ? maiuscola(whenAt(t.at, now)) : 'Da ottenere'}</span>
          </li>
        ))}
      </ul>

      <Finestra open={v !== null} onClose={() => setAperta(null)} className="f-fin f-pv" labelledBy="f-pv-tit">
        {v && aperta !== null && (
          <>
            <div className="f-fc">
              <div>
                <h2 id="f-pv-tit">
                  {v.guided ? esitoProva(v).text : `${titoloProva(attempts, v)}: ${esitoProva(v).text.toLowerCase()}`}
                </h2>
                <p className="f-gr">
                  {v.scenario_name ?? 'Scenario'}, {whenAt(v.started_at ?? '', now)}
                </p>
              </div>
              <button className="f-chi" type="button" aria-label="Chiudi" title="Chiudi" onClick={() => setAperta(null)}>
                <FIcona name="chiudi" />
              </button>
            </div>
            <table className={w ? 'f-rz-c' : 'f-rz-c f-rz-1'}>
              <thead className={w ? undefined : 'f-nv'}>
                <tr>
                  <td />
                  <th scope="col">Questa prova</th>
                  {w && <th scope="col">{titoloProva(attempts, w)}</th>}
                </tr>
              </thead>
              <tbody>
                {riga('Tempo', tempo)}
                {riga(v.guided ? 'Passi fatti' : 'Obiettivi raggiunti', (a) => (a.objectives_total ? `${a.objectives_completed ?? 0} su ${a.objectives_total}` : '—'))}
                {v.guided ? (
                  riga('Aiuti ricevuti', (a) => a.helps_total)
                ) : (
                  <>
                    {riga('Errori', (a) => a.errors_total ?? '—')}
                    {riga('Punti', (a) => a.points_total ?? '—')}
                    {riga('Livello', (a) => a.level ?? '—')}
                  </>
                )}
              </tbody>
            </table>
            {ve.length > 0 ? (
              <>
                <h3 className="f-rz-dr">Da ripassare</h3>
                <ul className="f-rz-l">
                  {ve.map((x) => {
                    const body = (
                      <>
                        <span className="f-rz-i" aria-hidden="true">
                          <FIcona name="lezione" />
                        </span>
                        <span>
                          <strong>{x.text}</strong>
                          {x.detail && <span className="f-rz-n">{x.detail}</span>}
                          {(x.lesson || !v.guided) && <span className="f-rz-n">{x.lesson ? x.lesson.title : 'Nessuna lezione collegata'}</span>}
                        </span>
                        <span className="f-rz-m">{x.lesson?.minutes ? `${x.lesson.minutes} min` : ''}</span>
                      </>
                    )
                    return (
                      <li key={x.key}>
                        {x.lesson ? (
                          <Link to={lessonLink(course.scenarioId, x.lesson.id, back, course.courseId)}>{body}</Link>
                        ) : (
                          <div>{body}</div>
                        )}
                      </li>
                    )
                  })}
                </ul>
              </>
            ) : (v.guided ? v.helps_total : (v.errors_total ?? 0)) > 0 ? (
              <p className="f-errp">{v.guided ? 'Aiuti' : 'Errori'} della prova non caricati: controlla la connessione e ricarica la pagina.</p>
            ) : v.ended_at ? (
              <p className="f-rz-ok">{v.guided ? 'La guida è bastata: nessun altro aiuto.' : 'Nessun errore in questa prova: non c’è niente da ripassare.'}</p>
            ) : null}
          </>
        )}
      </Finestra>
    </div>
  )
}
