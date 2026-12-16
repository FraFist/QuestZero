// Cornice delle pagine dopo il login: barra con logo, menu del ruolo e uscita.
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { supabase } from '../lib/supabase'
import { useAuth } from '../lib/auth-context'
import { roleLabel } from '../lib/messages'
import { isActive, type MenuItem } from '../lib/navigation'
import logoBlu from '../assets/questzero-orizzontale-blu.svg'

export function Layout({ menu }: { menu: MenuItem[] }) {
  const auth = useAuth()
  const { pathname } = useLocation()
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
