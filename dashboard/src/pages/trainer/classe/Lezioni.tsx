// Lezioni della classe (RF-24, RF-26): il materiale di studio dello scenario e, per ogni
// lezione, quanti studenti della classe l'hanno già fatta.
import { useClasse } from './contesto'
import { PHASE_LABELS, type LessonPhase } from '../../../lib/study'

export function Lezioni() {
  const { data } = useClasse()
  const { material } = data
  if (!material) {
    return (
      <section className="carta vuoto">
        <h2>Nessun materiale di studio</h2>
        <p>Le lezioni di questo scenario non sono ancora pubblicate.</p>
      </section>
    )
  }
  const members = new Set(data.members.map((m) => m.id))
  const doneBy = (lessonId: string) =>
    data.progress.filter((p) => p.scenario_id === material.scenarioId && p.lesson_id === lessonId && members.has(p.participant_id)).length
  const n = data.members.length
  const phases: LessonPhase[] = ['prima', 'approfondimento']

  return (
    <section className="sezione">
      <div>
        <h2>{material.title}</h2>
        <p className="muted">Gli studenti le trovano nella loro classe, da fare prima del visore e per ripassare dopo.</p>
      </div>
      {phases.map((phase) => {
        const lessons = material.lessons.filter((l) => l.phase === phase)
        if (lessons.length === 0) return null
        return (
          <div key={phase} className="gruppo-lezioni">
            <h3>{PHASE_LABELS[phase]}</h3>
            <ul className="elenco-lezioni">
              {lessons.map((l) => {
                const done = doneBy(l.id)
                return (
                  <li key={l.id}>
                    <div className="lezione-riga">
                      <span className="lezione-titolo">{l.title}</span>
                      <span className="muted">
                        {l.minutes ? `${l.minutes} min` : ''}
                        {l.minutes && l.questions.length ? ' · ' : ''}
                        {l.questions.length ? `${l.questions.length} domande` : ''}
                      </span>
                      <span className={`esito ${n > 0 && done === n ? 'esito-superato' : 'esito-neutro'}`}>
                        {n === 0 ? 'Nessuno studente' : `Fatta da ${done} di ${n}`}
                      </span>
                    </div>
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
