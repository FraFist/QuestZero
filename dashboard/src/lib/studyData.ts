// Caricamento del materiale di studio e dell'avanzamento (RF-24, RF-26) dal database.
// La RLS decide cosa torna: lo studente vede solo il proprio avanzamento, il formatore
// quello dei propri studenti, l'amministratore tutto.
import { supabase } from './supabase'
import { parseMaterial, type ProgressRow, type StudyMaterial } from './study'

/** Ultima versione del materiale di ogni scenario, già letta. */
export async function loadMaterials(): Promise<{ materials: StudyMaterial[]; error: boolean }> {
  const res = await supabase.from('study_materials_latest').select('scenario_id, content').order('scenario_id')
  const materials = (res.data ?? [])
    .map((r) => parseMaterial(r.content))
    .filter((m): m is StudyMaterial => m !== null)
  return { materials, error: Boolean(res.error) }
}

/** Avanzamento di uno o più partecipanti. */
export async function loadProgress(participantIds?: string[]): Promise<{ rows: ProgressRow[]; error: boolean }> {
  let q = supabase
    .from('study_progress')
    .select('participant_id, scenario_id, lesson_id, correct_answers, total_questions, completed_at')
  if (participantIds) {
    if (participantIds.length === 0) return { rows: [], error: false }
    q = q.in('participant_id', participantIds)
  }
  const res = await q
  return { rows: res.data ?? [], error: Boolean(res.error) }
}

/** Lo studente registra (o aggiorna) una lezione completata. */
export async function saveLessonDone(
  participantId: string,
  material: StudyMaterial,
  lessonId: string,
  correct: number,
  total: number,
): Promise<boolean> {
  const res = await supabase.from('study_progress').upsert(
    {
      participant_id: participantId,
      scenario_id: material.scenarioId,
      lesson_id: lessonId,
      material_version: material.version,
      correct_answers: correct,
      total_questions: total,
    },
    { onConflict: 'participant_id,scenario_id,lesson_id' },
  )
  return !res.error
}
