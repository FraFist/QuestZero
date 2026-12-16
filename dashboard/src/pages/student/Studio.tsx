// Area di studio dello studente (RF-24, RF-25): le lezioni da fare prima del visore,
// l'approfondimento e il ripasso degli errori dell'ultima simulazione.
// La prova pratica resta nel visore, in presenza: qui ci si prepara e si ripassa.
import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { supabase } from '../../lib/supabase'
import { loadMaterials, loadProgress } from '../../lib/studyData'
import {
  PHASE_LABELS,
  lessonsForReview,
  summarizeStudy,
  type LessonPhase,
  type ProgressRow,
  type ReviewItem,
  type StudyMaterial,
} from '../../lib/study'
import { formatDateTime } from '../../lib/format'
import { loadClasses } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'

interface Data {
  materials: StudyMaterial[]
  progress: ProgressRow[]
  review: { scenarioId: string; at: string; items: ReviewItem[] } | null
  /** Classi dello studente (RF-31): il materiale si mostra classe per classe. */
  classes: ClassItem[]
  error: boolean
}

export function Studio() {
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [data, setData] = useState<Data | null>(null)

  useEffect(() => {
    let current = true
    void (async () => {
      const [m, p, last, cl] = await Promise.all([
        loadMaterials(),
        loadProgress([userId]),
        supabase
          .from('attempt_overview')
          .select('attempt_id, scenario_id, ended_at')
          .not('ended_at', 'is', null)
          .order('ended_at', { ascending: false })
          .limit(1)
          .maybeSingle(),
        loadClasses(),
      ])
      let review: Data['review'] = null
      const material = last.data && m.materials.find((x) => x.scenarioId === last.data!.scenario_id)
      if (last.data && material) {
        const errs = await supabase.from('attempt_errors').select('kind, code, label').eq('attempt_id', last.data.attempt_id)
        review = {
          scenarioId: material.scenarioId,
          at: last.data.ended_at ?? '',
          items: lessonsForReview(material, errs.data ?? []),
        }
      }
      if (current) {
        setData({ materials: m.materials, progress: p.rows, review, classes: cl.classes, error: m.error || p.error })
      }
    })()
    return () => {
      current = false
    }
  }, [userId])

  if (!data) return <p className="muted">Caricamento…</p>

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Studia</h1>
          <p>Preparati prima della simulazione nel visore e ripassa dopo. Ogni lezione richiede pochi minuti.</p>
        </div>
      </div>

      {data.error && (
        <div className="avviso avviso-errore" role="alert">
          Materiale non caricato: controlla la connessione e ricarica la pagina.
        </div>
      )}

      {data.review && data.review.items.length > 0 && (
        <section className="carta ripasso" aria-labelledby="titolo-ripasso">
          <h2 id="titolo-ripasso">Da ripassare dopo la tua ultima simulazione</h2>
          <p className="muted">
            Simulazione del {formatDateTime(data.review.at)}. Queste lezioni spiegano gli errori che hai commesso.
          </p>
          <ul className="elenco-lezioni">
            {data.review.items.map((r) => (
              <li key={r.lesson.id}>
                <Link className="lezione-riga" to={`/studio/${data.review!.scenarioId}/${r.lesson.id}`}>
                  <span className="lezione-titolo">{r.lesson.title}</span>
                  <span className="muted">Errori collegati: {r.reasons.join(', ')}</span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}

      {data.materials.length === 0 && !data.error ? (
        <section className="carta vuoto">
          <h2>Nessun materiale di studio</h2>
          <p>Il materiale per prepararti compare qui quando viene pubblicato.</p>
        </section>
      ) : data.classes.length > 0 ? (
        // Studente iscritto a classi: il materiale di ogni classe, con il nome della classe.
        data.classes.map((c) => {
          const m = data.materials.find((x) => x.scenarioId === c.scenario_id)
          return m ? <Materiale key={c.id} material={m} progress={data.progress} className={c.name} /> : null
        })
      ) : (
        data.materials.map((m) => <Materiale key={m.scenarioId} material={m} progress={data.progress} />)
      )}
    </>
  )
}

function Materiale({
  material,
  progress,
  className,
}: {
  material: StudyMaterial
  progress: ProgressRow[]
  className?: string
}) {
  const s = summarizeStudy(material, progress)
  const done = new Map(progress.filter((r) => r.scenario_id === material.scenarioId).map((r) => [r.lesson_id, r]))
  const phases: LessonPhase[] = ['prima', 'approfondimento']
  const pct = Math.round((s.completed / s.lessons) * 100)

  return (
    <section className="sezione" aria-labelledby={`materiale-${material.scenarioId}`}>
      <div className="materiale-testa">
        <div>
          {className && <p className="sopratitolo-classe">Classe {className}</p>}
          <h2 id={`materiale-${material.scenarioId}`}>{material.title}</h2>
          <p className="muted">
            {s.completed} di {s.lessons} lezioni completate
            {s.missingBefore === 0 ? ': sei pronto per il visore.' : `, ${s.missingBefore} da fare prima del visore.`}
          </p>
        </div>
        {s.next && (
          <Link className="btn btn-primario" to={`/studio/${material.scenarioId}/${s.next.id}`}>
            {s.completed === 0 ? 'Inizia' : 'Continua'}
          </Link>
        )}
      </div>
      <div
        className="barra-avanzamento"
        role="progressbar"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={pct}
        aria-label="Lezioni completate"
      >
        <span style={{ width: `${pct}%` }} />
      </div>

      {phases.map((phase) => {
        const lessons = material.lessons.filter((l) => l.phase === phase)
        if (lessons.length === 0) return null
        return (
          <div key={phase} className="gruppo-lezioni">
            <h3>{PHASE_LABELS[phase]}</h3>
            <ul className="elenco-lezioni">
              {lessons.map((l) => {
                const r = done.get(l.id)
                return (
                  <li key={l.id}>
                    <Link className="lezione-riga" to={`/studio/${material.scenarioId}/${l.id}`}>
                      <span className="lezione-titolo">{l.title}</span>
                      <span className="muted">
                        {l.minutes ? `${l.minutes} min` : ''}
                        {l.minutes && l.questions.length ? ' · ' : ''}
                        {l.questions.length ? `${l.questions.length} domande` : ''}
                      </span>
                      {r ? (
                        <span className="esito esito-superato">
                          Fatta{r.total_questions ? `, ${r.correct_answers}/${r.total_questions}` : ''}
                        </span>
                      ) : (
                        <span className="esito esito-neutro">Da fare</span>
                      )}
                    </Link>
                  </li>
                )
              })}
            </ul>
          </div>
        )
      })}
    </section>
  )
}
