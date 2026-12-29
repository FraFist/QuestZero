// Carta di una classe nella home dello studente (docs/da-fare-studente.md, punto 1): etichetta
// sulla copertina, lezioni seguite e la prossima cosa da fare, con il suo pulsante. Le lezioni
// sono facoltative: si propongono, non si chiedono (niente "da fare" né scadenze). Testi senza
// maschile o femminile. Funzioni pure, testate in homeStudente.test.ts.
import type { Outcome } from './results'
import type { Lesson, ReviewItem, StudyMaterial, StudySummary } from './study'
import { whenAt } from './quando'

export interface Prossima {
  /** Cosa: "Quiz d'ingresso", il titolo della lezione o "Ripassa: …". */
  title: string
  /** Sotto, in grigio: "Lezione 4 di 6, circa 8 minuti". */
  meta: string
  /** "Inizia", "Continua" o "Ripassa". */
  button: string
  /** Lezione da aprire; null per il quiz d'ingresso. */
  lesson: Lesson | null
}

export interface CartaStudente {
  /** Etichetta bianca sulla copertina; null se non c'è niente da dire. */
  pill: string | null
  done: number
  total: number
  /** "Hai seguito 3 lezioni su 6" o "5 lezioni per prepararti"; vuoto senza lezioni. */
  lessonsLine: string
  /** null: nessuna proposta (lezioni tutte seguite, o materiale assente). */
  next: Prossima | null
  /** Frase al posto della proposta quando non ce n'è una. */
  rest: string
}

const OUTCOME_PILL: Record<Outcome, string> = {
  superato: 'Simulazione superata',
  'non-superato': 'Simulazione da ripetere',
  interrotto: 'Simulazione interrotta',
  'in-corso': 'Simulazione in corso',
  guidata: 'Guida completata',
}

const minuti = (n: number | null) => (n ? `circa ${n} ${n === 1 ? 'minuto' : 'minuti'}` : '')

export function cartaStudente(input: {
  material: StudyMaterial | null
  summary: StudySummary | null
  /** Il corso ha un quiz d'ingresso (numero di domande) non ancora fatto. */
  quizQuestions: number | null
  review: ReviewItem[]
  /** Prossimi incontri della classe (starts_at), in qualsiasi ordine. */
  meetings: { starts_at: string }[]
  lastOutcome: Outcome | null
  now: Date
}): CartaStudente {
  const { material, summary, quizQuestions, review, meetings, lastOutcome, now } = input
  const nextMeeting = meetings
    .map((m) => m.starts_at)
    .filter((t) => Date.parse(t) >= now.getTime())
    .sort()[0]
  const pill = nextMeeting ? `Incontro ${whenAt(nextMeeting, now)}` : lastOutcome ? OUTCOME_PILL[lastOutcome] : null

  const done = summary?.completed ?? 0
  const total = summary?.lessons ?? 0
  const lessonsLine =
    total === 0
      ? ''
      : done === 0
        ? `${total} ${total === 1 ? 'lezione' : 'lezioni'} per prepararti`
        : `Hai seguito ${done} ${done === 1 ? 'lezione' : 'lezioni'} su ${total}`

  let next: Prossima | null = null
  if (quizQuestions) {
    next = {
      title: 'Quiz d’ingresso',
      meta: `${quizQuestions} ${quizQuestions === 1 ? 'domanda' : 'domande'}, non è un voto`,
      button: 'Inizia',
      lesson: null,
    }
  } else if (review[0]) {
    next = {
      title: `Ripassa: ${review[0].lesson.title}`,
      meta: 'Consigliata per gli errori della simulazione',
      button: 'Ripassa',
      lesson: review[0].lesson,
    }
  } else if (material && summary?.next) {
    const i = material.lessons.findIndex((l) => l.id === summary.next?.id)
    const m = minuti(summary.next.minutes)
    next = {
      title: summary.next.title,
      meta: `Lezione ${i + 1} di ${material.lessons.length}${m ? `, ${m}` : ''}`,
      button: done === 0 ? 'Inizia' : 'Continua',
      lesson: summary.next,
    }
  }
  const rest = !material
    ? 'Le lezioni non sono ancora pubblicate.'
    : total > 0 && done === total
      ? 'Hai seguito tutte le lezioni. Puoi riguardarle quando vuoi.'
      : ''
  return { pill, done, total, lessonsLine, next, rest }
}
