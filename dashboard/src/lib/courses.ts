// Corsi per livello, quiz d'ingresso e incontri della classe (RF-32, RF-33, RF-34).
// Funzioni pure, testate in courses.test.ts. Il corso è un JSON nel database (tabella
// courses): dice quali lezioni del materiale si fanno, prima o dopo l'aula, le domande del
// quiz d'ingresso e i moduli VR. La dashboard non contiene testi dei corsi (RNF-14).
import type { Lesson, Question, StudyMaterial } from './study'

export type CoursePhase = 'prima' | 'dopo'

export interface EntryQuestion extends Question {
  /** Id della lezione del corso di cui parla la domanda (serve per gli argomenti deboli). */
  topic: string
}

export interface VrModule {
  label: string
  description: string
  scenarioId: string | null
  /** Situazioni dello scenario previste dal modulo (RF-39); null = tutte. */
  situations: string[] | null
}

export interface CourseModel {
  courseId: string
  version: string
  title: string
  level: number | null
  hours: number | null
  scenarioId: string
  description: string
  lessons: { id: string; phase: CoursePhase }[]
  entryQuiz: EntryQuestion[]
  vrModules: VrModule[]
}

type Obj = Record<string, unknown>
const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v)
const text = (v: unknown): string => (typeof v === 'string' ? v : '')
const num = (v: unknown): number | null => (typeof v === 'number' ? v : null)

function parseEntryQuestion(v: unknown, i: number): EntryQuestion | null {
  if (!isObj(v)) return null
  const options = Array.isArray(v.options) ? v.options.filter((o): o is string => typeof o === 'string') : []
  const answer = num(v.answer) ?? -1
  if (!text(v.text) || options.length < 2 || answer < 0 || answer >= options.length) return null
  return {
    id: text(v.id) || `ingresso-${i + 1}`,
    text: text(v.text),
    options,
    answer,
    explanation: text(v.explanation),
    topic: text(v.topic),
  }
}

/** JSON del corso → oggetto tipizzato. Null se mancano id, scenario o lezioni. */
export function parseCourse(content: unknown): CourseModel | null {
  if (!isObj(content) || !text(content.courseId) || !text(content.scenarioId)) return null
  const lessons = Array.isArray(content.lessons)
    ? content.lessons
        .filter(isObj)
        .filter((l) => text(l.id))
        .map((l) => ({ id: text(l.id), phase: (l.phase === 'dopo' ? 'dopo' : 'prima') as CoursePhase }))
    : []
  if (lessons.length === 0) return null
  const entryQuiz = Array.isArray(content.entryQuiz)
    ? content.entryQuiz.map(parseEntryQuestion).filter((q): q is EntryQuestion => q !== null)
    : []
  const vrModules = Array.isArray(content.vrModules)
    ? content.vrModules
        .filter(isObj)
        .filter((m) => text(m.label))
        .map((m) => ({
          label: text(m.label),
          description: text(m.description),
          scenarioId: text(m.scenarioId) || null,
          situations: Array.isArray(m.situations) ? m.situations.filter((x): x is string => typeof x === 'string') : null,
        }))
    : []
  return {
    courseId: text(content.courseId),
    version: text(content.version),
    title: text(content.title) || text(content.courseId),
    level: num(content.level),
    hours: num(content.hours),
    scenarioId: text(content.scenarioId),
    description: text(content.description),
    lessons,
    entryQuiz,
    vrModules,
  }
}

/** "Livello 2 · 8 ore" — per le carte e il modulo di creazione. */
export function courseMeta(c: CourseModel): string {
  return [c.level !== null ? `Livello ${c.level}` : '', c.hours !== null ? `${c.hours} ${c.hours === 1 ? 'ora' : 'ore'}` : '']
    .filter(Boolean)
    .join(' · ')
}

/**
 * Il materiale dello scenario ristretto alle lezioni del corso, nell'ordine del corso e con
 * la fase del corso ("prima" o "dopo"). Così riepiloghi, ripasso e pagine delle lezioni
 * funzionano uguali con o senza corso. Le lezioni del corso che il materiale non ha più
 * vengono saltate.
 */
