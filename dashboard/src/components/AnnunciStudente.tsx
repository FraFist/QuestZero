// Annunci del formatore nella bacheca della classe dello studente (RF-42): avvisi, nuovi
// incontri e lezioni consigliate, dal più recente. Solo lettura: li scrive il formatore. Le
// lezioni consigliate restano facoltative. Pagine dello studente: aspetto di prima (index.css).
import { useState } from 'react'
import { Link } from 'react-router'
import { annunciDaMostrare, titoloAnnuncio, type Annuncio } from '../lib/annunci'
import { meetingKindLabel, type Meeting } from '../lib/courses'
import { formatDateTime } from '../lib/format'
import { whenAt } from '../lib/quando'

export function AnnunciStudente({
  posts,
  meetings,
  lessons,
  lessonHref,
}: {
  posts: Annuncio[]
  meetings: Meeting[]
  lessons: { id: string; title: string }[]
  lessonHref: (lessonId: string) => string
}) {
  const [now] = useState(() => new Date())
  const byId = new Map(meetings.map((m) => [m.id, m]))
  const titles = new Map(lessons.map((l) => [l.id, l.title]))
  const shown = annunciDaMostrare(posts, meetings)
  if (shown.length === 0) return <p className="muted">Il formatore non ha ancora scritto annunci.</p>
  return (
    <ul className="annunci">
      {shown.map((p) => {
        const m = p.meetingId ? byId.get(p.meetingId) : undefined
        const lesson = p.lessonId ? titles.get(p.lessonId) : undefined
        return (
          <li key={p.id} className={`annuncio annuncio-${p.kind}`}>
            <p className="annuncio-testa">
              <strong>{titoloAnnuncio(p.kind)}</strong>
              <span className="muted">
                {p.author ?? 'Il formatore'}, <time dateTime={p.createdAt}>{whenAt(p.createdAt, now)}</time>
              </span>
            </p>
            {p.body && <p className="annuncio-corpo">{p.body}</p>}
            {m && (
              <>
                {m.note && <p className="annuncio-corpo">{m.note}</p>}
                <p className="annuncio-alleg">
                  <strong>{meetingKindLabel(m.kind)}</strong> {formatDateTime(m.starts_at)}, {m.place}
                </p>
              </>
            )}
            {p.lessonId &&
              (lesson ? (
                <Link className="annuncio-alleg link" to={lessonHref(p.lessonId)}>
                  {lesson}: apri la lezione
                </Link>
              ) : (
                <p className="annuncio-alleg muted">Lezione non più disponibile</p>
              ))}
          </li>
        )
      })}
    </ul>
  )
}
