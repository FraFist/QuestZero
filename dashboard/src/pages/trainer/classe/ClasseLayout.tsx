// Pagina di una classe (RF-31), con le sue sotto-schede: Panoramica, Studenti, Sessioni,
// Errori frequenti, Riepilogo. Qui si caricano i dati comuni (classe, iscritti, studio RF-26,
// tentativi nella classe); le sotto-schede li ricevono con useOutletContext.
// Solo il formatore della classe modifica; l'amministratore consulta (RLS, RF-22).
import { useCallback, useEffect, useState } from 'react'
import { Link, Outlet, useParams } from 'react-router'
import { supabase } from '../../../lib/supabase'
import { useAuth } from '../../../lib/auth-context'
import { loadScenarioNames } from '../../../lib/sessions'
import { membersLabel } from '../../../lib/classes'
import { loadMaterials, loadProgress } from '../../../lib/studyData'
import { staffLabel } from '../../../lib/admin'
import { classTabs } from '../../../lib/navigation'
import type { ClassContext, ClassData } from './contesto'
import { formatDate } from '../../../lib/format'
import { Schede } from '../../../components/Schede'

export function ClasseLayout() {
  const { id = '' } = useParams()
  const auth = useAuth()
  const isTrainer = auth.status === 'signed_in' && auth.profile.role === 'trainer'
  const [data, setData] = useState<ClassData | null | undefined>(undefined)
  const [version, setVersion] = useState(0)
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  useEffect(() => {
    let current = true
    void (async () => {
      const cls = await supabase
        .from('classes')
        .select(
          'id, name, scenario_id, trainer_id, archived_at, created_at, class_members(participant_id), trainer:profiles!classes_trainer_id_fkey(display_name)',
        )
        .eq('id', id)
        .maybeSingle()
      if (!cls.data) {
        if (current) setData(null)
        return
      }
      const memberIds = (cls.data.class_members ?? []).map((m) => m.participant_id)
      const [students, names, materials, progress, attempts] = await Promise.all([
        supabase.from('profiles').select('id, participant_code, trainer_id').eq('role', 'participant').order('participant_code'),
        loadScenarioNames(),
        loadMaterials(),
        loadProgress(memberIds),
        supabase.from('attempt_overview').select('*').eq('class_id', id).order('started_at'),
      ])
      if (!current) return
      const { class_members: _m, trainer, ...plain } = cls.data
      const all = (students.data ?? []).map((s) => ({ id: s.id, code: s.participant_code ?? s.id, trainerId: s.trainer_id }))
      setData({
        cls: plain,
        scenarioName: names.get(plain.scenario_id) ?? plain.scenario_id,
        trainerName: staffLabel(trainer?.display_name, plain.trainer_id),
        members: all.filter((s) => memberIds.includes(s.id)),
        // Si iscrivono solo gli studenti del formatore della classe (controllo anche nel database).
        others: all.filter((s) => !memberIds.includes(s.id) && s.trainerId === plain.trainer_id),
        material: materials.materials.find((m) => m.scenarioId === plain.scenario_id) ?? null,
        progress: progress.rows,
        attempts: attempts.data ?? [],
      })
    })()
    return () => {
      current = false
    }
  }, [id, version])

  if (data === undefined) return <p className="muted">Caricamento…</p>
  if (data === null) {
    return (
      <section className="carta vuoto">
        <h1>Classe non trovata</h1>
        <p>Non esiste, oppure è una classe di un altro formatore.</p>
        <Link className="btn btn-secondario" to="/classi">
          Torna alle classi
        </Link>
      </section>
    )
  }

  const { cls } = data
  const canEdit = isTrainer && auth.status === 'signed_in' && cls.trainer_id === auth.session.user.id
  const context: ClassContext = { data, canEdit, reload }

  return (
    <>
      <div className="pagina-testa">
        <div>
          <p className="sopratitolo">
            <Link className="link" to="/classi">
              Classi
            </Link>
            {cls.archived_at && <span className="esito esito-neutro"> Archiviata</span>}
          </p>
          <h1>{cls.name}</h1>
          <p>
            {data.scenarioName} · {membersLabel(data.members.length)} · dal {formatDate(cls.created_at)}
            {!isTrainer && ` · ${data.trainerName}`}
          </p>
        </div>
        {canEdit && !cls.archived_at && (
          <div className="azioni-pagina">
            <Link className="btn btn-primario" to={`/sessioni/nuova?classe=${cls.id}`}>
              Nuova sessione
            </Link>
          </div>
        )}
      </div>
      <Schede items={classTabs(cls.id)} label="Sezioni della classe" />
      <Outlet context={context} />
    </>
  )
}
