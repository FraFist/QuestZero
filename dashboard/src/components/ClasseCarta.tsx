// Carta di una classe per lo studente (RF-31) e testata in cima alla pagina della classe.
// Tutta la carta apre la classe.
import type { ReactNode } from 'react'
import { Link } from 'react-router'

/** Corso e livello; molti corsi hanno già il livello nel titolo: non si ripete. */
function withLevel(subtitle: string, level?: number | null): string {
  return level != null && !/livello/i.test(subtitle) ? `${subtitle}, livello ${level}` : subtitle
}

export function ClasseCarta({
  to,
  name,
  subtitle,
  archived = false,
  level,
  children,
}: {
  /** Livello del corso (RF-32). */
  level?: number | null
  to: string
  name: string
  subtitle: string
  archived?: boolean
  children?: ReactNode
}) {
  return (
    <Link className={`classe-carta${archived ? ' classe-archiviata' : ''}`} to={to}>
      <span className="classe-nome">{name}</span>
      <span className="classe-sotto">{withLevel(subtitle, level)}</span>
      {children && <span className="classe-corpo">{children}</span>}
    </Link>
  )
}

/** Testata in cima alla pagina della classe. */
export function ClasseTestata({
  name,
  subtitle,
  meta,
  actions,
  level,
}: {
  level?: number | null
  name: string
  subtitle: string
  meta?: ReactNode
  actions?: ReactNode
}) {
  return (
    <header className="pagina-testa classe-testata">
      <div>
        <h1>{name}</h1>
        <p>{withLevel(subtitle, level)}</p>
        {meta && <p className="classe-meta">{meta}</p>}
      </div>
      {actions && <div className="classe-azioni">{actions}</div>}
    </header>
  )
}
