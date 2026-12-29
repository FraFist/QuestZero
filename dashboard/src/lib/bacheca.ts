// Bacheca della classe (RF-31): le ultime cose successe, dalla più recente, in frasi brevi.
// Per il formatore: iscrizioni, sessioni create, simulazioni finite. Per lo studente:
// lezioni completate e simulazioni. Funzioni pure, testate in bacheca.test.ts.
import { formatDuration } from './format'
import { outcomeOf, type Outcome } from './results'

export type FeedTone = 'ok' | 'errore' | 'neutro'

export interface FeedItem {
  key: string
  at: string
  text: string
  /** Seconda riga facoltativa (punti, errori, tempo). */
  detail?: string
  tone: FeedTone
  /** Dove porta il clic, se porta da qualche parte. */
  link?: string
}

interface AttemptLike {
  attempt_id: string
  participant_id: string | null
  participant_code: string | null
  started_at: string
  ended_at: string | null
  end_reason: string | null
  outcome: string | null
  points_total: number
  errors_total: number
  completion_time_ms: number | null
  guided: boolean
  helps_total: number
}

const TONE: Record<Outcome, FeedTone> = {
  superato: 'ok',
  'non-superato': 'errore',
  interrotto: 'neutro',
  'in-corso': 'neutro',
  guidata: 'neutro',
}

function attemptDetail(a: AttemptLike): string {
  const parts = a.guided
    ? [`${a.helps_total} ${a.helps_total === 1 ? 'aiuto' : 'aiuti'}`]
    : [`${a.points_total} punti`, `${a.errors_total} ${a.errors_total === 1 ? 'errore' : 'errori'}`]
  if (a.completion_time_ms !== null) parts.push(formatDuration(a.completion_time_ms))
  return parts.join(' · ')
}

const TRAINER_VERB: Record<Outcome, string> = {
  superato: 'ha superato la simulazione',
  'non-superato': 'non ha superato la simulazione',
  interrotto: 'ha interrotto la simulazione',
  'in-corso': 'sta facendo la simulazione',
  guidata: 'ha completato la simulazione con la guida',
}

/** Bacheca del formatore: al massimo `limit` voci, dalla più recente. */
export function trainerFeed(
  input: {
    members: { participantId: string; code: string; addedAt: string }[]
    sessions: { id: string; createdAt: string; participantCode: string }[]
    attempts: AttemptLike[]
  },
  limit = 20,
): FeedItem[] {
  const items: FeedItem[] = []
  for (const m of input.members) {
    items.push({ key: `m-${m.participantId}`, at: m.addedAt, text: `${m.code} è entrato nella classe`, tone: 'neutro', link: `/studenti/${m.participantId}` })
  }
  for (const s of input.sessions) {
    items.push({ key: `s-${s.id}`, at: s.createdAt, text: `Sessione creata per ${s.participantCode}`, tone: 'neutro', link: `/sessioni/${s.id}` })
  }
  for (const a of input.attempts) {
    const o = outcomeOf(a)
    items.push({
      key: `a-${a.attempt_id}`,
      at: a.ended_at ?? a.started_at,
      text: `${a.participant_code ?? 'Uno studente'} ${TRAINER_VERB[o]}`,
      detail: a.ended_at ? attemptDetail(a) : undefined,
      tone: TONE[o],
      link: a.participant_id ? `/studenti/${a.participant_id}` : undefined,
    })
  }
  return sortFeed(items).slice(0, limit)
}

const STUDENT_VERB: Record<Outcome, string> = {
  superato: 'Hai superato la simulazione',
  'non-superato': 'Non hai superato la simulazione',
  interrotto: 'Simulazione interrotta',
  'in-corso': 'Simulazione in corso',
  guidata: 'Hai completato la simulazione con la guida',
}

/** Bacheca dello studente: simulazioni del corso e lezioni completate. */
export function studentFeed(
  input: {
    attempts: AttemptLike[]
    lessons: { id: string; title: string; completedAt: string; correct: number; total: number }[]
    base: string
    /** Quiz d'ingresso del corso (RF-33), se fatto. */
    quiz?: { completedAt: string; correct: number; total: number } | null
  },
  limit = 20,
): FeedItem[] {
  const items: FeedItem[] = []
  for (const a of input.attempts) {
    const o = outcomeOf(a)
    items.push({
      key: `a-${a.attempt_id}`,
      at: a.ended_at ?? a.started_at,
      text: STUDENT_VERB[o],
      detail: a.ended_at ? attemptDetail(a) : undefined,
      tone: TONE[o],
      link: `${input.base}/risultati`,
    })
  }
  for (const l of input.lessons) {
    items.push({
      key: `l-${l.id}`,
      at: l.completedAt,
      text: `Hai completato la lezione "${l.title}"`,
      detail: l.total > 0 ? `${l.correct} di ${l.total} risposte giuste` : undefined,
      tone: 'neutro',
      link: `${input.base}/lezioni`,
    })
  }
  if (input.quiz) {
    items.push({
      key: 'quiz',
      at: input.quiz.completedAt,
      text: 'Hai fatto il quiz d’ingresso',
      detail: `${input.quiz.correct} di ${input.quiz.total} risposte giuste`,
      tone: 'neutro',
      link: `${input.base}/quiz`,
    })
  }
  return sortFeed(items).slice(0, limit)
}

function sortFeed(items: FeedItem[]): FeedItem[] {
  return items.sort((a, b) => b.at.localeCompare(a.at) || a.key.localeCompare(b.key))
}
