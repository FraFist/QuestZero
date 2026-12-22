// Persone della classe (RF-44, RF-45): riga dell'elenco Partecipanti e pop-up con il profilo.
// La usano la scheda dello studente e quella del formatore.
import type { ReactNode } from 'react'
import { ruolo, sigla, tinta, type Persona } from '../../lib/partecipanti'
import { FIcona } from './FIcona'
import { Finestra } from './Finestra'

const COLORI = 7

export function RigaPersona({ p, sotto, onOpen, children }: { p: Persona; sotto?: string; onOpen: () => void; children?: ReactNode }) {
  return (
    <li>
      <button className="f-gn-r" type="button" aria-haspopup="dialog" onClick={onOpen}>
        <span className={`f-gn-a f-gn-k${tinta(p.name, COLORI)}`} aria-hidden="true">
          {sigla(p)}
        </span>
        <span className="f-gn-n">
          <strong className={p.senzaNome ? 'f-gn-sn' : undefined}>
            {p.name}
            {p.isMe && <span className="f-gn-tu">Tu</span>}
          </strong>
          {sotto && <small>{sotto}</small>}
        </span>
      </button>
      {children}
    </li>
  )
}

export function ProfiloPersona({ p, onClose, children }: { p: Persona | null; onClose: () => void; children?: ReactNode }) {
  return (
    <Finestra open={p !== null} onClose={onClose} className="f-fin f-gn-w" labelledBy="f-gn-nome">
      {p && (
        <>
          <div className={`f-gn-f f-gn-k${tinta(p.name, COLORI)}`}>
            <button className="f-chi" type="button" aria-label="Chiudi" title="Chiudi" onClick={onClose}>
              <FIcona name="chiudi" />
            </button>
          </div>
          <span className={`f-gn-a f-gn-g2 f-gn-k${tinta(p.name, COLORI)}`} aria-hidden="true">
            {sigla(p)}
          </span>
          <h2 id="f-gn-nome">{p.name}</h2>
          <p className="f-gr">{ruolo(p)}</p>
          {p.bio && <p className="f-gn-bio">{p.bio}</p>}
          {p.contactEmail && (
            <p className="f-gn-em">
              Email per i contatti
              <a className="f-link" href={`mailto:${p.contactEmail}`}>
                {p.contactEmail}
              </a>
            </p>
          )}
          {children && <div className="f-pie">{children}</div>}
        </>
      )}
    </Finestra>
  )
}
