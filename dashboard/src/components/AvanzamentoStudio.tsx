// Avanzamento nello studio di uno studente, per il formatore (RF-26): per ogni materiale
// le lezioni fatte, le risposte giuste e quando. La RLS restituisce solo i propri studenti.
import { useEffect, useState } from 'react'
import { loadMaterials, loadProgress } from '../lib/studyData'
import { PHASE_LABELS, studyLine, summarizeStudy, type ProgressRow, type StudyMaterial } from '../lib/study'
import { formatDateTime } from '../lib/format'

export function AvanzamentoStudio({ participantId }: { participantId: string }) {
  const [data, setData] = useState<{ materials: StudyMaterial[]; rows: ProgressRow[] } | null>(null)

  useEffect(() => {
    let current = true
    void Promise.all([loadMaterials(), loadProgress([participantId])]).then(([m, p]) => {
      if (current) setData({ materials: m.materials, rows: p.rows })
    })
    return () => {
      current = false
    }
  }, [participantId])

  if (!data || data.materials.length === 0) return null

  return (
    <section className="sezione" aria-labelledby="titolo-studio">
      <h2 id="titolo-studio">Studio</h2>
      {data.materials.map((m) => {
        const s = summarizeStudy(m, data.rows)
        const done = new Map(data.rows.filter((r) => r.scenario_id === m.scenarioId).map((r) => [r.lesson_id, r]))
        return (
          <div key={m.scenarioId} className="tabella-contenitore">
            <table className="tabella">
              <caption className="tabella-didascalia">
                {m.title}: {studyLine(s).toLowerCase()}
                {s.missingBefore > 0 && `, ${s.missingBefore} ${s.missingBefore === 1 ? 'lezione' : 'lezioni'} da fare prima del visore`}
              </caption>
              <thead>
                <tr>
                  <th scope="col">Lezione</th>
                  <th scope="col">Fase</th>
                  <th scope="col" className="num">Risposte giuste</th>
                  <th scope="col">Completata il</th>
                </tr>
              </thead>
              <tbody>
                {m.lessons.map((l) => {
                  const r = done.get(l.id)
                  return (
                    <tr key={l.id}>
                      <td>{l.title}</td>
                      <td className="muted">{PHASE_LABELS[l.phase]}</td>
                      <td className="num">{r ? (r.total_questions ? `${r.correct_answers} su ${r.total_questions}` : '—') : ''}</td>
                      <td className={r ? '' : 'muted'}>{r ? formatDateTime(r.completed_at) : 'Da fare'}</td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )
      })}
    </section>
  )
}
