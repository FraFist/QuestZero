// Dati della classe dello studente condivisi tra la pagina e le sue schede (RF-21, RF-24, RF-25).
import { useOutletContext } from 'react-router'
import type { Course } from '../../lib/navigation'
import type { ProgressRow, StudyMaterial } from '../../lib/study'
import type { AttemptError, AttemptOverview } from '../../lib/results'
import type { Aiuto } from '../../lib/guida'
import type { CourseModel, EntryQuizRow, Meeting } from '../../lib/courses'
import type { Annuncio } from '../../lib/annunci'

export interface CourseContext {
  course: Course
  base: string
  /** Corso della classe (RF-32), null se la classe ha solo lo scenario. */
  model: CourseModel | null
  /** Materiale dello scenario, già ristretto alle lezioni del corso se c'è. */
  material: StudyMaterial | null
  /** Allenamento nel browser (RF-47): indirizzo, solo se è pubblicato e acceso in questa classe. */
  browserUrl: string | null
  /** Incontri in aula della classe (RF-34). */
  meetings: Meeting[]
  /** Incontri non arrivati: non è come non averne. */
  meetingsError: boolean
  /** Annunci del formatore nella bacheca della classe (RF-42). */
  /** null = non caricati. */
  posts: Annuncio[] | null
  /** Il quiz d'ingresso fatto dallo studente per questo corso (RF-33), se l'ha fatto. */
  quiz: EntryQuizRow | null
  /** Ricarica i dati (dopo il quiz d'ingresso). */
  reload: () => void
  progress: ProgressRow[]
  /** Tentativi del corso, dal più recente. */
  attempts: AttemptOverview[]
  /** Nome del formatore della classe (migrazione 23); null fuori dalle classi o se manca. */
  trainerName: string | null
  /** Errori di tutti i tentativi del corso. */
  errors: AttemptError[]
  /** Aiuti ricevuti nelle partite guidate del corso (RF-50). */
  helps: Aiuto[]
}

export function useCorso(): CourseContext {
  return useOutletContext<CourseContext>()
}
