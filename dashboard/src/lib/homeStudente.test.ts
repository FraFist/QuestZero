// Carte della home dello studente (docs/da-fare-studente.md, punto 1; RF-24, RF-25, RF-33).
import { describe, expect, it } from 'vitest'
import { cartaStudente } from './homeStudente'
import type { Lesson, StudyMaterial } from './study'

const now = new Date('2026-12-21T10:00:00+01:00')
const lesson = (id: string, minutes: number | null = 8): Lesson => ({
  id,
  title: `Lezione ${id}`,
  phase: 'prima',
  minutes,
  sections: [],
  errorCodes: [],
  zoneIds: [],
  questions: [],
})
const material: StudyMaterial = { scenarioId: 's', version: '1', title: 'M', lessons: [lesson('a'), lesson('b'), lesson('c')] }
const base = { material, quizQuestions: null, review: [], meetings: [], lastOutcome: null, now }

describe('cartaStudente', () => {
  it('prima lezione: "lezioni per prepararti" e Inizia', () => {
    const c = cartaStudente({ ...base, summary: { completed: 0, lessons: 3, missingBefore: 3, correct: 0, questions: 0, next: material.lessons[0] } })
    expect(c.lessonsLine).toBe('3 lezioni per prepararti')
    expect(c.next).toMatchObject({ title: 'Lezione a', meta: 'Lezione 1 di 3, circa 8 minuti', button: 'Inizia' })
  })
  it('a metà: Continua dalla prima non seguita', () => {
    const c = cartaStudente({ ...base, summary: { completed: 1, lessons: 3, missingBefore: 2, correct: 0, questions: 0, next: material.lessons[1] } })
    expect(c.lessonsLine).toBe('Hai seguito 1 lezione su 3')
    expect(c.next?.button).toBe('Continua')
    expect(c.next?.meta).toBe('Lezione 2 di 3, circa 8 minuti')
  })
  it('tutte seguite: nessun pulsante', () => {
    const c = cartaStudente({ ...base, summary: { completed: 3, lessons: 3, missingBefore: 0, correct: 0, questions: 0, next: null } })
    expect(c.next).toBeNull()
    expect(c.rest).toBe('Hai seguito tutte le lezioni. Puoi riguardarle quando vuoi.')
  })
  it('RF-33: prima il quiz d’ingresso, RF-25: poi il ripasso', () => {
    const summary = { completed: 0, lessons: 3, missingBefore: 3, correct: 0, questions: 0, next: material.lessons[0] }
    expect(cartaStudente({ ...base, summary, quizQuestions: 10 }).next?.title).toBe('Quiz d’ingresso')
    const r = cartaStudente({ ...base, summary, review: [{ lesson: material.lessons[2], reasons: [] }] })
    expect(r.next).toMatchObject({ title: 'Ripassa: Lezione c', button: 'Ripassa' })
  })
  it('etichetta: prima il prossimo incontro, poi l’esito', () => {
    const summary = null
    expect(cartaStudente({ ...base, summary, meetings: [{ starts_at: '2026-12-22T09:00:00+01:00' }], lastOutcome: 'superato' }).pill).toBe('Incontro domani alle 9')
    expect(cartaStudente({ ...base, summary, meetings: [{ starts_at: '2026-12-01T09:00:00+01:00' }], lastOutcome: 'superato' }).pill).toBe('Simulazione superata')
    expect(cartaStudente({ ...base, summary }).pill).toBeNull()
  })
  it('niente "da fare" né maschile o femminile nei testi', () => {
    const c = cartaStudente({ ...base, summary: { completed: 0, lessons: 3, missingBefore: 3, correct: 0, questions: 0, next: material.lessons[0] } })
    const all = JSON.stringify(c)
    expect(all).not.toMatch(/da fare|ti mancano|ti restano|pront[oa]/)
  })
})
