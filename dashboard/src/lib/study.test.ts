// Test dell'area di studio (RF-24, RF-25, RF-26).
import { describe, expect, it } from 'vitest'
import { lessonsForReview, parseMaterial, reviewFor, scoreAnswers, studyLine, studyShort, summarizeStudy, type ProgressRow } from './study'

const raw = {
  scenarioId: 'incendio-magazzino',
  version: '1.0.0',
  title: 'Prepararsi',
  lessons: [
    {
      id: 'a',
      title: 'Classi di fuoco',
      phase: 'prima',
      minutes: 5,
      sections: [{ heading: 'H', text: 'T' }],
      questions: [
        { id: 'q1', text: 'Uno?', options: ['x', 'y'], answer: 1, explanation: 'Perché y.' },
        { id: 'q2', text: 'Due?', options: ['x', 'y', 'z'], answer: 0 },
        { id: 'rotta', text: 'Senza opzioni', options: ['x'], answer: 0 },
      ],
    },
    { id: 'b', title: 'Estintore', phase: 'prima', sections: [], errorCodes: ['acqua-su-quadro'] },
    { id: 'c', title: 'Fumo', phase: 'approfondimento', sections: [], zoneIds: ['fumo'], errorCodes: ['acqua-su-quadro'] },
    { title: 'Senza id' },
  ],
}

const material = parseMaterial(raw)!

function row(lesson_id: string, correct = 0, total = 0, scenario_id = 'incendio-magazzino'): ProgressRow {
  return { participant_id: 'p', scenario_id, lesson_id, correct_answers: correct, total_questions: total, completed_at: '2026-12-16T10:00:00Z' }
}

describe('parseMaterial (RF-24, RNF-14)', () => {
  it('legge lezioni e domande valide e scarta quelle rotte', () => {
    expect(material.lessons.map((l) => l.id)).toEqual(['a', 'b', 'c'])
    expect(material.lessons[0].questions.map((q) => q.id)).toEqual(['q1', 'q2'])
    expect(material.lessons[0].questions[1].explanation).toBe('')
    expect(material.lessons[1].minutes).toBeNull()
  })

  it('descrizione e immagine sono facoltative; un indirizzo non sicuro si scarta', () => {
    expect(material.lessons[0].description).toBeNull()
    expect(material.lessons[0].image).toBeNull()
    const con = (image: string) =>
      parseMaterial({ ...raw, lessons: [{ ...raw.lessons[0], description: ' Cosa brucia. ', image }] })!.lessons[0]
    expect(con('/lezioni/fumo.svg')).toMatchObject({ description: 'Cosa brucia.', image: '/lezioni/fumo.svg' })
    expect(con('javascript:alert(1)').image).toBeNull()
    expect(con('//altro.sito/x.png').image).toBeNull()
  })

  it('restituisce null senza lezioni leggibili', () => {
    expect(parseMaterial({ title: 'x', lessons: [] })).toBeNull()
    expect(parseMaterial(null)).toBeNull()
  })
})

describe('scoreAnswers (RF-24)', () => {
  it('conta le risposte giuste, le mancanti valgono zero', () => {
    const qs = material.lessons[0].questions
    expect(scoreAnswers(qs, [1, 0])).toBe(2)
    expect(scoreAnswers(qs, [0, null])).toBe(0)
  })
})

describe('summarizeStudy (RF-24, RF-26)', () => {
  it('conta lezioni fatte, risposte giuste e la prossima lezione', () => {
    const s = summarizeStudy(material, [row('a', 1, 2), row('zzz'), row('b', 0, 0, 'altro-scenario')])
    expect(s).toMatchObject({ completed: 1, lessons: 3, missingBefore: 1, correct: 1, questions: 2 })
    expect(s.next?.id).toBe('b')
    expect(studyLine(s)).toBe('1 di 3 lezioni, 1 risposta giusta su 2')
  })

  it('senza progressi: non ha iniziato', () => {
    const s = summarizeStudy(material, [])
    expect(s.next?.id).toBe('a')
    expect(studyLine(s)).toBe('Non ha ancora iniziato')
  })

  it('tutto fatto: nessuna prossima lezione', () => {
    const s = summarizeStudy(material, [row('a', 2, 2), row('b'), row('c')])
    expect(s.next).toBeNull()
    expect(s.missingBefore).toBe(0)
  })
})

describe('lessonsForReview (RF-25)', () => {
  it('propone le lezioni collegate agli errori, prima quelle con più errori', () => {
    const review = lessonsForReview(material, [
      { kind: 'error', code: 'acqua-su-quadro', label: 'Acqua su quadro' },
      { kind: 'zone', code: 'fumo', label: null },
      { kind: 'error', code: 'acqua-su-quadro', label: 'Acqua su quadro' },
      { kind: 'error', code: 'senza-lezione', label: 'X' },
    ])
    expect(review.map((r) => r.lesson.id)).toEqual(['c', 'b'])
    expect(review[0].reasons).toEqual(['Acqua su quadro', 'fumo'])
  })

  it('un codice di zona non si confonde con un codice di errore', () => {
    expect(lessonsForReview(material, [{ kind: 'error', code: 'fumo', label: null }])).toEqual([])
  })
})

describe('studyShort (RF-26)', () => {
  it('riassume l’avanzamento di un solo studente', () => {
    const rows = [row('a'), { ...row('b'), participant_id: 'altro' }]
    expect(studyShort([material], rows, 'p')).toBe('1 di 3 lezioni')
    expect(studyShort([material], rows, 'nessuno')).toBe('Non iniziato')
    expect(studyShort([], rows, 'p')).toBe('—')
  })
})

describe('reviewFor (RF-25: ripasso del corso)', () => {
  const errors = [
    { attempt_id: 't2', kind: 'error', code: 'acqua-su-quadro', label: 'Acqua sul quadro' },
    { attempt_id: 't1', kind: 'zone', code: 'fumo', label: 'Fumo' },
  ]
  it("usa solo l'ultimo tentativo concluso", () => {
    const attempts = [
      { attempt_id: 't3', ended_at: null, guided: false },
      { attempt_id: 't2', ended_at: '2026-12-16T10:00:00Z', guided: false },
      { attempt_id: 't1', ended_at: '2026-12-15T10:00:00Z', guided: false },
    ]
    const r = reviewFor(material, attempts, errors)
    expect(r?.at).toBe('2026-12-16T10:00:00Z')
    expect(r?.items.map((i) => i.lesson.id)).toEqual(['b', 'c'])
  })
  it('null senza materiale o senza tentativi conclusi', () => {
    expect(reviewFor(null, [{ attempt_id: 't1', ended_at: 'x', guided: false }], errors)).toBeNull()
    expect(reviewFor(material, [{ attempt_id: 't1', ended_at: null, guided: false }], errors)).toBeNull()
  })
})
