// Classe dello studente (docs/da-fare-studente.md, punto 3): programma delle lezioni, lezioni
// consigliate, prove nel visore e traguardi. Tutto si calcola dai dati che ci sono già (lezioni
// seguite, quiz d'ingresso, tentativi, errori): niente da salvare nel database. Punti e livello
// non decidono mai l'esito (RF-8) e non ci sono classifiche. Testi senza maschile o femminile.
// Funzioni pure, testate in classeStudente.test.ts.
import type { AttemptError, AttemptOverview } from './results'
import { outcomeOf } from './results'
import { daSolo, passiConAiuto, type Aiuto } from './guida'
import { lessonsForReview, type Lesson, type ProgressRow, type StudyMaterial } from './study'

/** Ultima volta che la lezione è stata seguita (conta l'ultima, RF-24). */
export function lessonDoneAt(material: StudyMaterial, progress: ProgressRow[]): Map<string, string> {
  return new Map(
    progress.filter((p) => p.scenario_id === material.scenarioId).map((p) => [p.lesson_id, p.completed_at] as const),
  )
}

/**
 * Lezioni consigliate per gli errori dell'ultima prova conclusa (RF-25), tolte quelle già
 * rilette dopo la prova: una volta riletta, la lezione smette di essere consigliata.
 */
export function consigliate(
  material: StudyMaterial | null,
  attempts: Pick<AttemptOverview, 'attempt_id' | 'ended_at' | 'guided'>[],
  errors: AttemptError[],
  progress: ProgressRow[],
): Lesson[] {
  const last = daSolo(attempts).find((a) => a.ended_at)
  if (!material || !last?.ended_at) return []
  const done = lessonDoneAt(material, progress)
  return lessonsForReview(
    material,
    errors.filter((e) => e.attempt_id === last.attempt_id),
  )
    .map((r) => r.lesson)
    .filter((l) => (done.get(l.id) ?? '') < (last.ended_at ?? ''))
}

export interface Blocco {
  id: 'prepararti' | 'approfondire'
  title: string
  sub: string
  lessons: Lesson[]
}

/** Il programma in blocchi: "Per prepararti" (prima del visore) e "Per approfondire" (il resto). */
export function blocchi(material: StudyMaterial): Blocco[] {
  const list: Blocco[] = [
    { id: 'prepararti', title: 'Per prepararti', sub: 'Utili prima della prova nel visore', lessons: material.lessons.filter((l) => l.phase === 'prima') },
    { id: 'approfondire', title: 'Per approfondire', sub: 'Utili dopo la prova nel visore', lessons: material.lessons.filter((l) => l.phase !== 'prima') },
  ]
  return list.filter((b) => b.lessons.length > 0)
}

/** "circa 8 minuti", "circa 1 ora e 5 minuti"; vuoto se nessuna lezione ha la durata. */
export function circaMinuti(lessons: Pick<Lesson, 'minutes'>[]): string {
  const m = lessons.reduce((s, l) => s + (l.minutes ?? 0), 0)
  if (m === 0) return ''
  if (m < 60) return `circa ${m} ${m === 1 ? 'minuto' : 'minuti'}`
  const h = Math.floor(m / 60)
  const r = m % 60
  return `circa ${h} ${h === 1 ? 'ora' : 'ore'}${r ? ` e ${r} ${r === 1 ? 'minuto' : 'minuti'}` : ''}`
}

const ORDINALI = ['', 'Prima', 'Seconda', 'Terza', 'Quarta', 'Quinta', 'Sesta', 'Settima', 'Ottava', 'Nona', 'Decima']

/** "Prima prova", "Seconda prova"… dall'ordine nella classe (1 = la più vecchia). */
export function nomeProva(n: number): string {
  return ORDINALI[n] ? `${ORDINALI[n]} prova` : `Prova ${n}`
}

/** Come si chiama una prova: quelle con la guida non si numerano, non sono prove (RF-50). `list` dalla più recente. */
export function titoloProva<T extends { guided: boolean | null }>(list: T[], a: T): string {
  if (a.guided) return 'Con la guida'
  const sole = daSolo(list)
  return nomeProva(sole.length - sole.indexOf(a))
}

/** La prova prima di questa da mettere accanto: solo tra quelle senza guida. */
export function provaPrecedente<T extends { guided: boolean | null }>(list: T[], a: T): T | null {
  if (a.guided) return null
  const sole = daSolo(list)
  return sole[sole.indexOf(a) + 1] ?? null
}

/** Ha finito la guida ma non ancora una prova senza: gli si propone quella. */
export function guidaFatta(list: Pick<AttemptOverview, 'guided' | 'ended_at' | 'end_reason'>[]): boolean {
  return list.some((a) => a.guided && a.end_reason === 'completed') && !daSolo(list).some((a) => a.ended_at)
}

/** Passi della partita guidata in cui è servito aiuto, con la lezione che spiega lo sbaglio, se c'è. */
export function passiDaRipassare(material: StudyMaterial | null, helps: Aiuto[]): { key: string; text: string; detail: string; lesson: Lesson | null }[] {
  return passiConAiuto(helps).map((p) => ({
    key: p.key,
    text: p.label,
    detail: p.aiuti.join(', '),
    lesson: material?.lessons.find((l) => p.codes.some((c) => l.errorCodes.includes(c) || l.zoneIds.includes(c))) ?? null,
  }))
}

