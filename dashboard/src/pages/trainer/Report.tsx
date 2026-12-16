// Report (formatore e amministratore): gli strumenti che guardano più classi insieme.
// Riepilogo per l'azienda (RF-29, RF-30) ed errori frequenti su tutto lo scenario (RF-18).
// Per una sola classe gli stessi dati sono nelle schede della classe (RF-31).
import { Outlet } from 'react-router'
import { Schede } from '../../components/Schede'
import { REPORT_TABS } from '../../lib/navigation'

export function Report() {
  return (
    <>
      <Schede items={REPORT_TABS} label="Sezioni del report" />
      <Outlet />
    </>
  )
}
