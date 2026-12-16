// Dati della classe condivisi tra la pagina della classe e le sue sotto-schede (RF-31).
import { useOutletContext } from 'react-router'
import type { ProgressRow, StudyMaterial } from '../../../lib/study'
import type { AttemptOverview } from '../../../lib/results'
import type { SessionStatus } from '../../../lib/sessions'

export interface ClassData {
  cls: { id: string; name: string; scenario_id: string; trainer_id: string; archived_at: string | null; created_at: string }
  scenarioName: string
  trainerName: string
  members: { id: string; code: string; addedAt: string }[]
  /** Studenti del formatore non ancora iscritti (per il menu "Aggiungi"). */
  others: { id: string; code: string }[]
  material: StudyMaterial | null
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
