// Schede della dashboard per ruolo e sotto-schede di classe e report. La classe è la "casa"
// del lavoro: il formatore la apre per studenti, sessioni, errori e riepilogo (RF-31);
// lo studente ci trova studio, ripasso e risultati dello stesso corso (RF-21, RF-24, RF-25).
// Funzioni pure, testate in navigation.test.ts.
import type { Outcome } from './results'
import { OUTCOME_LABELS } from './results'

import type { IconName } from './icons'

export interface MenuItem {
  to: string
  label: string
  /** Icona nel menu laterale (le schede interne non ne hanno). */
  icon?: IconName
  /** Altri percorsi in cui la voce resta evidenziata (es. dentro una classe dello studente). */
  also?: string[]
}

/** La voce del menu è quella della pagina attuale? */
export function isActive(item: MenuItem, pathname: string): boolean {
  const under = (base: string) => pathname === base || pathname.startsWith(base.endsWith('/') ? base : `${base}/`)
  if (item.to === '/' ? pathname === '/' : under(item.to)) return true
  return (item.also ?? []).some(under)
}

// Le classi sono la pagina iniziale, a carte, come in un'aula virtuale: si entra in una classe
// e lì dentro c'è tutto. Le altre voci servono per ciò che riguarda più classi; Sessioni raccoglie
// le sessioni VR di tutte le classi e la creazione di una nuova.
export const TRAINER_MENU: MenuItem[] = [
  { to: '/', label: 'Classi', icon: 'classi', also: ['/classi'] },
  { to: '/calendario', label: 'Calendario', icon: 'calendario' },
  { to: '/sessioni', label: 'Sessioni', icon: 'visore' },
  { to: '/studenti', label: 'Studenti', icon: 'studenti' },
  { to: '/report', label: 'Report', icon: 'report' },
]

export const ADMIN_MENU: MenuItem[] = [
  { to: '/', label: 'Classi', icon: 'classi', also: ['/classi'] },
  { to: '/sessioni', label: 'Sessioni', icon: 'visore' },
  { to: '/studenti', label: 'Studenti', icon: 'studenti' },
  { to: '/formatori', label: 'Formatori', icon: 'formatori' },
  { to: '/enti', label: 'Enti', icon: 'enti' },
  { to: '/report', label: 'Report', icon: 'report' },
]

/** Menu dello studente (docs/da-fare-studente.md, punto 2). */
export const STUDENT_MENU: MenuItem[] = [
  { to: '/', label: 'Classi', icon: 'classi', also: ['/classi', '/percorso', '/studio'] },
  { to: '/calendario', label: 'Calendario', icon: 'calendario' },
]

/** Schede della classe per il formatore e l'amministratore. */
export function classTabs(classId: string): MenuItem[] {
  const base = `/classi/${classId}`
  return [
    { to: base, label: 'Bacheca' },
    { to: `${base}/lezioni`, label: 'Lezioni' },
    { to: `${base}/persone`, label: 'Persone' },
    { to: `${base}/risultati`, label: 'Risultati' },
  ]
}

export const REPORT_TABS: MenuItem[] = [
  { to: '/report', label: 'Riepilogo' },
  { to: '/report/errori', label: 'Errori frequenti' },
]

/**
 * Indirizzo del corso dello studente: la sua classe, oppure lo scenario se non è in nessuna
 * classe (sessioni fatte prima delle classi, o sessioni di prova).
 */
export function courseBase(course: { classId: string | null; scenarioId: string }): string {
  return course.classId ? `/classi/${course.classId}` : `/percorso/${encodeURIComponent(course.scenarioId)}`
}

/** Schede del corso per lo studente. */
export function courseTabs(base: string): MenuItem[] {
  return [
    { to: base, label: 'Bacheca' },
    { to: `${base}/lezioni`, label: 'Lezioni' },
    { to: `${base}/risultati`, label: 'Risultati' },
  ]
}

/**
 * Ritorno dalla lezione: solo percorsi interni ("/classi/…"), mai indirizzi esterni
 * ("//sito" o "https:"), così un link manomesso non porta fuori dalla dashboard.
 */
export function safeBack(value: string | null, fallback = '/'): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.includes('\\')) return fallback
  return value
}

