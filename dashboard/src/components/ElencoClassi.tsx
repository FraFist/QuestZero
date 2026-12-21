// Elenco delle classi di formatore e amministratore (RF-31): una riga per classe, così regge
// anche decine di classi. La ricerca compare quando le classi sono più di SOGLIA_RICERCA.
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { filterClassRows, type ClassRow } from '../lib/classes'
import { Icona } from './Icona'

const SOGLIA_RICERCA = 8

export function ElencoClassi({ rows, showTrainer = false }: { rows: ClassRow[]; showTrainer?: boolean }) {
  const navigate = useNavigate()
  const [query, setQuery] = useState('')
  const shown = filterClassRows(rows, query)

  return (
    <div className="elenco">
      {rows.length > SOGLIA_RICERCA && (
        <div className="strumenti" role="search">
          <label className="sr-only" htmlFor="cerca-classi">
            Cerca una classe
          </label>
          <input
            id="cerca-classi"
            className="input input-strumenti"
            type="search"
            placeholder={showTrainer ? 'Cerca classe, corso o formatore' : 'Cerca classe o corso'}
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
          <span className="conteggio" aria-live="polite">
            {shown.length === rows.length ? `${rows.length} classi` : `${shown.length} di ${rows.length} classi`}
          </span>
        </div>
      )}
      {shown.length === 0 ? (
        <div className="vuoto-elenco">Nessuna classe corrisponde a “{query.trim()}”.</div>
      ) : (
        <div className="tabella-contenitore">
          <table className="tabella tabella-cliccabile tabella-carte tabella-classi">
            <thead>
              <tr>
                <th scope="col">Classe</th>
                {showTrainer && <th scope="col">Formatore</th>}
                <th scope="col" className="num">
                  Studenti
                </th>
                <th scope="col">Prossimo incontro</th>
                <th scope="col" className="freccia">
                  <span className="sr-only">Apri</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {shown.map((c) => (
                <tr key={c.id} onClick={() => navigate(`/classi/${c.id}`)}>
                  <td>
                    <span className="classe-voce">
                      <Link className="link-riga" to={`/classi/${c.id}`} onClick={(e) => e.stopPropagation()}>
                        {c.name}
                      </Link>
                      <span className="muted">{c.course}</span>
                    </span>
                  </td>
                  {showTrainer && <td data-label="Formatore">{c.trainer}</td>}
                  <td data-label="Studenti" className="num">
                    {c.students}
                  </td>
                  <td data-label="Prossimo incontro" className={c.next ? undefined : 'muted'}>
                    {c.next ?? 'Da fissare'}
                  </td>
                  <td className="freccia" aria-hidden="true">
                    <Icona name="freccia" size={16} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
