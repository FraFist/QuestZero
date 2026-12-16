// Carica enti e formatori per l'amministratore e ricorda l'ente scelto (RF-36).
import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { EnteContext } from './ente-context'
import { ALL_ORGS, ENTE_STORAGE_KEY, validSelection, type Organization } from './ente'
import { loadOrganizations, loadTrainerOrgs } from './enteData'

export function EnteProvider({ children }: { children: ReactNode }) {
  const [orgs, setOrgs] = useState<Organization[]>([])
  const [trainerOrgs, setTrainerOrgs] = useState<ReadonlyMap<string, string | null>>(new Map())
  const [selected, setSelectedState] = useState(() => localStorage.getItem(ENTE_STORAGE_KEY) ?? ALL_ORGS)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    void Promise.all([loadOrganizations(), loadTrainerOrgs()]).then(([o, t]) => {
      if (!current) return
      setOrgs(o.orgs)
      setTrainerOrgs(t)
      setSelectedState((s) => validSelection(s, o.orgs))
    })
    return () => {
      current = false
    }
  }, [version])

  const setSelected = useCallback((value: string) => {
    setSelectedState(value)
    localStorage.setItem(ENTE_STORAGE_KEY, value)
  }, [])
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  return (
    <EnteContext.Provider value={{ enabled: true, orgs, selected, setSelected, trainerOrgs, reload }}>
      {children}
    </EnteContext.Provider>
  )
}
