// Lettura e scrittura di corsi, quiz d'ingresso e incontri (RF-32, RF-33, RF-34).
// La RLS decide cosa si vede: lo studente vede il proprio quiz e gli incontri delle sue
// classi, il formatore quelli delle sue classi e dei suoi studenti.
import { supabase } from './supabase'
import { parseCourse, type CourseModel, type EntryQuizRow, type Meeting, type MeetingKind } from './courses'

/** Ultima versione di ogni corso, già letta. */
export async function loadCourses(): Promise<{ courses: CourseModel[]; error: boolean }> {
  const res = await supabase.from('courses_latest').select('course_id, content').order('course_id')
  const courses = (res.data ?? []).map((r) => parseCourse(r.content)).filter((c): c is CourseModel => c !== null)
  return { courses, error: Boolean(res.error) }
}

/** Quiz d'ingresso; `error` se non sono arrivati, da non confondere con "nessun quiz". */
export async function leggiQuiz(participantIds?: string[]): Promise<{ data: EntryQuizRow[]; error: boolean }> {
  let q = supabase
    .from('entry_quiz_results')
    .select('participant_id, course_id, answers, correct_answers, total_questions, completed_at')
  if (participantIds) {
    if (participantIds.length === 0) return { data: [], error: false }
    q = q.in('participant_id', participantIds)
  }
  const res = await q
  return { data: res.data ?? [], error: Boolean(res.error) }
}

export async function loadEntryQuiz(participantIds?: string[]): Promise<EntryQuizRow[]> {
  return (await leggiQuiz(participantIds)).data
}

/** Lo studente salva il quiz d'ingresso; le risposte giuste le conta il database. */
export async function saveEntryQuiz(participantId: string, course: CourseModel, answers: number[]): Promise<boolean> {
  const res = await supabase.from('entry_quiz_results').upsert(
    { participant_id: participantId, course_id: course.courseId, course_version: course.version, answers },
    { onConflict: 'participant_id,course_id' },
  )
  return !res.error
}

/** Incontri delle classi; `error` se non sono arrivati, da non confondere con "nessun incontro". */
export async function leggiIncontri(classIds: string[]): Promise<{ data: Meeting[]; error: boolean }> {
  if (classIds.length === 0) return { data: [], error: false }
  const res = await supabase
    .from('class_meetings')
    .select('id, class_id, starts_at, place, kind, note')
    .in('class_id', classIds)
    .order('starts_at')
  return { data: res.data ?? [], error: Boolean(res.error) }
}

export async function loadMeetings(classIds: string[]): Promise<Meeting[]> {
  return (await leggiIncontri(classIds)).data
}

export async function addMeeting(
  classId: string,
  m: { startsAt: string; place: string; kind: MeetingKind; note: string },
): Promise<boolean> {
  const res = await supabase.from('class_meetings').insert({
    class_id: classId,
    starts_at: m.startsAt,
    place: m.place.trim(),
    kind: m.kind,
    note: m.note.trim() || null,
  })
  return !res.error
}

export async function deleteMeeting(id: string): Promise<boolean> {
  const res = await supabase.from('class_meetings').delete().eq('id', id)
  return !res.error
}

/** Il formatore modifica un incontro dal Calendario (RF-41); la RLS lo permette solo sulle sue classi. */
export async function updateMeeting(
  id: string,
  m: { classId: string; startsAt: string; place: string; kind: MeetingKind; note: string },
): Promise<boolean> {
  const res = await supabase
    .from('class_meetings')
    .update({ class_id: m.classId, starts_at: m.startsAt, place: m.place.trim(), kind: m.kind, note: m.note.trim() || null })
    .eq('id', id)
    .select('id')
  return !res.error && (res.data?.length ?? 0) === 1
}
