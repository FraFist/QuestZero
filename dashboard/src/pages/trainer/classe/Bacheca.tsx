// Bacheca della classe (RF-31): a sinistra le sessioni aperte e cosa fare adesso, a destra
// le ultime attività (iscrizioni, sessioni, simulazioni finite). Con un corso (RF-32) anche gli
// incontri in aula (RF-34) e gli argomenti deboli del quiz d'ingresso (RF-33).
import { Link } from 'react-router'
import { useClasse } from './contesto'
import { setArchived } from '../../../lib/classesData'
import { classOverview } from '../../../lib/classes'
import { summarizeStudy } from '../../../lib/study'
import { outcomeOf } from '../../../lib/results'
import { trainerFeed } from '../../../lib/bacheca'
import { statusLabel } from '../../../lib/sessions'
import { formatDateTime } from '../../../lib/format'
import { ElencoAttivita } from '../../../components/ElencoAttivita'
import { Incontri } from '../../../components/Incontri'
import { weakTopics } from '../../../lib/courses'

export function Bacheca() {
  const { data, canEdit, reload } = useClasse()
  const { cls } = data
  const open = data.sessions.filter((s) => s.status !== 'closed')
  const o = classOverview(
    data.members.map((m) => m.id),
    data.material ? (id) => summarizeStudy(data.material!, data.progress.filter((p) => p.participant_id === id)).missingBefore : null,
    data.attempts.map((a) => ({ participantId: a.participant_id, outcome: outcomeOf(a) })),
  )
  const feed = trainerFeed({
    members: data.members.map((m) => ({ participantId: m.id, code: m.code, addedAt: m.addedAt })),
    sessions: data.sessions,
    attempts: data.attempts,
  })
  const notReady = o.ready === null ? 0 : o.students - o.ready
  const notTried = o.students - o.tried
  const notPassed = o.tried - o.passed
  const course = data.course
  const quizDone = data.entryQuiz.length
  const weak = course && course.entryQuiz.length > 0 ? weakTopics(course, data.entryQuiz, data.material).slice(0, 3) : []

  async function toggleArchive() {
    if (await setArchived(cls.id, !cls.archived_at)) reload()
  }

  return (
    <div className="bacheca">
      <aside className="bacheca-lato">
        <section className="carta bacheca-box">
          <h2>Sessioni aperte</h2>
          {open.length === 0 ? (
            <p className="muted">
              {canEdit && !cls.archived_at ? 'Nessuna. Con Nuova sessione ricevi il codice per il visore.' : 'Nessuna in questo momento.'}
            </p>
          ) : (
            <ul className="bacheca-sessioni">
              {open.map((s) => (
                <li key={s.id}>
                  <Link className="bacheca-sessione" to={`/sessioni/${s.id}`}>
                    <span className="codice">{s.participantCode}</span>
                    <span className={`esito ${s.status === 'active' ? 'esito-attivo' : 'esito-neutro'}`}>{statusLabel(s.status)}</span>
                    <span className="muted">{formatDateTime(s.createdAt)}</span>
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </section>

        {course && (
          <section className="carta bacheca-box">
            <h2>Incontri in aula</h2>
            <Incontri meetings={data.meetings} classId={cls.id} canEdit={canEdit && !cls.archived_at} onChange={reload} />
          </section>
        )}

        {course && course.entryQuiz.length > 0 && o.students > 0 && (
          <section className="carta bacheca-box">
            <h2>Quiz d’ingresso</h2>
            <p className="muted">
              Fatto da {quizDone} di {o.students}. Serve a capire cosa sanno già, non è un voto.
            </p>
            {weak.length > 0 ? (
              <>
                <p className="bacheca-nota">Da insistere in aula:</p>
                <ul className="argomenti-deboli">
                  {weak.map((w) => (
                    <li key={w.lessonId}>
                      <span>{w.title}</span>
                      <span className="muted">
                        {w.wrong} {w.wrong === 1 ? 'errore' : 'errori'} su {w.total}
                      </span>
                    </li>
                  ))}
                </ul>
              </>
            ) : (
              quizDone > 0 && <p className="bacheca-nota">Nessun argomento debole finora.</p>
            )}
          </section>
        )}

        <section className="carta bacheca-box">
          <h2>Cosa fare adesso</h2>
          <ul className="prossimi-passi">
            {o.students === 0 ? (
              <li>
                Iscrivi gli studenti in{' '}
                <Link className="link" to={`/classi/${cls.id}/persone`}>
                  Persone
                </Link>
                .
              </li>
            ) : (
              <>
                {course && data.meetings.length === 0 && canEdit && <li>Fissa le date degli incontri in aula.</li>}
                {notReady > 0 && (
                  <li>
                    {notReady} {notReady === 1 ? 'studente deve' : 'studenti devono'} finire le{' '}
                    <Link className="link" to={`/classi/${cls.id}/lezioni`}>
                      lezioni
                    </Link>{' '}
                    prima del visore.
                  </li>
                )}
                {notTried > 0 && (
                  <li>
                    {notTried} {notTried === 1 ? 'studente non ha' : 'studenti non hanno'} ancora fatto la simulazione.
                  </li>
                )}
                {notPassed > 0 && (
                  <li>
                    {notPassed} {notPassed === 1 ? 'studente non ha' : 'studenti non hanno'} ancora superato lo scenario.
                  </li>
                )}
                {o.passed === o.students && (
                  <li>
                    Tutti hanno superato lo scenario: scarica i{' '}
                    <Link className="link" to={`/classi/${cls.id}/risultati`}>
                      risultati
                    </Link>{' '}
                    per il fascicolo.
                  </li>
                )}
              </>
            )}
          </ul>
        </section>

        {canEdit && (
          <button className="link-pulsante" type="button" onClick={() => void toggleArchive()}>
            {cls.archived_at ? 'Riattiva la classe' : 'Archivia la classe (corso finito)'}
          </button>
        )}
      </aside>

      <section className="bacheca-centro" aria-labelledby="titolo-attivita">
        <h2 id="titolo-attivita">Attività</h2>
        <ElencoAttivita items={feed} empty="Ancora niente: le iscrizioni, le sessioni e le simulazioni compariranno qui." />
      </section>
    </div>
  )
}
