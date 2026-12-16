// Pagina di una classe (RF-31), come un'aula virtuale: testata colorata e quattro schede,
// Bacheca, Lezioni, Persone, Risultati. Qui si caricano i dati comuni (classe, iscritti,
// studio RF-26, sessioni e tentativi della classe); le schede li ricevono con useOutletContext.
// Solo il formatore della classe modifica; l'amministratore consulta (RLS, RF-22).
import { useCallback, useEffect, useState } from 'react'
import { Link, Outlet, useParams } from 'react-router'
import { supabase } from '../../../lib/supabase'
import { useAuth } from '../../../lib/auth-context'
import { SESSION_COLUMNS, loadScenarioNames, type SessionRow } from '../../../lib/sessions'
import { membersLabel } from '../../../lib/classes'
import { loadMaterials, loadProgress } from '../../../lib/studyData'
import { staffLabel } from '../../../lib/admin'
import { classTabs } from '../../../lib/navigation'
import { loadCourses, loadEntryQuiz, loadMeetings } from '../../../lib/coursesData'
import { materialForCourse } from '../../../lib/courses'
import type { ClassContext, ClassData } from './contesto'
import { formatDate } from '../../../lib/format'
import { Schede } from '../../../components/Schede'
import { ClasseTestata } from '../../../components/ClasseCarta'
import { Icona } from '../../../components/Icona'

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
          'id, name, scenario_id, course_id, trainer_id, archived_at, created_at, class_members(participant_id, added_at), trainer:profiles!classes_trainer_id_fkey(display_name)',
        )
        .eq('id', id)
        .maybeSingle()
      if (!cls.data) {
        if (current) setData(null)
        return
      }
      const memberIds = (cls.data.class_members ?? []).map((m) => m.participant_id)
      const addedAt = new Map((cls.data.class_members ?? []).map((m) => [m.participant_id, m.added_at]))
      const [students, names, materials, progress, attempts, sessions, courses, meetings, quiz] = await Promise.all([
        supabase.from('profiles').select('id, participant_code, trainer_id').eq('role', 'participant').order('participant_code'),
        loadScenarioNames(),
        loadMaterials(),
        loadProgress(memberIds),
        supabase.from('attempt_overview').select('*').eq('class_id', id).order('started_at'),
        supabase.from('sessions').select(SESSION_COLUMNS).eq('class_id', id).order('created_at', { ascending: false }),
        loadCourses(),
        loadMeetings([id]),
        loadEntryQuiz(memberIds),
      ])
      if (!current) return
      const { class_members: _m, trainer, ...plain } = cls.data
      const course = courses.courses.find((c) => c.courseId === plain.course_id) ?? null
      const material = materials.materials.find((m) => m.scenarioId === plain.scenario_id) ?? null
      const all = (students.data ?? []).map((s) => ({ id: s.id, code: s.participant_code ?? s.id, trainerId: s.trainer_id }))
      setData({
        cls: plain,
        scenarioName: names.get(plain.scenario_id) ?? plain.scenario_id,
        trainerName: staffLabel(trainer?.display_name, plain.trainer_id),
        members: all.filter((s) => memberIds.includes(s.id)).map((s) => ({ ...s, addedAt: addedAt.get(s.id) ?? plain.created_at })),
        // Si iscrivono solo gli studenti del formatore della classe (controllo anche nel database).
        others: all.filter((s) => !memberIds.includes(s.id) && s.trainerId === plain.trainer_id),
        course,
        material: material ? materialForCourse(material, course) : null,
        meetings,
        entryQuiz: course ? quiz.filter((q) => q.course_id === course.courseId) : [],
        progress: progress.rows,
        attempts: attempts.data ?? [],
        sessions: ((sessions.data ?? []) as unknown as SessionRow[]).map((x) => ({
          id: x.id,
          status: x.status,
          createdAt: x.created_at,
          participantCode: x.participant?.participant_code ?? 'Studente spostato',
        })),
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
        <Link className="btn btn-secondario" to="/">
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
      <div className="classe-inizio">
        <p className="sopratitolo">
          <Link className="link-indietro" to="/">
            <Icona name="freccia" size={16} className="icona-indietro" />
            Classi
          </Link>
          {cls.archived_at && <span className="esito esito-neutro"> Archiviata</span>}
        </p>
        <ClasseTestata
          id={cls.id}
          level={data.course?.level}
          name={cls.name}
          subtitle={data.course?.title ?? data.scenarioName}
          meta={
            <>
              {membersLabel(data.members.length)} · dal {formatDate(cls.created_at)}
              {data.course?.hours ? ` · ${data.course.hours} ore in aula` : ''}
              {!isTrainer && ` · ${data.trainerName}`}
            </>
          }
          actions={
            canEdit && !cls.archived_at ? (
              <Link className="btn btn-testata" to={`/sessioni/nuova?classe=${cls.id}`}>
                <Icona name="visore" />
                Nuova sessione
              </Link>
            ) : undefined
          }
        />
      </div>
      <Schede items={classTabs(cls.id)} label="Sezioni della classe" />
      <Outlet context={context} />
    </>
  )
}
