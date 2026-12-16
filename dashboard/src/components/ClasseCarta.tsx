// Carta di una classe nella griglia (RF-31): testata colorata con nome e scenario, sotto le
// informazioni del momento. Tutta la carta apre la classe.
import { initials } from '../lib/format'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { classColor } from '../lib/classes'

export function ClasseCarta({
  id,
  to,
  name,
  subtitle,
  archived = false,
  level,
  children,
}: {
  /** Livello del corso (RF-32), mostrato come distintivo nella testata. */
  level?: number | null
  /** Per il colore: stesso id, stesso colore. */
  id: string
  to: string
  name: string
  subtitle: string
  archived?: boolean
  children?: ReactNode
}) {
  return (
    <Link className={`classe-carta${archived ? ' classe-archiviata' : ''}`} to={to}>
      <span className="classe-testata-piccola" style={{ backgroundColor: classColor(id) }}>
        {level != null ? (
          <span className="classe-livello" aria-label={`Livello ${level}`}>
            {level}
          </span>
        ) : (
          <span className="classe-livello senza-livello" aria-hidden="true">
            {name.trim().charAt(0).toUpperCase()}
          </span>
        )}
        <span className="classe-nome">{name}</span>
        <span className="classe-sotto">{subtitle}</span>
      </span>
      <span className="classe-corpo">
        {/* Sul telefono nome e corso stanno qui, accanto al riquadro colorato. */}
        <span className="classe-corpo-titolo" aria-hidden="true">
          <span className="classe-corpo-nome">{name}</span>
          <span className="muted">{subtitle}</span>
        </span>
        {children}
      </span>
    </Link>
  )
}

/** Testata grande in cima alla pagina della classe. */
export function ClasseTestata({
  id,
  name,
  subtitle,
  meta,
  actions,
  level,
}: {
  level?: number | null
  id: string
  name: string
  subtitle: string
  meta?: ReactNode
  actions?: ReactNode
}) {
  return (
    <header className="classe-testata" style={{ backgroundColor: classColor(id) }}>
      <div>
        {level != null && <span className="classe-livello-testata">Livello {level}</span>}
        <h1>{name}</h1>
        <p className="classe-sotto">{subtitle}</p>
        {meta && <p className="classe-meta">{meta}</p>}
      </div>
      {actions && <div className="classe-azioni">{actions}</div>}
    </header>
  )
}

/** Pila di avatar degli studenti (solo le cifre del codice) e quanti sono. */
export function PilaAvatar({ codes, label }: { codes: string[]; label: string }) {
  const shown = codes.slice(0, 4)
  return (
    <span className="pila-avatar">
      {shown.length > 0 && (
        <span aria-hidden="true">
          {shown.map((c) => (
            <span key={c} className="avatar">
              {initials(c)}
            </span>
          ))}
          {codes.length > shown.length && <span className="avatar avatar-altri">+{codes.length - shown.length}</span>}
        </span>
      )}
      <span>{label}</span>
    </span>
  )
}
