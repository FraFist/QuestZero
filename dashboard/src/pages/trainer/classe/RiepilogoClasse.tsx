// Riepilogo della classe (RF-29, RF-30, RF-31): lo stesso del Report, con classe e scenario fissi.
import { useClasse } from './contesto'
import { Riepilogo } from '../Riepilogo'

export function RiepilogoClasse() {
  const { data } = useClasse()
  return <Riepilogo fixedClass={data.cls} />
}
