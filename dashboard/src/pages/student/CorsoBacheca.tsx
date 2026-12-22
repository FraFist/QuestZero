// Bacheca della classe dello studente (docs/da-fare-studente.md, punto 3; RF-31, RF-34, RF-42):
// a sinistra i prossimi incontri e il formatore (migrazione 23), a destra gli annunci del formatore, solo da leggere. "Apri la
// lezione" in un annuncio apre la lezione. Uno scenario fuori dalle classi non ha bacheca: si
// vedono subito le lezioni.
import { useState } from 'react'
import { Link } from 'react-router'
import { useCorso } from './corsoContesto'
import { CorsoLezioni } from './CorsoLezioni'
import { lessonLink } from '../../lib/navigation'
import { meetingKindLabel, splitMeetings } from '../../lib/courses'
import { clock } from '../../lib/quando'
import { Annunci, DataTile } from '../../components/formatore/Annunci'
import { Avatar } from '../../components/formatore/Avatar'
import { initials } from '../../lib/format'

const MAX_INCONTRI = 5

export function CorsoBacheca() {
  const { material, base, course, meetings, meetingsError, posts, reload, trainerName } = useCorso()
  const [now] = useState(() => new Date())
  if (!course.classId) return <CorsoLezioni />
  const next = splitMeetings(meetings, now).next
  return (
    <div className="f-bac">
      <section>
        <h2>Prossimi incontri</h2>
        <ul className="f-inc">
          {meetingsError ? (
            <li className="f-errp" role="alert">Incontri non caricati: controlla la connessione e ricarica la pagina.</li>
          ) : next.length === 0 ? (
            <li className="f-gr">Nessun incontro in programma.</li>
          ) : (
            next.slice(0, MAX_INCONTRI).map((m) => (
              <li key={m.id}>
                <DataTile iso={m.starts_at} />
                <div>
                  <strong>{meetingKindLabel(m.kind)}</strong>
                  <p>
                    {clock(m.starts_at)}, {m.place}
                  </p>
                  {m.note && <p className="f-nota">{m.note}</p>}
                </div>
              </li>
            ))
          )}
        </ul>
        {next.length > 0 && (
          <Link className="f-txt" to="/calendario">
            {next.length > MAX_INCONTRI ? 'Tutti gli incontri nel Calendario' : 'Apri il Calendario'}
          </Link>
        )}
        {trainerName && (
          <div className="f-mio">
            <Avatar sigla={initials(trainerName)} />
            <div>
              <strong>{trainerName}</strong>
              <p>Il tuo formatore</p>
            </div>
          </div>
        )}
      </section>
      <section>
        <h2 className="f-nv">Annunci</h2>
        <Annunci
          classId={course.classId}
          posts={posts}
          meetings={meetings}
          lessons={(material?.lessons ?? []).map((l) => ({ id: l.id, title: l.title }))}
          canWrite={false}
          canDelete={false}
          consiglia={null}
          onChanged={reload}
          lessonHref={(lessonId) => lessonLink(course.scenarioId, lessonId, base, course.courseId)}
        />
      </section>
    </div>
  )
}
