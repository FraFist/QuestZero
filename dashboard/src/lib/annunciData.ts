// Lettura e scrittura degli annunci (RF-42, migrazione 21). Chi può fare cosa lo decide il
// database: scrive ed elimina solo il formatore della classe, leggono anche gli iscritti.
import { supabase } from './supabase'
import type { Annuncio, TipoAnnuncio } from './annunci'
import type { MeetingKind } from './courses'

/** Annunci della classe; null se non sono arrivati, da non confondere con "nessun annuncio". */
export async function loadPosts(classId: string): Promise<Annuncio[] | null> {
  const { data, error } = await supabase
    .from('class_posts')
    .select('id, kind, body, meeting_id, lesson_id, created_at, author:profiles!class_posts_author_id_fkey(display_name)')
    .eq('class_id', classId)
    .order('created_at', { ascending: false })
  if (error) return null
  return data.map((p) => ({
    id: p.id,
    kind: p.kind as TipoAnnuncio,
    body: p.body,
    meetingId: p.meeting_id,
    lessonId: p.lesson_id,
    createdAt: p.created_at,
    author: p.author?.display_name?.trim() || null,
  }))
}

/** Avviso o lezione consigliata. true se pubblicato. */
export async function publishPost(
  classId: string,
  p: { kind: 'avviso'; body: string } | { kind: 'lezione'; lessonId: string; body: string },
): Promise<boolean> {
  const body = p.body.trim() || null
  const { error } = await supabase
    .from('class_posts')
    .insert({ class_id: classId, kind: p.kind, body, lesson_id: p.kind === 'lezione' ? p.lessonId : null })
  return !error
}

/** Nuovo incontro con il suo annuncio, insieme (funzione create_meeting_post). */
export async function publishMeeting(
  classId: string,
  m: { startsAt: string; place: string; kind: MeetingKind; note: string },
): Promise<boolean> {
  const { error } = await supabase.rpc('create_meeting_post', {
    p_class_id: classId,
    p_starts_at: m.startsAt,
    p_place: m.place.trim(),
    p_kind: m.kind,
    p_note: m.note.trim(),
  })
  return !error
}

/** Elimina l'annuncio; per un incontro il database elimina anche l'incontro. */
export async function deletePost(id: string): Promise<boolean> {
  const { data, error } = await supabase.from('class_posts').delete().eq('id', id).select('id')
  return !error && (data ?? []).length === 1
}