/** Esito della prova come si scrive nei Risultati dello studente. */
export function esitoProva(a: Pick<AttemptOverview, 'ended_at' | 'end_reason' | 'outcome'>): { text: string; ok: boolean } {
  const o = outcomeOf(a)
  if (o === 'superato') return { text: 'Superata', ok: true }
  if (o === 'non-superato') return { text: 'Da ripetere', ok: false }
  if (o === 'guidata') return { text: 'Con la guida, completata', ok: true }
  if (o === 'interrotto') return { text: 'Interrotta', ok: false }
  return { text: 'In corso', ok: true }
}

/** Ogni errore della prova con la lezione che lo spiega, se c'è (RF-25, RF-26). */
export function erroriProva(material: StudyMaterial | null, errors: AttemptError[]): { key: string; text: string; lesson: Lesson | null }[] {
  return [...errors]
    .sort((a, b) => a.occurred_at.localeCompare(b.occurred_at))
    .map((e) => {
      const lesson =
        material && e.code
          ? (material.lessons.find((l) => (e.kind === 'zone' ? l.zoneIds : l.errorCodes).includes(e.code ?? '')) ?? null)
          : null
      return { key: e.event_id ?? `${e.attempt_id}-${e.occurred_at}`, text: e.label ?? e.code ?? 'Errore senza codice', lesson }
    })
}

export interface Traguardo {
  id: string
  icon: 'aula' | 'quiz' | 'spunta' | 'obiettivo' | 'scudo' | 'ripasso'
  title: string
  text: string
  /** Quando è stato ottenuto; null se è ancora da ottenere. */
  at: string | null
}

const minOf = (xs: (string | null | undefined)[]): string | null => xs.filter((x): x is string => Boolean(x)).sort()[0] ?? null
const maxOf = (xs: string[]): string | null => [...xs].sort().at(-1) ?? null

/**
 * Traguardi della classe (collegati a RU-3), prima quelli ottenuti. Non danno punti e non
 * entrano nell'esito (RF-8); le partite guidate non contano (RF-50). Il quiz d'ingresso conta solo se il corso ce l'ha.
 */
export function traguardi(input: {
  material: StudyMaterial | null
  progress: ProgressRow[]
  quiz: { correct_answers: number; total_questions: number; completed_at: string } | null
  hasQuiz: boolean
  attempts: AttemptOverview[]
  errors: AttemptError[]
}): Traguardo[] {
  const { material, progress, quiz, hasQuiz, attempts, errors } = input
  const done = material ? lessonDoneAt(material, progress) : new Map<string, string>()
  const prima = material?.lessons.filter((l) => l.phase === 'prima') ?? []
  const finished = daSolo(attempts).filter((a) => a.ended_at && a.end_reason !== 'aborted_by_participant')

  // Ripasso: dopo una prova con errori collegati a lezioni, tutte quelle lezioni rilette.
  let ripasso: string | null = null
  for (const a of [...finished].reverse()) {
    if (!material || !a.ended_at) continue
    const lessons = lessonsForReview(material, errors.filter((e) => e.attempt_id === a.attempt_id)).map((r) => r.lesson)
    if (lessons.length === 0) continue
    const at = lessons.map((l) => done.get(l.id) ?? '')
    if (at.every((x) => x > (a.ended_at ?? ''))) {
      ripasso = maxOf(at)
      break
    }
  }

  const list: Traguardo[] = [
    {
      id: 'preparazione',
      icon: 'aula',
      title: 'Preparazione completa',
      text: 'Tutte le lezioni per prepararti seguite',
      at: prima.length > 0 && prima.every((l) => done.has(l.id)) ? maxOf(prima.map((l) => done.get(l.id) ?? '')) : null,
    },
    ...(hasQuiz
      ? [
          {
            id: 'quiz',
            icon: 'quiz' as const,
            title: 'Quiz d’ingresso senza errori',
            text: 'Tutte le risposte giuste',
            at: quiz && quiz.total_questions > 0 && quiz.correct_answers === quiz.total_questions ? quiz.completed_at : null,
          },
        ]
      : []),
    {
      id: 'superata',
      icon: 'spunta',
      title: 'Simulazione superata',
      text: 'Esito superato in una prova',
      at: minOf(finished.filter((a) => a.outcome === 'passed').map((a) => a.ended_at)),
    },
    {
      id: 'obiettivi',
      icon: 'obiettivo',
      title: 'Tutti gli obiettivi',
      text: 'Tutti i passi della simulazione completati',
      at: minOf(
        finished
          .filter((a) => (a.objectives_total ?? 0) > 0 && a.objectives_completed === a.objectives_total)
          .map((a) => a.ended_at),
      ),
    },
    {
      id: 'zero',
      icon: 'scudo',
      title: 'Nessun errore nel visore',
      text: 'Una prova senza errori',
      at: minOf(finished.filter((a) => a.errors_total === 0).map((a) => a.ended_at)),
    },
    {
      id: 'ripasso',
      icon: 'ripasso',
      title: 'Ripasso dopo gli errori',
      text: 'Lezioni consigliate dopo la prova seguite',
      at: ripasso,
    },
  ]
  return [...list.filter((t) => t.at), ...list.filter((t) => !t.at)]
}