export function materialForCourse(material: StudyMaterial, course: CourseModel | null): StudyMaterial {
  if (!course) return material
  const byId = new Map(material.lessons.map((l) => [l.id, l] as const))
  const lessons: Lesson[] = []
  for (const cl of course.lessons) {
    const l = byId.get(cl.id)
    if (l) lessons.push({ ...l, phase: cl.phase })
  }
  return { ...material, title: course.title, lessons }
}

export interface EntryQuizRow {
  participant_id: string
  course_id: string
  answers: unknown
  correct_answers: number
  total_questions: number
  completed_at: string
}

export interface WeakTopic {
  lessonId: string
  title: string
  /** Risposte sbagliate (o mancanti) sulle domande di questo argomento. */
  wrong: number
  /** Risposte date in tutto sull'argomento. */
  total: number
}

/**
 * Argomenti deboli della classe (RF-33): per ogni lezione del corso, quante risposte del
 * quiz d'ingresso sono sbagliate. Solo argomenti con almeno un errore, dal peggiore.
 * Le righe di altri corsi o di studenti fuori dalla classe vanno filtrate prima.
 */
export function weakTopics(course: CourseModel, rows: EntryQuizRow[], material: StudyMaterial | null): WeakTopic[] {
  const titles = new Map((material?.lessons ?? []).map((l) => [l.id, l.title] as const))
  const acc = new Map<string, { wrong: number; total: number; order: number }>()
  course.lessons.forEach((l, order) => acc.set(l.id, { wrong: 0, total: 0, order }))
  for (const r of rows) {
    if (r.course_id !== course.courseId || !Array.isArray(r.answers)) continue
    const answers = r.answers as unknown[]
    course.entryQuiz.forEach((q, i) => {
      const t = acc.get(q.topic)
      if (!t) return
      t.total++
      if (answers[i] !== q.answer) t.wrong++
    })
  }
  return [...acc.entries()]
    .filter(([, t]) => t.wrong > 0)
    .sort(([, a], [, b]) => b.wrong / b.total - a.wrong / a.total || b.wrong - a.wrong || a.order - b.order)
    .map(([lessonId, t]) => ({ lessonId, title: titles.get(lessonId) ?? lessonId, wrong: t.wrong, total: t.total }))
}

/** Argomenti sbagliati da uno studente nel quiz d'ingresso: id delle lezioni, senza ripetizioni. */
export function missedTopics(course: CourseModel, answers: unknown): string[] {
  if (!Array.isArray(answers)) return []
  const out: string[] = []
  course.entryQuiz.forEach((q, i) => {
    if (answers[i] !== q.answer && q.topic && !out.includes(q.topic)) out.push(q.topic)
  })
  return out
}

// ---------------------------------------------------------------------------
// Incontri (RF-34)
// ---------------------------------------------------------------------------

export type MeetingKind = 'corso' | 'teoria' | 'pratica' | 'simulazioni' | 'esame'

export const MEETING_KINDS: { value: MeetingKind; label: string }[] = [
  { value: 'corso', label: 'Lezione in aula' },
  { value: 'teoria', label: 'Teoria' },
  { value: 'pratica', label: 'Pratica' },
  { value: 'simulazioni', label: 'Ripasso e simulazioni' },
  { value: 'esame', label: 'Esame' },
]

export function meetingKindLabel(kind: string): string {
  return MEETING_KINDS.find((k) => k.value === kind)?.label ?? 'Incontro'
}

export interface Meeting {
  id: string
  class_id: string
  starts_at: string
  place: string
  kind: string
  note: string | null
}

/** Incontri ordinati per data e divisi tra passati e prossimi rispetto a `now`. */
export function splitMeetings<T extends { starts_at: string }>(meetings: T[], now: Date): { past: T[]; next: T[] } {
  const sorted = [...meetings].sort((a, b) => a.starts_at.localeCompare(b.starts_at))
  // Un incontro resta "prossimo" per tutto il giorno in cui si tiene.
  const today = new Date(now)
  today.setHours(0, 0, 0, 0)
  return {
    past: sorted.filter((m) => new Date(m.starts_at) < today),
    next: sorted.filter((m) => new Date(m.starts_at) >= today),
  }
}

