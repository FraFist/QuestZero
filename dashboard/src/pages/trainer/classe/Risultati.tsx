// Risultati della classe (RF-29, RF-30, RF-31): per studente, errori del gruppo, CSV e PDF.
// Come il Report, ma con classe e scenario fissi.
import { useClasse } from './contesto'
import { Riepilogo } from '../Riepilogo'

export function Risultati() {
  const { data } = useClasse()
  return <Riepilogo fixedClass={data.cls} />
}
