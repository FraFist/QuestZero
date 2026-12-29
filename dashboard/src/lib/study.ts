// Area di studio del partecipante (RF-24, RF-25, RF-26): lezioni e domande di autoverifica.
// Funzioni pure, testate in study.test.ts. Il materiale è un JSON nel database
// (tabella study_materials): la dashboard non contiene testi dello scenario (RNF-14) e
// tollera campi mancanti, come per il catalogo.

export type LessonPhase = 'prima' | 'dopo' | 'approfondimento'

export interface LessonSection {
  heading: string
  text: string
}

export interface Question {
  id: string
  text: string
  options: string[]
  /** Indice dell'opzione giusta. */
  answer: number
  explanation: string
}

export interface Lesson {
  id: string
  title: string
  phase: LessonPhase
  minutes: number | null
  /** Una frase su cosa insegna la lezione; facoltativa, se manca non si scrive niente. */
  description?: string | null
  /** Copertina della lezione: file del sito ("/lezioni/x.svg") o indirizzo https; facoltativa. */
  image?: string | null
  sections: LessonSection[]
  errorCodes: string[]
  zoneIds: string[]
  questions: Question[]
}

export interface StudyMaterial {
  scenarioId: string
  version: string
  title: string
  lessons: Lesson[]
}

export const PHASE_LABELS: Record<LessonPhase, string> = {
  prima: 'Prima del visore',
  dopo: 'Dopo il corso',
  approfondimento: 'Approfondimento',
}

/** Ordine dei gruppi di lezioni nelle pagine. "dopo" c'è solo nelle classi con un corso (RF-32). */
export const PHASE_ORDER: LessonPhase[] = ['prima', 'dopo', 'approfondimento']

