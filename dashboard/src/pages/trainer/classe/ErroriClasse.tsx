// Errori più frequenti nella classe (RF-31, come RF-18 ma solo sui tentativi della classe):
// cosa riprendere in aula con questo gruppo. Etichette dal catalogo dello scenario (RNF-14).
import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useClasse } from './contesto'
import { supabase } from '../../../lib/supabase'
import { groupBars, type GroupBar } from '../../../lib/frequent'

export function ErroriClasse() {
  const { data } = useClasse()
  const [bars, setBars] = useState<GroupBar[] | null>(null)
  const [error, setError] = useState(false)
  const attempts = data.attempts

  useEffect(() => {
    let current = true
    const ids = attempts.map((a) => a.attempt_id)
    if (ids.length === 0) return
    void supabase
      .from('attempt_errors')
      .select('*')
      .in('attempt_id', ids)
      .then((res) => {
        if (!current) return
        setError(Boolean(res.error))
        setBars(groupBars(attempts, res.data ?? []))
      })
    return () => {
      current = false
    }
  }, [attempts])

  const total = attempts.length === 0 ? 0 : (bars?.reduce((n, b) => n + b.occurrences, 0) ?? 0)

  if (error) {
    return (
      <div className="avviso avviso-errore" role="alert">
        Dati non caricati: controlla la connessione e ricarica la pagina.
      </div>
    )
  }
  const shown = attempts.length === 0 ? [] : bars
  if (shown === null) return <p className="muted">Caricamento…</p>
  if (shown.length === 0) {
    return (
      <section className="carta vuoto">
        <h2>Ancora nessun errore nella classe</h2>
        <p>
          {attempts.length === 0
            ? 'Compaiono qui dopo le prime simulazioni degli studenti della classe.'
            : 'Nelle simulazioni fatte finora nessuno ha commesso errori.'}
        </p>
      </section>
    )
  }
  return (
    <section className="carta sezione" aria-labelledby="titolo-errori-classe">
      <div>
        <h2 id="titolo-errori-classe">Errori più frequenti nella classe</h2>
        <p className="muted">
          {total} {total === 1 ? 'errore registrato' : 'errori registrati'}, dal più frequente. Per il confronto con tutte le
          classi vai su{' '}
          <Link className="link" to="/report/errori">
            Report
          </Link>
          .
        </p>
      </div>
      <table className="classifica">
        <thead className="sr-only">
          <tr>
            <th scope="col">Errore</th>
            <th scope="col">Frequenza</th>
            <th scope="col">Volte</th>
            <th scope="col">Studenti</th>
          </tr>
        </thead>
        <tbody>
          {shown.map((b) => (
            <tr key={b.key}>
              <th scope="row" className="classifica-nome">
                {b.kind === 'zona' && <span className="classifica-tipo">Zona di pericolo</span>}
                {b.text}
              </th>
              <td className="classifica-barra" aria-hidden="true">
                <span className="barra-dato" style={{ width: `${Math.max(b.share * 100, 1.5)}%` }} />
              </td>
              <td className="num classifica-valore">{b.occurrences}</td>
              <td className="num muted classifica-sessioni">
                {b.students} {b.students === 1 ? 'studente' : 'studenti'}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
