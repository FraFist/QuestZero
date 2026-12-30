// Lettura e scrittura delle classi (RF-31). La RLS decide cosa si vede e cosa si cambia.
import { supabase } from './supabase'
import { sortClasses, type ClassItem } from './classes'
import { drawingIndex, type Aspetto } from './tinte'


/** Classi visibili a chi ha fatto il login (RLS), con gli iscritti. */
export async function loadClasses(): Promise<{ classes: ClassItem[]; error: boolean }> {
  const res = await supabase
    .from('classes')
    .select('id, name, scenario_id, course_id, trainer_id, created_at, archived_at, browser_training, cover_tint, cover_drawing, cover_image, cover_position, class_members(participant_id)')
  const classes = (res.data ?? []).map((c) => ({
    id: c.id,
    name: c.name,
    scenario_id: c.scenario_id,
    course_id: c.course_id,
    trainer_id: c.trainer_id,
    created_at: c.created_at,
    archived_at: c.archived_at,
    browser_training: c.browser_training,
    cover_tint: c.cover_tint,
    cover_drawing: c.cover_drawing,
    cover_image: c.cover_image,
    cover_position: c.cover_position,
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
  /** Id scelto prima di salvare, così la copertina mostrata nel pop-up è quella vera. */
  id?: string,
  /** Colore e disegno scelti nel pop-up (punto 4); senza, il database ne sceglie uno a caso. */
  look?: Aspetto,
): Promise<string | null> {
  const cover = look ? { cover_tint: look.tinta, cover_drawing: drawingIndex(look.disegno) } : {}
  const { data, error } = await supabase
    .from('classes')
    .insert({ ...(id ? { id } : {}), trainer_id: trainerId, name: name.trim(), scenario_id: scenarioId, course_id: courseId, ...cover })
    .select('id')
    .single()
  return error || !data ? null : data.id
}

/** Cambia colore e disegno della copertina (punto 4): solo il formatore della classe (RF-22). */
export async function saveClassLook(classId: string, look: Aspetto): Promise<boolean> {
  const { data, error } = await supabase
    .from('classes')
    .update({ cover_tint: look.tinta, cover_drawing: drawingIndex(look.disegno) })
    .eq('id', classId)
    .select('id')
  return !error && (data ?? []).length === 1
}

export async function addMember(classId: string, participantId: string): Promise<boolean> {
  const { error } = await supabase.from('class_members').insert({ class_id: classId, participant_id: participantId })
  return !error
}

export async function removeMember(classId: string, participantId: string): Promise<boolean> {
  // Senza permesso il database non dà errore ma non toglie nessuno: si controlla la riga tolta.
  const { data, error } = await supabase
    .from('class_members')
    .delete()
    .eq('class_id', classId)
    .eq('participant_id', participantId)
    .select('participant_id')
  return !error && (data ?? []).length === 1
}

/**
 * Indirizzo della versione browser dello scenario (RF-47); null se non è pubblicata. Lo studente la
 * riceve solo se una sua classe ha l'allenamento acceso (RLS, migrazione 27).
 */
export async function loadBrowserBuild(scenarioId: string): Promise<string | null> {
  const { data } = await supabase.from('browser_builds').select('url').eq('scenario_id', scenarioId).maybeSingle()
  return data?.url ?? null
}

/** Accende o spegne l'allenamento per tutta la classe: solo il formatore principale (RF-47). */
export async function setBrowserTraining(classId: string, on: boolean): Promise<boolean> {
  const { data, error } = await supabase.from('classes').update({ browser_training: on }).eq('id', classId).select('id')
  return !error && (data ?? []).length === 1
}

/** Colleghi dello stesso ente che il formatore principale può aggiungere (RF-46). */
export async function loadTrainerCandidates(classId: string): Promise<{ id: string; name: string }[] | null> {
  const { data, error } = await supabase.rpc('class_trainer_candidates', { p_class_id: classId })
  return error ? null : (data ?? []).map((t) => ({ id: t.id, name: t.display_name?.trim() || 'Formatore senza nome' }))
}

export async function addTrainer(classId: string, trainerId: string): Promise<boolean> {
  const { error } = await supabase.from('class_trainers').insert({ class_id: classId, trainer_id: trainerId })
  return !error
}

/** Il principale toglie un collega, oppure il collega esce da solo (RF-46). */
export async function removeTrainer(classId: string, trainerId: string): Promise<boolean> {
  const { data, error } = await supabase
    .from('class_trainers')
    .delete()
    .eq('class_id', classId)
    .eq('trainer_id', trainerId)
    .select('trainer_id')
  return !error && (data ?? []).length === 1
}

/**
 * Elimina una classe archiviata (punto 2, RF-31): spariscono iscrizioni e incontri, le sessioni
 * restano senza classe. Il database elimina solo le classi archiviate del formatore (RF-22).
 */
export async function deleteClass(classId: string): Promise<boolean> {
  // L'immagine del banner si cancella prima: Storage non lo fa da solo (migrazione 22).
  const cover = await supabase.from('classes').select('cover_image').eq('id', classId).maybeSingle()
  if (cover.data?.cover_image) await supabase.storage.from('copertine').remove([cover.data.cover_image])
  const { data, error } = await supabase.from('classes').delete().eq('id', classId).select('id')
  return !error && (data ?? []).length === 1
}

export async function setArchived(classId: string, archived: boolean): Promise<boolean> {
  const { error } = await supabase
    .from('classes')
    .update({ archived_at: archived ? new Date().toISOString() : null })
    .eq('id', classId)
  return !error
}
