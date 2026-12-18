// Test di RF-32, RF-33, RF-34: corsi, quiz d'ingresso, incontri, percorso a tappe.
import { describe, expect, it } from 'vitest'
import {
  coursePath,
  courseMeta,
  courseSituationIds,
  materialForCourse,
  meetingKindLabel,
  missedTopics,
  parseCourse,
  splitMeetings,
  weakTopics,
  type PathInput,
} from './courses'
import { summarizeStudy, type StudyMaterial } from './study'

const raw = {
  courseId: 'antincendio-livello-1',
  version: '1.0.0',
  title: 'Addetto antincendio, livello 1',
  level: 1,
  hours: 4,
  scenarioId: 'incendio-magazzino',
  description: 'Rischio basso',
  lessons: [
    { id: 'b', phase: 'prima' },
    { id: 'a', phase: 'prima' },
    { id: 'c', phase: 'dopo' },
    { id: 'manca', phase: 'prima' },
  ],
  entryQuiz: [
    { id: 'q1', topic: 'a', text: 'Uno?', options: ['sì', 'no'], answer: 0, explanation: '' },
    { id: 'q2', topic: 'b', text: 'Due?', options: ['sì', 'no'], answer: 1, explanation: '' },
    { id: 'q3', topic: 'b', text: 'Tre?', options: ['sì', 'no'], answer: 0, explanation: '' },
    { id: 'rotta', text: 'Senza opzioni', options: ['x'], answer: 0 },
  ],
  vrModules: [{ label: 'Tutorial', description: 'Prova' }, { label: 'Emergenza', scenarioId: 'incendio-magazzino' }],
}

const lesson = (id: string, phase: 'prima' | 'approfondimento' = 'prima') => ({
  id,
  title: `Lezione ${id}`,
  phase,
  minutes: 5,
  sections: [],
  errorCodes: [],
  zoneIds: [],
  questions: [],
})
const material: StudyMaterial = {
  scenarioId: 'incendio-magazzino',
  version: '1.1.0',
  title: 'Incendio',
  lessons: [lesson('a'), lesson('b'), lesson('c', 'approfondimento'), lesson('d')],
}

describe('parseCourse (RF-32)', () => {
  it('legge il corso e scarta le domande rotte', () => {
    const c = parseCourse(raw)!
    expect(c.courseId).toBe('antincendio-livello-1')
    expect(c.lessons.map((l) => l.phase)).toEqual(['prima', 'prima', 'dopo', 'prima'])
    expect(c.entryQuiz.map((q) => q.id)).toEqual(['q1', 'q2', 'q3'])
    expect(c.vrModules[0].scenarioId).toBeNull()
    expect(c.vrModules[1].scenarioId).toBe('incendio-magazzino')
    expect(courseMeta(c)).toBe('Livello 1 · 4 ore')
  })

  it('rifiuta un corso senza lezioni o senza scenario', () => {
    expect(parseCourse({ ...raw, lessons: [] })).toBeNull()
    expect(parseCourse({ ...raw, scenarioId: undefined })).toBeNull()
    expect(parseCourse('nulla')).toBeNull()
  })
})

describe('materialForCourse (RF-32)', () => {
  it("tiene solo le lezioni del corso, nell'ordine e con la fase del corso", () => {
    const m = materialForCourse(material, parseCourse(raw))
    expect(m.lessons.map((l) => `${l.id}:${l.phase}`)).toEqual(['b:prima', 'a:prima', 'c:dopo'])
    expect(m.title).toBe('Addetto antincendio, livello 1')
    // Le lezioni "dopo" non contano tra quelle da fare prima del visore.
    expect(summarizeStudy(m, []).missingBefore).toBe(2)
  })

  it('senza corso restituisce il materiale com’è', () => {
    expect(materialForCourse(material, null)).toBe(material)
  })
})

