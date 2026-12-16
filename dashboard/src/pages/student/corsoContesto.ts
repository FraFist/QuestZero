// Dati del corso condivisi tra la pagina del corso e le sue sotto-schede (RF-21, RF-24, RF-25).
import { useOutletContext } from 'react-router'
import type { Course } from '../../lib/navigation'
import type { ProgressRow, ReviewItem, StudyMaterial } from '../../lib/study'
import type { AttemptOverview, ErrorItem } from '../../lib/results'

export interface CourseContext {
  course: Course
  base: string
  material: StudyMaterial | null
  progress: ProgressRow[]
  /** Tentativi del corso, dal più recente. */
  attempts: AttemptOverview[]
  errors: Map<string, ErrorItem[]>
  review: { at: string; items: ReviewItem[] } | null
}

export function useCorso(): CourseContext {
  return useOutletContext<CourseContext>()
}
