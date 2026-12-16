// Cornice delle pagine dopo il login: barra laterale con logo, menu del ruolo e chi è collegato;
// sul telefono diventa una barra in alto. Per l'amministratore, in cima alla barra c'è la
// scelta dell'ente (RF-36), che filtra tutte le pagine.
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { supabase } from '../lib/supabase'
import { useAuth } from '../lib/auth-context'
import { useEnte } from '../lib/ente-context'
import { ALL_ORGS, NO_ORG } from '../lib/ente'
import { roleLabel } from '../lib/messages'
import { isActive, type MenuItem } from '../lib/navigation'
import { initials } from '../lib/format'
import { Icona } from './Icona'
import logoBlu from '../assets/questzero-orizzontale-blu.svg'

export function Layout({ menu }: { menu: MenuItem[] }) {
  const auth = useAuth()
  const { pathname } = useLocation()
  const ente = useEnte()
  const profile = auth.status === 'signed_in' ? auth.profile : null
  const who = profile
    ? profile.role === 'participant'
      ? `Studente ${profile.participant_code ?? ''}`
      : (profile.display_name ?? roleLabel(profile.role))
    : ''
  const role = profile ? roleLabel(profile.role) : ''

  return (
    <div className="app">
      <aside className="lato">
        <NavLink to="/" className="lato-logo" aria-label="QuestZero, pagina iniziale">
          <img src={logoBlu} alt="" />
        </NavLink>

        {ente.enabled && (
          <div className="lato-ente">
            <label htmlFor="scelta-ente">Ente</label>
            <select id="scelta-ente" className="select" value={ente.selected} onChange={(e) => ente.setSelected(e.target.value)}>
              <option value={ALL_ORGS}>Tutti gli enti</option>
              {ente.orgs.map((o) => (
                <option key={o.id} value={o.id}>
                  {o.name}
                </option>
              ))}
              <option value={NO_ORG}>Senza ente</option>
            </select>
          </div>
        )}

        <nav aria-label="Menu principale" className="lato-menu">
          {menu.map((item) => (
            <Link key={item.to} to={item.to} aria-current={isActive(item, pathname) ? 'page' : undefined}>
              {item.icon && <Icona name={item.icon} />}
              <span>{item.label}</span>
            </Link>
          ))}
        </nav>

        <div className="lato-utente">
          <span className="avatar" aria-hidden="true">
            {initials(profile?.role === 'participant' ? (profile.participant_code ?? '') : who)}
          </span>
          <span className="lato-chi">
            <span className="lato-nome">{who}</span>
            <span className="lato-ruolo">{role}</span>
          </span>
          <button
            className="btn-icona"
            type="button"
            onClick={() => void supabase.auth.signOut()}
            aria-label="Esci"
            title="Esci"
          >
            <Icona name="esci" />
          </button>
        </div>
      </aside>
      <main className="pagina">
        <Outlet />
      </main>
    </div>
  )
}
