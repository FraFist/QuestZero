// Enti (RF-36): regole pure, testate in ente.test.ts.
// Un ente raggruppa i propri formatori; studenti, classi e sessioni stanno nell'ente del loro
// formatore. L'amministratore sceglie in alto quale ente guardare.

/** Valore del filtro: tutti gli enti. */
export const ALL_ORGS = ''
/** Valore del filtro: formatori senza ente. */
export const NO_ORG = 'senza-ente'
export const ENTE_STORAGE_KEY = 'questzero-ente'

export interface Organization {
  id: string
  name: string
  /** Corsi offerti; vuoto = nessuna scelta, il formatore vede tutti i corsi. */
  courseIds: string[]
}

/** Vero se il formatore rientra nell'ente scelto nel filtro. */
export function trainerInScope(
  trainerId: string | null | undefined,
  selected: string,
  trainerOrgs: ReadonlyMap<string, string | null>,
): boolean {
  if (selected === ALL_ORGS) return true
  if (!trainerId) return false
  const org = trainerOrgs.get(trainerId) ?? null
  return selected === NO_ORG ? org === null : org === selected
}

/** Il filtro salvato vale solo se l'ente esiste ancora. */
export function validSelection(saved: string | null, orgs: Organization[]): string {
  if (!saved) return ALL_ORGS
  if (saved === NO_ORG || orgs.some((o) => o.id === saved)) return saved
  return ALL_ORGS
}

/** Controllo del nome prima del salvataggio (stesse regole del database: 1–80 caratteri, unico). */
export function validateOrgName(name: string, orgs: Organization[], selfId?: string): string | null {
  const n = name.trim()
  if (!n) return 'Scrivi il nome dell\'ente, per esempio Poliba.'
  if (n.length > 80) return 'Al massimo 80 caratteri.'
  if (orgs.some((o) => o.id !== selfId && o.name.trim().toLowerCase() === n.toLowerCase())) {
    return 'Esiste già un ente con questo nome.'
  }
  return null
}

/** Corsi che il formatore può scegliere: quelli dell'ente, oppure tutti se l'ente non ha scelto. */
export function coursesForOrg<T extends { courseId: string }>(courses: T[], offered: string[]): T[] {
  if (offered.length === 0) return courses
  return courses.filter((c) => offered.includes(c.courseId))
}
