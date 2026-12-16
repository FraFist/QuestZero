// Lettura e scrittura degli enti (RF-36). La RLS decide cosa si vede: l'amministratore tutti
// gli enti, formatore e studente solo il proprio. Solo l'amministratore li modifica.
import { supabase } from './supabase'
import type { Organization } from './ente'

export async function loadOrganizations(): Promise<{ orgs: Organization[]; error: boolean }> {
  const [o, c] = await Promise.all([
    supabase.from('organizations').select('id, name').order('name'),
    supabase.from('organization_courses').select('organization_id, course_id'),
  ])
  const orgs = (o.data ?? []).map((row) => ({
    id: row.id,
    name: row.name,
    courseIds: (c.data ?? []).filter((x) => x.organization_id === row.id).map((x) => x.course_id).sort(),
  }))
  return { orgs, error: Boolean(o.error || c.error) }
}

/** Ente di ogni formatore (null = senza ente). */
export async function loadTrainerOrgs(): Promise<Map<string, string | null>> {
  const res = await supabase.from('profiles').select('id, organization_id').eq('role', 'trainer')
  return new Map((res.data ?? []).map((p) => [p.id, p.organization_id]))
}

export async function createOrganization(name: string, courseIds: string[]): Promise<{ id: string | null; error: string | null }> {
  const res = await supabase.from('organizations').insert({ name: name.trim() }).select('id').single()
  if (res.error || !res.data) {
    return { id: null, error: res.error?.code === '23505' ? 'Esiste già un ente con questo nome.' : 'Ente non creato: riprova.' }
  }
  if (courseIds.length) {
    const c = await supabase
      .from('organization_courses')
      .insert(courseIds.map((course_id) => ({ organization_id: res.data.id, course_id })))
    if (c.error) return { id: res.data.id, error: 'Ente creato, ma i corsi non sono stati salvati: riprova.' }
  }
  return { id: res.data.id, error: null }
}

export async function renameOrganization(id: string, name: string): Promise<string | null> {
  const res = await supabase.from('organizations').update({ name: name.trim() }).eq('id', id)
  if (!res.error) return null
  return res.error.code === '23505' ? 'Esiste già un ente con questo nome.' : 'Nome non salvato: riprova.'
}

export async function setOrganizationCourse(orgId: string, courseId: string, offered: boolean): Promise<boolean> {
  const res = offered
    ? await supabase.from('organization_courses').insert({ organization_id: orgId, course_id: courseId })
    : await supabase.from('organization_courses').delete().eq('organization_id', orgId).eq('course_id', courseId)
  return !res.error
}

/** Si cancella solo un ente senza formatori (il database lo impedisce comunque). */
export async function deleteOrganization(id: string): Promise<boolean> {
  const res = await supabase.from('organizations').delete().eq('id', id)
  return !res.error
}

export async function setTrainerOrganization(trainerId: string, orgId: string | null): Promise<boolean> {
  const res = await supabase.from('profiles').update({ organization_id: orgId }).eq('id', trainerId)
  return !res.error
}
