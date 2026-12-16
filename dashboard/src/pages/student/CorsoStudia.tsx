// Studia (RF-24): le lezioni del corso, da fare prima del visore e di approfondimento.
import { useCorso } from './corsoContesto'
import { Materiale } from '../../components/Materiale'

export function CorsoStudia() {
  const { material, progress, base } = useCorso()
  if (!material) {
    return (
      <section className="carta vuoto">
        <h2>Nessun materiale di studio</h2>
        <p>Le lezioni per prepararti compaiono qui quando vengono pubblicate.</p>
      </section>
    )
  }
  return <Materiale material={material} progress={progress} back={base} />
}
