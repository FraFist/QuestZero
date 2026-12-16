// Dati della classe condivisi tra la pagina della classe e le sue sotto-schede (RF-31).
import { useOutletContext } from 'react-router'
import type { ProgressRow, StudyMaterial } from '../../../lib/study'
import type { AttemptOverview } from '../../../lib/results'
import type { SessionStatus } from '../../../lib/sessions'
import type { CourseModel, EntryQuizRow, Meeting } from '../../../lib/courses'

export interface ClassData {
  cls: { id: string; name: string; scenario_id: string; course_id: string | null; trainer_id: string; archived_at: string | null; created_at: string }
  scenarioName: string
  trainerName: string
  members: { id: string; code: string; addedAt: string }[]
  /** Studenti del formatore non ancora iscritti (per il menu "Aggiungi"). */
  others: { id: string; code: string }[]
  /** Corso della classe (RF-32), null per le classi solo con lo scenario. */
  course: CourseModel | null
  /** Materiale dello scenario, già ristretto alle lezioni del corso se c'è. */
  material: StudyMaterial | null
  /** Incontri in aula (RF-34), dal primo. */
  meetings: Meeting[]
  /** Quiz d'ingresso degli iscritti per il corso della classe (RF-33). */
  entryQuiz: EntryQuizRow[]
  progress: ProgressRow[]
  /** Tentativi fatti nella classe, dal più vecchio. */
  attempts: AttemptOverview[]
  /** Sessioni della classe, dalla più recente. */
  sessions: { id: string; status: SessionStatus; createdAt: string; participantCode: string }[]
}

export interface ClassContext {
  data: ClassData
  /** Solo il formatore della classe modifica. */
  canEdit: boolean
  reload: () => void
}

export function useClasse(): ClassContext {
  return useOutletContext<ClassContext>()
}
