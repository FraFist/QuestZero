// Creazione di una sessione (RF-11): il formatore sceglie uno dei suoi studenti e lo scenario.
// Se sceglie una classe (RF-31), studenti e scenario sono quelli della classe.
// Poi sceglie la situazione (RF-37), dall'elenco nel catalogo dello scenario, oppure "Casuale":
// in quel caso la estrae il database alla creazione e la pagina della sessione la mostra.
// Dopo la creazione si passa alla pagina della sessione, che genera subito il codice di 6 cifre.
import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { loadClasses } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { situationsOf, type SituationOption } from '../../lib/sessions'

interface Option {
  id: string
  label: string
}

interface ScenarioOption extends Option {
  situations: SituationOption[]
}

export function NuovaSessione() {
  const auth = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [students, setStudents] = useState<Option[] | null>(null)
  const [scenarios, setScenarios] = useState<ScenarioOption[] | null>(null)
  const [studentId, setStudentId] = useState(params.get('studente') ?? '')
  const [scenarioId, setScenarioId] = useState('')
  // '' = "Casuale"
  const [situationId, setSituationId] = useState('')
  const [classes, setClasses] = useState<ClassItem[]>([])
  const [classId, setClassId] = useState(params.get('classe') ?? '')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)

  useEffect(() => {
    let current = true
    void Promise.all([
      supabase
        .from('profiles')
        .select('id, participant_code')
        .eq('role', 'participant')
        .order('participant_code'),
      supabase.from('scenarios_latest').select('scenario_id, name, catalog').order('name'),
      loadClasses(),
    ]).then(([st, sc, cl]) => {
      if (!current) return
      setClasses(cl.classes.filter((c) => !c.archived_at))
      setStudents((st.data ?? []).map((s) => ({ id: s.id, label: s.participant_code ?? s.id })))
      const scen = (sc.data ?? []).map((s) => ({
        id: s.scenario_id,
        label: s.name ?? s.scenario_id,
        situations: situationsOf(s.catalog),
      }))
      setScenarios(scen)
      // Con un solo scenario (l'MVP) è già scelto.
      if (scen.length === 1) setScenarioId(scen[0].id)
    })
    return () => {
      current = false
    }
  }, [])

  if (auth.status !== 'signed_in') return null

  const cls = classes.find((c) => c.id === classId)
  // Con una classe: solo i suoi iscritti e il suo scenario.
  const shownStudents = cls && students ? students.filter((s) => cls.memberIds.includes(s.id)) : students
  const effectiveScenario = cls ? cls.scenario_id : scenarioId
  const situations = scenarios?.find((s) => s.id === effectiveScenario)?.situations ?? []
  const chosenSituation = situations.find((s) => s.id === situationId)

  function chooseClass(id: string) {
    setClassId(id)
    setSituationId('')
    const c = classes.find((x) => x.id === id)
    if (c && studentId && !c.memberIds.includes(studentId)) setStudentId('')
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (auth.status !== 'signed_in') return
    setError(null)
    if (!studentId || !effectiveScenario) {
      setError('Scegli lo studente e lo scenario.')
      return
    }
    setSending(true)
    const { data, error } = await supabase
      .from('sessions')
      .insert({
        participant_id: studentId,
        trainer_id: auth.session.user.id,
        scenario_id: effectiveScenario,
        class_id: cls ? cls.id : null,
        // null = "Casuale": la situazione la estrae il database (RF-37).
        situation_id: chosenSituation ? chosenSituation.id : null,
      })
      .select('id')
      .single()
    setSending(false)
    if (error || !data) {
      setError('Sessione non creata. Controlla di aver scelto un tuo studente e riprova.')
      return
    }
    navigate(`/sessioni/${data.id}`, { state: { nuova: true } })
  }

  const loading = students === null || scenarios === null

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Nuova sessione</h1>
          <p>Dopo la creazione ricevi il codice di 6 cifre da inserire nel visore.</p>
        </div>
      </div>

      {loading ? (
        <p className="muted">Caricamento…</p>
      ) : students.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessuno studente registrato</h2>
          <p>Per creare una sessione serve almeno uno studente.</p>
          <Link className="btn btn-primario" to="/studenti">
            Registra uno studente
          </Link>
        </section>
      ) : scenarios.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessuno scenario pubblicato</h2>
          <p>L'amministratore deve pubblicare il catalogo dello scenario prima delle sessioni.</p>
        </section>
      ) : (
        <form className="carta modulo modulo-stretto" onSubmit={onSubmit} noValidate>
          {classes.length > 0 && (
            <div className="campo">
              <label htmlFor="classe">Classe (facoltativa)</label>
              <select id="classe" className="select" value={classId} onChange={(e) => chooseClass(e.target.value)}>
                <option value="">Nessuna classe (sessione di prova)</option>
                {classes.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
              <span className="aiuto">Con una classe la sessione finisce nei suoi risultati e nel suo riepilogo. Senza classe è una prova, per esempio una demo.</span>
            </div>
          )}
          <div className="campo">
            <label htmlFor="studente">Studente</label>
            <select id="studente" className="select codice" value={studentId} onChange={(e) => setStudentId(e.target.value)}>
              <option value="">Scegli uno studente</option>
              {(shownStudents ?? []).map((s) => (
                <option key={s.id} value={s.id}>
                  {s.label}
                </option>
              ))}
            </select>
          </div>
          <div className="campo">
            <label htmlFor="scenario">Scenario</label>
            <select
              id="scenario"
              className="select"
              value={effectiveScenario}
              disabled={Boolean(cls)}
              onChange={(e) => {
                setScenarioId(e.target.value)
                setSituationId('')
              }}
            >
              <option value="">Scegli uno scenario</option>
              {scenarios.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.label}
                </option>
              ))}
            </select>
          </div>
          {situations.length > 0 && (
            <div className="campo">
              <label htmlFor="situazione">Situazione</label>
              <select
                id="situazione"
                className="select"
                value={chosenSituation ? chosenSituation.id : ''}
                onChange={(e) => setSituationId(e.target.value)}
              >
                <option value="">Casuale</option>
                {situations.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.label}
                  </option>
                ))}
              </select>
              <span className="aiuto">
                {chosenSituation
                  ? (chosenSituation.description ?? 'Cosa succede nel magazzino.')
                  : 'Una situazione estratta a caso, che vedrai nella pagina della sessione.'}{' '}
                I dettagli, come il punto esatto del fuoco, cambiano a ogni tentativo.
              </span>
            </div>
          )}
          <button className="btn btn-primario" type="submit" disabled={sending}>
            {sending ? 'Creazione…' : 'Crea sessione'}
          </button>
          <p className={`stato-modulo${error ? ' errore' : ''}`} role="status">
            {error ?? ''}
          </p>
        </form>
      )}
    </>
  )
}
