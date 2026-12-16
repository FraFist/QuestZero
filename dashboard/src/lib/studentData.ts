// Dati dello studente per "Le mie classi" e per la pagina del corso (RF-21, RF-24, RF-25, RF-31).
// La RLS restituisce solo le sue classi, i suoi tentativi e il suo avanzamento.
import { supabase } from './supabase'
import { loadClasses } from './classesData'
import { loadMaterials, loadProgress } from './studyData'
import type { ProgressRow, StudyMaterial } from './study'
import type { ClassItem } from './classes'
import type { AttemptError, AttemptOverview } from './results'

export interface StudentData {
  classes: ClassItem[]
  materials: StudyMaterial[]
  progress: ProgressRow[]
  /** Tutti i tentativi dello studente, dal più recente. */
  attempts: AttemptOverview[]
  scenarioNames: Map<string, string>
  error: boolean
}

export async function loadStudentData(userId: string): Promise<StudentData> {
  const [cl, m, p, a, s] = await Promise.all([
    loadClasses(),
    loadMaterials(),
    loadProgress([userId]),
    supabase.from('attempt_overview').select('*').order('started_at', { ascending: false }),
    supabase.from('scenarios_latest').select('scenario_id, name'),
  ])
  return {
    classes: cl.classes,
    materials: m.materials,
    progress: p.rows,
    attempts: a.data ?? [],
    scenarioNames: new Map((s.data ?? []).map((x) => [x.scenario_id, x.name ?? x.scenario_id])),
    error: cl.error || m.error || p.error || Boolean(a.error),
  }
}

/** Errori dei tentativi indicati (per il debriefing e per il ripasso). */
export async function loadAttemptErrors(attemptIds: string[]): Promise<AttemptError[]> {
  if (attemptIds.length === 0) return []
  const res = await supabase.from('attempt_errors').select('*').in('attempt_id', attemptIds)
  return res.data ?? []
}
