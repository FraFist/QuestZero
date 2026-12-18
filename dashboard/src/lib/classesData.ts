// Lettura e scrittura delle classi (RF-31). La RLS decide cosa si vede e cosa si cambia.
import { supabase } from './supabase'
import { sortClasses, type ClassItem } from './classes'

/** Classi visibili a chi ha fatto il login (RLS), con gli iscritti. */
export async function loadClasses(): Promise<{ classes: ClassItem[]; error: boolean }> {
  const res = await supabase
    .from('classes')
    .select('id, name, scenario_id, course_id, situation_ids, trainer_id, created_at, archived_at, class_members(participant_id)')
  const classes = (res.data ?? []).map((c) => ({
    id: c.id,
    name: c.name,
    scenario_id: c.scenario_id,
    course_id: c.course_id,
    situation_ids: c.situation_ids,
    trainer_id: c.trainer_id,
    created_at: c.created_at,
    archived_at: c.archived_at,
    memberIds: (c.class_members ?? []).map((m) => m.participant_id),
  }))
  return { classes: sortClasses(classes), error: Boolean(res.error) }
}

/** Crea una classe; con un corso (RF-32) lo scenario è quello del corso (controllo anche nel database). */
export async function createClass(
  trainerId: string,
  name: string,
  scenarioId: string,
  courseId: string | null = null,
  /** Situazioni abilitate (RF-39); null = tutte. */
  situationIds: string[] | null = null,
): Promise<string | null> {
  const { data, error } = await supabase
    .from('classes')
    .insert({ trainer_id: trainerId, name: name.trim(), scenario_id: scenarioId, course_id: courseId, situation_ids: situationIds })
    .select('id')
    .single()
  return error || !data ? null : data.id
}

export async function addMember(classId: string, participantId: string): Promise<boolean> {
  const { error } = await supabase.from('class_members').insert({ class_id: classId, participant_id: participantId })
  return !error
}

export async function removeMember(classId: string, participantId: string): Promise<boolean> {
  const { error } = await supabase.from('class_members').delete().eq('class_id', classId).eq('participant_id', participantId)
  return !error
}

export async function setArchived(classId: string, archived: boolean): Promise<boolean> {
  const { error } = await supabase
    .from('classes')
    .update({ archived_at: archived ? new Date().toISOString() : null })
    .eq('id', classId)
  return !error
}
