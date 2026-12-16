// Cornice delle pagine dopo il login: barra con logo, menu del ruolo e uscita.
// Per l'amministratore, la scelta dell'ente (RF-36) filtra tutte le pagine.
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { supabase } from '../lib/supabase'
import { useAuth } from '../lib/auth-context'
import { useEnte } from '../lib/ente-context'
import { ALL_ORGS, NO_ORG } from '../lib/ente'
import { roleLabel } from '../lib/messages'
import { isActive, type MenuItem } from '../lib/navigation'
import logoBlu from '../assets/questzero-orizzontale-blu.svg'

export function Layout({ menu }: { menu: MenuItem[] }) {
  const auth = useAuth()
  const { pathname } = useLocation()
  const ente = useEnte()
  const who =
    auth.status === 'signed_in'
      ? auth.profile.role === 'participant'
        ? `Studente ${auth.profile.participant_code ?? ''}`
        : (auth.profile.display_name ?? roleLabel(auth.profile.role))
      : ''

  return (
    <>
      <header className="barra">
        <div className="barra-interno">
          <NavLink to="/" className="barra-logo" aria-label="QuestZero, pagina iniziale">
            <img src={logoBlu} alt="" />
          </NavLink>
          <nav aria-label="Menu principale">
            {menu.map((item) => (
              <Link key={item.to} to={item.to} aria-current={isActive(item, pathname) ? 'page' : undefined}>
                {item.label}
              </Link>
            ))}
          </nav>
          <div className="barra-utente">
            {ente.enabled && (
              <>
                <label htmlFor="scelta-ente" className="sr-only">
                  Ente
                </label>
                <select
                  id="scelta-ente"
                  className="select select-ente"
                  value={ente.selected}
                  onChange={(e) => ente.setSelected(e.target.value)}
                >
                  <option value={ALL_ORGS}>Tutti gli enti</option>
                  {ente.orgs.map((o) => (
                    <option key={o.id} value={o.id}>
                      {o.name}
                    </option>
                  ))}
                  <option value={NO_ORG}>Senza ente</option>
                </select>
              </>
            )}
            <span>{who}</span>
            <button className="btn btn-barra" type="button" onClick={() => void supabase.auth.signOut()}>
              Esci
            </button>
          </div>
        </div>
      </header>
      <main className="pagina">
        <Outlet />
      </main>
    </>
  )
}