// ---------------------------------------------------------------------------
// Percorso a tappe dello studente (RF-32, RF-33, RF-34)
// ---------------------------------------------------------------------------

export type StageId = 'prima' | 'aula' | 'dopo'
export type StageState = 'fatta' | 'adesso' | 'poi'

export interface Stage {
  id: StageId
  title: string
  state: StageState
  /** Una riga che dice a che punto è lo studente. */
  summary: string
}

export interface PathInput {
  /** Il corso ha un quiz d'ingresso. */
  hasQuiz: boolean
  quizDone: boolean
  /** Lezioni "prima" ancora da fare. */
  missingBefore: number
  meetings: { starts_at: string }[]
  /** Simulazioni concluse nella classe. */
  finishedAttempts: number
  passed: boolean
  /** Lezioni "dopo" e di ripasso ancora da fare. */
  missingAfter: number
  now: Date
}

/**
 * Le tre tappe del corso: Prima (quiz d'ingresso e lezioni a casa), In aula (incontri e
 * simulazione), Dopo (ripasso). Una sola tappa è "adesso": la prima non finita.
 */
export function coursePath(p: PathInput): Stage[] {
  const { past, next } = splitMeetings(p.meetings, p.now)
  const beforeDone = (!p.hasQuiz || p.quizDone) && p.missingBefore === 0
  const classDone = p.passed || (p.meetings.length > 0 && next.length === 0 && p.finishedAttempts > 0)
  const afterDone = classDone && p.missingAfter === 0

  const beforeParts: string[] = []
  if (p.hasQuiz) beforeParts.push(p.quizDone ? 'Quiz d’ingresso fatto' : 'Quiz d’ingresso da fare')
  beforeParts.push(p.missingBefore === 0 ? 'lezioni finite' : `${p.missingBefore} ${p.missingBefore === 1 ? 'lezione' : 'lezioni'} da fare`)

  let classSummary: string
  if (p.passed) classSummary = 'Simulazione superata'
  else if (p.finishedAttempts > 0) classSummary = 'Simulazione fatta, non ancora superata'
  else if (next.length > 0) classSummary = `${next.length === 1 ? 'Un incontro in programma' : `${next.length} incontri in programma`}`
  else if (past.length > 0) classSummary = 'Incontri passati, simulazione non registrata'
  else classSummary = 'Date ancora da fissare'

  const afterSummary = !classDone
    ? 'Dopo l’aula: ripasso degli errori'
    : p.missingAfter === 0
      ? 'Niente da ripassare'
      : `${p.missingAfter} ${p.missingAfter === 1 ? 'lezione' : 'lezioni'} da ripassare`

  const states: StageState[] = []
  let current = false
  for (const done of [beforeDone, classDone, afterDone]) {
    if (done) states.push('fatta')
    else if (!current) {
      states.push('adesso')
      current = true
    } else states.push('poi')
  }
  const first = beforeParts.join(', ')
  return [
    { id: 'prima', title: 'Prima', state: states[0], summary: first.charAt(0).toUpperCase() + first.slice(1) },
    { id: 'aula', title: 'In aula', state: states[1], summary: classSummary },
    { id: 'dopo', title: 'Dopo', state: states[2], summary: afterSummary },
  ]
}

/**
 * Situazioni che il corso prevede per uno scenario (RF-39): unione dei moduli VR di quello scenario.
 * null = il corso non le limita (nessun modulo le elenca, o nessun corso). Come course_situations nel DB.
 */
export function courseSituationIds(course: CourseModel | undefined, scenarioId: string): string[] | null {
  if (!course) return null
  const ids = course.vrModules.filter((m) => m.scenarioId === scenarioId).flatMap((m) => m.situations ?? [])
  return ids.length > 0 ? [...new Set(ids)] : null
}
