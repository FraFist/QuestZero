// Scheda Partecipanti della classe dello studente (docs/da-fare-studente.md; RF-44, RF-45, migrazioni 24 e 25):
// due gruppi, Formatori e Studenti, con il numero accanto e la ricerca per nome. Solo nome e cognome:
// mai codici né risultati dei compagni (RNF-11, RNF-19). Il nome apre il profilo, con i contatti del formatore. Gli esiti stanno nella scheda Risultati.
import { useEffect, useMemo, useState } from 'react'
import { useCorso } from './corsoContesto'
import { loadClassPeople } from '../../lib/studentData'
import { cercaPersone, persone, type Persona } from '../../lib/partecipanti'
import { FIcona } from '../../components/formatore/FIcona'
import { ProfiloPersona, RigaPersona } from '../../components/formatore/Persone'

export function CorsoPartecipanti() {
  const { course } = useCorso()
  const classId = course.classId
  const [list, setList] = useState<Persona[] | null | undefined>(undefined)
  const [cerca, setCerca] = useState('')
  const [aperta, setAperta] = useState<Persona | null>(null)

  useEffect(() => {
    if (!classId) return
    let current = true
    void loadClassPeople(classId).then((rows) => {
      if (current) setList(rows ? persone(rows) : null)
    })
    return () => {
      current = false
    }
  }, [classId])

  const formatori = useMemo(() => (list ?? []).filter((p) => p.kind === 'trainer'), [list])
  const studenti = useMemo(() => (list ?? []).filter((p) => p.kind === 'student'), [list])
  const trovati = useMemo(() => cercaPersone(studenti, cerca), [studenti, cerca])

  if (!classId) return null
  if (list === undefined) return <p className="f-gr">Caricamento…</p>
  if (list === null) return <p className="f-err">Non riesco a caricare i partecipanti. Riprova tra poco.</p>

  return (
    <div className="f-gn">
      <section className="f-gn-g" aria-labelledby="f-gn-fo">
        <div className="f-gn-h">
          <h2 id="f-gn-fo">
            Formatori<span>{formatori.length}</span>
          </h2>
        </div>
        <ul>{formatori.map((p, i) => <RigaPersona key={`f${i}`} p={p} onOpen={() => setAperta(p)} />)}</ul>
      </section>
      <section className="f-gn-g" aria-labelledby="f-gn-st">
        <div className="f-gn-h">
          <h2 id="f-gn-st">
            Studenti<span>{studenti.length}</span>
          </h2>
          {studenti.length > 8 && (
            <label className="f-cerca">
              <FIcona name="cerca" />
              <input type="search" value={cerca} placeholder="Cerca per nome" aria-label="Cerca uno studente" onChange={(e) => setCerca(e.target.value)} />
            </label>
          )}
        </div>
        <ul>
          {trovati.length ? trovati.map((p, i) => <RigaPersona key={`s${i}`} p={p} onOpen={() => setAperta(p)} />) : <li className="f-gn-no">Nessuno studente con questo nome.</li>}
        </ul>
      </section>
      <ProfiloPersona p={aperta} onClose={() => setAperta(null)} />
    </div>
  )
}
