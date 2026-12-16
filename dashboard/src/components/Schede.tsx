// Sotto-schede dentro una pagina (classe, report, corso dello studente). La prima scheda è la
// pagina "base": è attiva solo sul suo indirizzo esatto, le altre anche sulle sotto-pagine.
import { NavLink } from 'react-router'
import type { MenuItem } from '../lib/navigation'

export function Schede({ items, label }: { items: MenuItem[]; label: string }) {
  return (
    <nav className="schede" aria-label={label}>
      {items.map((t, i) => (
        <NavLink key={t.to} to={t.to} end={i === 0}>
          {t.label}
        </NavLink>
      ))}
    </nav>
  )
}