/**
 * Link a una lezione che ricorda la pagina del corso a cui tornare e, se c'è, il corso
 * (RF-32): così "lezione 2 di 7" e "Lezione successiva" seguono le lezioni del corso.
 */
export function lessonLink(scenarioId: string, lessonId: string, back: string, courseId?: string | null): string {
  const corso = courseId ? `&corso=${encodeURIComponent(courseId)}` : ''
  return `/studio/${encodeURIComponent(scenarioId)}/${encodeURIComponent(lessonId)}?da=${encodeURIComponent(back)}${corso}`
}

export interface CourseStatusInput {
  /** Lezioni "prima del visore" ancora da fare; null se il materiale non c'è. */
  missingBefore: number | null
  /** Esito dell'ultima simulazione nel corso; null se non l'ha ancora fatta. */
  lastOutcome: Outcome | null
  /** Lezioni da ripassare dopo l'ultima simulazione. */
  toReview: number
  /** Il corso ha un quiz d'ingresso non ancora fatto (RF-33). */
  quizToDo?: boolean
}

/** Frase di stato sulla carta del corso: cosa deve fare adesso lo studente. */
export function courseStatus(s: CourseStatusInput): { text: string; tone: 'azione' | 'ok' | 'neutro' } {
  if (s.lastOutcome && s.lastOutcome !== 'in-corso') {
    const outcome = `Ultima simulazione: ${OUTCOME_LABELS[s.lastOutcome].toLowerCase()}`
    if (s.toReview > 0) {
      return { text: `${outcome}. ${s.toReview} ${s.toReview === 1 ? 'lezione' : 'lezioni'} da ripassare.`, tone: 'azione' }
    }
    return { text: `${outcome}.`, tone: s.lastOutcome === 'superato' ? 'ok' : 'neutro' }
  }
  if (s.lastOutcome === 'in-corso') return { text: 'Simulazione in corso nel visore.', tone: 'neutro' }
  if (s.quizToDo) return { text: 'Quiz d’ingresso da fare, poi le lezioni.', tone: 'azione' }
  if (s.missingBefore === null) return { text: 'Il materiale di studio non è ancora pubblicato.', tone: 'neutro' }
  if (s.missingBefore > 0) {
    return {
      text: `${s.missingBefore} ${s.missingBefore === 1 ? 'lezione' : 'lezioni'} da fare prima del visore.`,
      tone: 'azione',
    }
  }
  return { text: 'Sei pronto per il visore.', tone: 'ok' }
}

export interface Course {
  /** null = senza classe (sessioni di prova o fatte prima delle classi). */
  classId: string | null
  scenarioId: string
  /** Nome della classe; null se senza classe (si mostra il nome dello scenario). */
  className: string | null
  /** Corso della classe (RF-32), se c'è. */
  courseId?: string
}

/**
 * I corsi dello studente: una voce per classe, più una voce "senza classe" per ogni scenario
 * con tentativi fuori dalle classi. Se non è in nessuna classe e non ha tentativi, una voce per
 * ogni materiale di studio pubblicato, così può comunque prepararsi.
 */
export function listCourses(
  classes: { id: string; name: string; scenario_id: string; archived_at: string | null; course_id?: string | null }[],
  attempts: { class_id: string | null; scenario_id: string | null }[],
  materialScenarios: string[],
): Course[] {
  const courses: Course[] = classes.map((c) => ({
    classId: c.id,
    scenarioId: c.scenario_id,
    className: c.name,
    ...(c.course_id ? { courseId: c.course_id } : {}),
  }))
  const loose = new Set<string>()
  for (const a of attempts) if (!a.class_id && a.scenario_id) loose.add(a.scenario_id)
  if (courses.length === 0 && loose.size === 0) for (const s of materialScenarios) loose.add(s)
  for (const s of [...loose].sort()) courses.push({ classId: null, scenarioId: s, className: null })
  return courses
}

/** I tentativi che appartengono al corso: della classe, oppure dello scenario fuori dalle classi. */
export function inCourse(course: Course, a: { class_id: string | null; scenario_id: string | null }): boolean {
  return course.classId ? a.class_id === course.classId : !a.class_id && a.scenario_id === course.scenarioId
}
