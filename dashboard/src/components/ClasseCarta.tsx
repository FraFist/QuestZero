// Carta di una classe nella griglia (RF-31): testata colorata con nome e scenario, sotto le
// informazioni del momento. Tutta la carta apre la classe.
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { classColor } from '../lib/classes'

export function ClasseCarta({
  id,
  to,
  name,
  subtitle,
  archived = false,
  children,
}: {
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
        <span className="classe-nome">{name}</span>
        <span className="classe-sotto">{subtitle}</span>
      </span>
      <span className="classe-corpo">{children}</span>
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
}: {
  id: string
  name: string
  subtitle: string
  meta?: ReactNode
  actions?: ReactNode
}) {
  return (
    <header className="classe-testata" style={{ backgroundColor: classColor(id) }}>
      <div>
        <h1>{name}</h1>
        <p className="classe-sotto">{subtitle}</p>
        {meta && <p className="classe-meta">{meta}</p>}
      </div>
      {actions && <div className="classe-azioni">{actions}</div>}
    </header>
  )
}
