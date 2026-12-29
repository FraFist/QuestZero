// Dati dello studente per "Le mie classi" e per la pagina del corso (RF-21, RF-24, RF-25, RF-31).
// La RLS restituisce solo le sue classi, i suoi tentativi e il suo avanzamento.
import { supabase } from './supabase'
import type { Aiuto } from './guida'
import { righePerId, tutteLeRighe, type Lettura } from './righe'
import { loadClasses } from './classesData'
import { loadMaterials, loadProgress } from './studyData'
import type { ProgressRow, StudyMaterial } from './study'
import type { ClassItem } from './classes'
import type { AttemptError, AttemptOverview } from './results'
import { leggiQuiz, loadCourses } from './coursesData'
import type { CourseModel, EntryQuizRow } from './courses'
import type { RigaPersona } from './partecipanti'

export interface StudentData {
  classes: ClassItem[]
  materials: StudyMaterial[]
  progress: ProgressRow[]
  /** Tutti i tentativi dello studente, dal più recente. */
  attempts: AttemptOverview[]
  scenarioNames: Map<string, string>
  /** Corsi pubblicati (RF-32) e quiz d'ingresso fatti dallo studente (RF-33). */
  courses: CourseModel[]
  entryQuiz: EntryQuizRow[]
  error: boolean
}

export async function loadStudentData(userId: string): Promise<StudentData> {
  const [cl, m, p, a, s, k, q] = await Promise.all([
    loadClasses(),
    loadMaterials(),
    loadProgress([userId]),
    tutteLeRighe((da, fino) =>
      supabase.from('attempt_overview').select('*').order('started_at', { ascending: false }).order('attempt_id').range(da, fino),
    ),
    supabase.from('scenarios_latest').select('scenario_id, name'),
    loadCourses(),
    leggiQuiz([userId]),
  ])
  return {
    classes: cl.classes,
    materials: m.materials,
    progress: p.rows,
    attempts: a.data,
    scenarioNames: new Map((s.data ?? []).map((x) => [x.scenario_id, x.name ?? x.scenario_id])),
    courses: k.courses,
    entryQuiz: q.data,
    error: cl.error || m.error || p.error || a.error || k.error || q.error,
  }
}

/** Errori dei tentativi indicati, anche centinaia; `error` se non sono arrivati tutti. */
export function loadErrori(attemptIds: (string | null)[]): Promise<Lettura<AttemptError>> {
  return righePerId(attemptIds, (ids, da, fino) =>
    supabase.from('attempt_errors').select('*').in('attempt_id', ids).order('occurred_at').order('event_id').range(da, fino),
  )
}

/** Aiuti ricevuti nelle partite guidate tra quelle indicate (RF-50). */
export function loadAiuti(attempts: { attempt_id: string | null; guided: boolean | null }[]): Promise<Lettura<Aiuto>> {
  return righePerId(
    attempts.filter((a) => a.guided).map((a) => a.attempt_id),
    (ids, da, fino) => supabase.from('attempt_helps').select('*').in('attempt_id', ids).order('occurred_at').order('event_id').range(da, fino),
  )
}

/** Errori dei tentativi indicati (per il debriefing e per il ripasso). */
export async function loadAttemptErrors(attemptIds: string[]): Promise<AttemptError[]> {
  return (await loadErrori(attemptIds)).data
}

/**
 * Errori dell'ultima prova conclusa nello scenario (RF-25), per dire nella lezione quale errore
 * spiega. La RLS restituisce solo le prove dello studente.
 */
export async function loadLastAttemptErrors(scenarioId: string): Promise<AttemptError[]> {
  const res = await supabase
    .from('attempt_overview')
    .select('attempt_id')
    .eq('scenario_id', scenarioId)
    .eq('guided', false)
    .not('ended_at', 'is', null)
    .order('ended_at', { ascending: false })
    .limit(1)
  const id = res.data?.[0]?.attempt_id
  return id ? loadAttemptErrors([id]) : []
}

/** Chi c'è nella classe, solo nomi (migrazione 24, RF-31); null se il caricamento non riesce. */
export async function loadClassPeople(classId: string): Promise<RigaPersona[] | null> {
  const { data, error } = await supabase.rpc('class_people', { p_class_id: classId })
  return error ? null : (data ?? [])
}
