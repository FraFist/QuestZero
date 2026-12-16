// Risultati del corso (RF-21): i tentativi nel visore con esito, punti, livello, errori e
// debriefing. La RLS restituisce solo i tentativi dello studente; la tabella è quella del formatore.
import { useCorso } from './corsoContesto'
import { TabellaTentativi } from '../../components/TabellaTentativi'
import { summarize } from '../../lib/results'

export function CorsoRisultati() {
  const { attempts, errors, base } = useCorso()
  if (attempts.length === 0) {
    return (
      <section className="carta vuoto">
        <h2>Ancora nessuna simulazione</h2>
        <p>Quando completi o interrompi lo scenario nel visore, il risultato compare qui.</p>
      </section>
    )
  }
  const s = summarize(attempts)
  return (
    <section className="sezione">
      <p className="muted">
        {s.total} {s.total === 1 ? 'simulazione' : 'simulazioni'}, {s.passed} {s.passed === 1 ? 'superata' : 'superate'}.
      </p>
      <TabellaTentativi attempts={attempts} errors={errors} sessionLink={false} reviewLink={`${base}/ripasso`} />
    </section>
  )
}
