// Lezione, test e quiz d'ingresso una schermata alla volta (docs/da-fare-studente.md, punto 5;
// RF-24, RF-25, RF-33). Funzioni pure, testate in passoPasso.test.ts. Testi senza genere.
import { lessonsForReview, type ErrorRef, type StudyMaterial } from './study'

/** "Nessuna risposta giusta su 5", "Una risposta giusta su 5", "3 risposte giuste su 5". */
export function risposteGiuste(correct: number, total: number): string {
  if (correct === 0) return `Nessuna risposta giusta su ${total}`
  if (correct === 1) return `Una risposta giusta su ${total}`
  return `${correct} risposte giuste su ${total}`
}

/** Testo del pulsante in basso durante il test. */
export function pulsanteTest(verified: boolean, last: boolean): string {
  if (!verified) return 'Controlla'
  return last ? 'Vedi il risultato' : 'Prossima domanda'
}

/**
 * Errori dell'ultima prova nel visore che questa lezione spiega (RF-25), per la prima schermata.
 * Vuoto se la lezione non è collegata agli errori.
 */
export function erroriSpiegati(material: StudyMaterial, lessonId: string, errors: ErrorRef[]): string[] {
  return lessonsForReview(material, errors).find((r) => r.lesson.id === lessonId)?.reasons ?? []
}

/** Risposte salvate del quiz d'ingresso (JSON) come numeri; null dove mancano. */
export function risposteSalvate(answers: unknown, count: number): (number | null)[] {
  const list = Array.isArray(answers) ? answers : []
  return Array.from({ length: count }, (_, i) => (typeof list[i] === 'number' ? (list[i] as number) : null))
}