type Obj = Record<string, unknown>
const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v)
const text = (v: unknown): string => (typeof v === 'string' ? v : '')
const strings = (v: unknown): string[] => (Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string') : [])

function parseQuestion(v: unknown, i: number): Question | null {
  if (!isObj(v)) return null
  const options = strings(v.options)
  const answer = typeof v.answer === 'number' ? v.answer : -1
  if (!text(v.text) || options.length < 2 || answer < 0 || answer >= options.length) return null
  return { id: text(v.id) || `domanda-${i + 1}`, text: text(v.text), options, answer, explanation: text(v.explanation) }
}

function parseLesson(v: unknown): Lesson | null {
  if (!isObj(v) || !text(v.id) || !text(v.title)) return null
  const sections = Array.isArray(v.sections)
    ? v.sections.filter(isObj).map((s) => ({ heading: text(s.heading), text: text(s.text) }))
    : []
  const questions = Array.isArray(v.questions)
    ? v.questions.map(parseQuestion).filter((q): q is Question => q !== null)
    : []
  return {
    id: text(v.id),
    title: text(v.title),
    phase: v.phase === 'approfondimento' ? 'approfondimento' : 'prima',
    minutes: typeof v.minutes === 'number' ? v.minutes : null,
    description: typeof v.description === 'string' && v.description.trim() ? v.description.trim() : null,
    image: typeof v.image === 'string' && /^(\/(?!\/)|https:\/\/)/.test(v.image) ? v.image : null,
    sections,
    errorCodes: strings(v.errorCodes),
    zoneIds: strings(v.zoneIds),
    questions,
  }
}

/** JSON del materiale → oggetto tipizzato. Null se non c'è nemmeno una lezione leggibile. */
export function parseMaterial(content: unknown): StudyMaterial | null {
  if (!isObj(content)) return null
  const lessons = Array.isArray(content.lessons)
    ? content.lessons.map(parseLesson).filter((l): l is Lesson => l !== null)
    : []
  if (lessons.length === 0) return null
  return {
    scenarioId: text(content.scenarioId),
    version: text(content.version),
    title: text(content.title) || 'Materiale di studio',
    lessons,
  }
}

/** Risposte giuste: `answers[i]` è l'opzione scelta per la domanda i (null = non risposta). */
export function scoreAnswers(questions: Question[], answers: (number | null)[]): number {
  return questions.reduce((n, q, i) => n + (answers[i] === q.answer ? 1 : 0), 0)
}

export interface ProgressRow {
  participant_id: string
  scenario_id: string
  lesson_id: string
  correct_answers: number
  total_questions: number
  completed_at: string
}

export interface StudySummary {
  /** Lezioni completate tra quelle del materiale attuale. */
  completed: number
  lessons: number
  /** Lezioni "prima del visore" ancora da fare. */
  missingBefore: number
  correct: number
  questions: number
  /** Prima lezione non ancora completata, in ordine. */
  next: Lesson | null
}

/** Avanzamento di un partecipante su un materiale (RF-24, RF-26). Righe di altri scenari ignorate. */
export function summarizeStudy(material: StudyMaterial, rows: ProgressRow[]): StudySummary {
  const done = new Map(
    rows.filter((r) => r.scenario_id === material.scenarioId).map((r) => [r.lesson_id, r] as const),
  )
  const s: StudySummary = { completed: 0, lessons: material.lessons.length, missingBefore: 0, correct: 0, questions: 0, next: null }
  for (const l of material.lessons) {
    const r = done.get(l.id)
    if (r) {
      s.completed++
      s.correct += r.correct_answers
      s.questions += r.total_questions
    } else {
      if (l.phase === 'prima') s.missingBefore++
      s.next ??= l
    }
  }
  return s
}

/** "3 di 5 lezioni, 7 risposte giuste su 9" — per il formatore e per il report. */
export function studyLine(s: StudySummary): string {
  if (s.completed === 0) return 'Non ha ancora iniziato'
  const base = `${s.completed} di ${s.lessons} ${s.lessons === 1 ? 'lezione' : 'lezioni'}`
  return s.questions > 0 ? `${base}, ${s.correct} ${s.correct === 1 ? 'risposta giusta' : 'risposte giuste'} su ${s.questions}` : base
}

export interface ReviewItem {
  lesson: Lesson
  /** Errori e zone del tentativo collegati alla lezione, con etichetta. */
  reasons: string[]
}

export interface ErrorRef {
  kind: string | null
  code: string | null
  label: string | null
}

/**
 * Ripasso dopo un tentativo (RF-25): le lezioni collegate agli errori commessi, prima quelle
 * collegate a più errori. Un errore senza lezione collegata non produce nulla.
 */
export function lessonsForReview(material: StudyMaterial, errors: ErrorRef[]): ReviewItem[] {
  const items: (ReviewItem & { hits: number; order: number })[] = []
  material.lessons.forEach((lesson, order) => {
    const reasons: string[] = []
    let hits = 0
    for (const e of errors) {
      if (!e.code) continue
      const linked = e.kind === 'zone' ? lesson.zoneIds.includes(e.code) : lesson.errorCodes.includes(e.code)
      if (!linked) continue
      hits++
      const label = e.label ?? e.code
      if (!reasons.includes(label)) reasons.push(label)
    }
    if (hits > 0) items.push({ lesson, reasons, hits, order })
  })
  return items
    .sort((a, b) => b.hits - a.hits || a.order - b.order)
    .map(({ lesson, reasons }) => ({ lesson, reasons }))
}

/** Riassunto breve per l'elenco degli studenti (RF-26): "3 di 5 lezioni" su tutti i materiali. */
export function studyShort(materials: StudyMaterial[], rows: ProgressRow[], participantId: string): string {
  const mine = rows.filter((r) => r.participant_id === participantId)
  let done = 0
  let total = 0
  for (const m of materials) {
    const s = summarizeStudy(m, mine)
    done += s.completed
    total += s.lessons
  }
  if (total === 0) return '—'
  return done === 0 ? 'Non iniziato' : `${done} di ${total} lezioni`
}

/**
 * Ripasso del corso (RF-25): lezioni collegate agli errori dell'ultimo tentativo concluso.
 * `attempts` dal più recente; null se non c'è materiale o nessun tentativo concluso.
 */
export function reviewFor(
  material: StudyMaterial | null,
  attempts: { attempt_id: string; ended_at: string | null; guided: boolean }[],
  errors: (ErrorRef & { attempt_id: string | null })[],
): { at: string; items: ReviewItem[] } | null {
  // Le partite guidate non hanno errori: valgono quelli dell'ultima prova fatta senza (RF-50).
  const last = attempts.find((a) => a.ended_at && !a.guided)
  if (!material || !last) return null
  return { at: last.ended_at ?? '', items: lessonsForReview(material, errors.filter((e) => e.attempt_id === last.attempt_id)) }
}