describe('weakTopics e missedTopics (RF-33)', () => {
  const course = parseCourse(raw)!
  const row = (answers: unknown, course_id = 'antincendio-livello-1') => ({
    participant_id: 'p',
    course_id,
    answers,
    correct_answers: 0,
    total_questions: 3,
    completed_at: '2026-12-16T10:00:00Z',
  })

  it("mette prima l'argomento con più risposte sbagliate in proporzione", () => {
    const weak = weakTopics(course, [row([0, 0, 0]), row([1, 1, 0]), row([0, 0, 1], 'altro-corso')], material)
    expect(weak).toEqual([
      { lessonId: 'a', title: 'Lezione a', wrong: 1, total: 2 },
      { lessonId: 'b', title: 'Lezione b', wrong: 1, total: 4 },
    ])
  })

  it('nessun errore, nessun argomento debole', () => {
    expect(weakTopics(course, [row([0, 1, 0])], material)).toEqual([])
  })

  it('argomenti sbagliati da uno studente', () => {
    expect(missedTopics(course, [1, 0, 0])).toEqual(['a', 'b'])
    expect(missedTopics(course, 'rotto')).toEqual([])
  })
})

describe('incontri (RF-34)', () => {
  it('divide passati e prossimi; quello di oggi è ancora prossimo', () => {
    const now = new Date('2026-12-16T15:00:00')
    const { past, next } = splitMeetings(
      [
        { starts_at: new Date('2026-12-20T09:00:00').toISOString() },
        { starts_at: new Date('2026-12-16T09:00:00').toISOString() },
        { starts_at: new Date('2026-12-10T09:00:00').toISOString() },
      ],
      now,
    )
    expect(past).toHaveLength(1)
    expect(next.map((m) => new Date(m.starts_at).getDate())).toEqual([16, 20])
  })

  it('etichette dei tipi', () => {
    expect(meetingKindLabel('pratica')).toBe('Pratica')
    expect(meetingKindLabel('boh')).toBe('Incontro')
  })
})

describe('coursePath (RF-32, RF-33, RF-34)', () => {
  const base: PathInput = {
    hasQuiz: true,
    quizDone: false,
    missingBefore: 3,
    meetings: [{ starts_at: '2026-12-20T09:00:00Z' }],
    finishedAttempts: 0,
    passed: false,
    missingAfter: 1,
    now: new Date('2026-12-16T10:00:00Z'),
  }

  it('all’inizio la tappa attuale è Prima', () => {
    const s = coursePath(base)
    expect(s.map((x) => x.state)).toEqual(['adesso', 'poi', 'poi'])
    expect(s[0].summary).toBe('Quiz d’ingresso da fare, 3 lezioni da fare')
    expect(s[1].summary).toBe('Un incontro in programma')
  })

  it('finito il lavoro a casa si passa all’aula', () => {
    const s = coursePath({ ...base, quizDone: true, missingBefore: 0 })
    expect(s.map((x) => x.state)).toEqual(['fatta', 'adesso', 'poi'])
  })

  it('superata la simulazione resta il ripasso', () => {
    const s = coursePath({ ...base, quizDone: true, missingBefore: 0, finishedAttempts: 1, passed: true })
    expect(s.map((x) => x.state)).toEqual(['fatta', 'fatta', 'adesso'])
    expect(s[2].summary).toBe('1 lezione da ripassare')
  })

  it('tutto fatto', () => {
    const s = coursePath({ ...base, quizDone: true, missingBefore: 0, finishedAttempts: 1, passed: true, missingAfter: 0 })
    expect(s.every((x) => x.state === 'fatta')).toBe(true)
  })

  it('senza quiz e senza date', () => {
    const s = coursePath({ ...base, hasQuiz: false, meetings: [] })
    expect(s[0].summary).toBe('3 lezioni da fare')
    expect(s[1].summary).toBe('Date ancora da fissare')
  })
})

describe('courseSituationIds (RF-39)', () => {
  const base = parseCourse({
    courseId: 'c',
    version: '1.0.0',
    title: 'C',
    level: 1,
    scenarioId: 's',
    lessons: [{ id: 'l1', phase: 'prima' }],
    vrModules: [
      { label: 'Tutorial' },
      { label: 'Emergenza', scenarioId: 's', situations: ['quadro-elettrico'] },
    ],
  })
  it('il corso prevede solo le situazioni dei suoi moduli VR', () => {
    expect(courseSituationIds(base ?? undefined, 's')).toEqual(['quadro-elettrico'])
  })
  it('senza elenco nei moduli, o senza corso, nessun limite', () => {
    expect(courseSituationIds(base ?? undefined, 'altro')).toBeNull()
    expect(courseSituationIds(undefined, 's')).toBeNull()
  })
})
