// Elenco delle attività della bacheca (RF-31): una riga per cosa successa, dalla più recente.
import { Link } from 'react-router'
import type { FeedItem } from '../lib/bacheca'
import { formatDateTime } from '../lib/format'

export function ElencoAttivita({ items, empty }: { items: FeedItem[]; empty: string }) {
  if (items.length === 0) return <p className="vuoto-elenco">{empty}</p>
  return (
    <ol className="attivita">
      {items.map((f) => {
        const body = (
          <>
            <span className={`attivita-punto attivita-${f.tone}`} aria-hidden="true" />
            <span className="attivita-testo">
              <span>{f.text}</span>
              {f.detail && <span className="muted">{f.detail}</span>}
            </span>
            <time className="muted attivita-quando" dateTime={f.at}>
              {formatDateTime(f.at)}
            </time>
          </>
        )
        return (
          <li key={f.key}>
            {f.link ? (
              <Link className="attivita-riga" to={f.link}>
                {body}
              </Link>
            ) : (
              <div className="attivita-riga">{body}</div>
            )}
          </li>
        )
      })}
    </ol>
  )
}
