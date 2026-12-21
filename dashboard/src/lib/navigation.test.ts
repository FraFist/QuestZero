// Schede e stato del corso (RF-31 classi; RF-21, RF-24, RF-25 lato studente).
import { describe, expect, it } from 'vitest'
import {
  ADMIN_MENU,
  PARTICIPANT_MENU,
  TRAINER_MENU,
  classTabs,
  courseBase,
  courseStatus,
  courseTabs,
  inCourse,
  isActive,
  lessonLink,
  listCourses,
  safeBack,
} from './navigation'

describe('menu per ruolo', () => {
  it('formatore: le classi sono la pagina iniziale', () => {
    expect(TRAINER_MENU.map((m) => m.label)).toEqual(['Classi', 'Calendario', 'Sessioni', 'Studenti', 'Report'])
    expect(TRAINER_MENU[0].to).toBe('/')
  })
  it("RF-36: l'amministratore ha in più Formatori ed Enti", () => {
    expect(ADMIN_MENU.map((m) => m.label)).toEqual(['Classi', 'Sessioni', 'Studenti', 'Formatori', 'Enti', 'Report'])
  })
  it('studente: Le mie classi e Profilo', () => {
    expect(PARTICIPANT_MENU.map((m) => m.to)).toEqual(['/', '/profilo'])
  })
})

describe('isActive', () => {
  it('Classi resta accesa dentro la classe, Sessioni nelle sessioni; le altre voci sulle sotto-pagine', () => {
    expect(isActive(TRAINER_MENU[0], '/')).toBe(true)
    expect(isActive(TRAINER_MENU[0], '/classi/abc/persone')).toBe(true)
    expect(isActive(TRAINER_MENU[0], '/sessioni/s1')).toBe(false)
    expect(isActive(TRAINER_MENU[2], '/sessioni/nuova')).toBe(true)
    expect(isActive(TRAINER_MENU[2], '/sessioni/s1')).toBe(true)
    expect(isActive(TRAINER_MENU[0], '/studenti')).toBe(false)
    expect(isActive(TRAINER_MENU[3], '/studenti/p1')).toBe(true)
    expect(isActive(TRAINER_MENU[0], '/classiche')).toBe(false)
  })
  it('per lo studente "Le mie classi" resta acceso dentro la classe e nella lezione', () => {
    expect(isActive(PARTICIPANT_MENU[0], '/classi/c1/ripasso')).toBe(true)
    expect(isActive(PARTICIPANT_MENU[0], '/studio/incendio/a')).toBe(true)
    expect(isActive(PARTICIPANT_MENU[0], '/profilo')).toBe(false)
  })
})

describe('sotto-schede', () => {
  it('della classe partono dalla bacheca', () => {
    expect(classTabs('abc').map((t) => t.to)).toEqual([
      '/classi/abc',
      '/classi/abc/lezioni',
      '/classi/abc/persone',
      '/classi/abc/risultati',
    ])
  })
  it('del corso dello studente: classe oppure scenario senza classe', () => {
    expect(courseBase({ classId: 'c1', scenarioId: 'incendio' })).toBe('/classi/c1')
    expect(courseBase({ classId: null, scenarioId: 'incendio magazzino' })).toBe('/percorso/incendio%20magazzino')
    expect(courseTabs('/classi/c1').map((t) => t.label)).toEqual(['Bacheca', 'Lezioni', 'Risultati'])
  })
})

describe('lessonLink', () => {
  it('porta alla lezione e ricorda il corso', () => {
    expect(lessonLink('incendio', 'estintori', '/classi/c1')).toBe('/studio/incendio/estintori?da=%2Fclassi%2Fc1')
  })
})

describe('safeBack', () => {
  it('accetta solo percorsi interni', () => {
    expect(safeBack('/classi/c1')).toBe('/classi/c1')
    expect(safeBack('//esempio.it')).toBe('/')
    expect(safeBack('https://esempio.it')).toBe('/')
    expect(safeBack('/\\esempio.it')).toBe('/')
    expect(safeBack(null, '/profilo')).toBe('/profilo')
  })
})

describe('courseStatus', () => {
  it('prima del visore: quante lezioni mancano', () => {
    expect(courseStatus({ missingBefore: 2, lastOutcome: null, toReview: 0 })).toEqual({
      text: '2 lezioni da fare prima del visore.',
      tone: 'azione',
    })
    expect(courseStatus({ missingBefore: 0, lastOutcome: null, toReview: 0 }).text).toBe('Sei pronto per il visore.')
  })
  it('senza materiale lo dice', () => {
    expect(courseStatus({ missingBefore: null, lastOutcome: null, toReview: 0 }).tone).toBe('neutro')
  })
  it('dopo il visore: esito ed eventuale ripasso', () => {
    expect(courseStatus({ missingBefore: 0, lastOutcome: 'non-superato', toReview: 1 })).toEqual({
      text: 'Ultima simulazione: non superato. 1 lezione da ripassare.',
      tone: 'azione',
    })
    expect(courseStatus({ missingBefore: 3, lastOutcome: 'superato', toReview: 0 })).toEqual({
      text: 'Ultima simulazione: superato.',
      tone: 'ok',
    })
    expect(courseStatus({ missingBefore: 0, lastOutcome: 'in-corso', toReview: 0 }).text).toBe('Simulazione in corso nel visore.')
  })
})

describe('listCourses e inCourse (RF-31 lato studente)', () => {
  const classes = [{ id: 'c1', name: 'Magazzino A', scenario_id: 'incendio', archived_at: null }]

  it('una voce per classe e una per scenario con tentativi fuori dalle classi', () => {
    const attempts = [
      { class_id: 'c1', scenario_id: 'incendio' },
      { class_id: null, scenario_id: 'incendio' },
    ]
    expect(listCourses(classes, attempts, ['incendio'])).toEqual([
      { classId: 'c1', scenarioId: 'incendio', className: 'Magazzino A' },
      { classId: null, scenarioId: 'incendio', className: null },
    ])
  })
  it('senza classi né tentativi: i materiali pubblicati, per prepararsi', () => {
    expect(listCourses([], [], ['incendio'])).toEqual([{ classId: null, scenarioId: 'incendio', className: null }])
  })
  it('con una classe i materiali non aggiungono voci', () => {
    expect(listCourses(classes, [], ['incendio', 'altro'])).toHaveLength(1)
  })
  it('tentativi del corso', () => {
    const conClasse = { classId: 'c1', scenarioId: 'incendio', className: 'A' }
    const senza = { classId: null, scenarioId: 'incendio', className: null }
    expect(inCourse(conClasse, { class_id: 'c1', scenario_id: 'incendio' })).toBe(true)
    expect(inCourse(conClasse, { class_id: null, scenario_id: 'incendio' })).toBe(false)
    expect(inCourse(senza, { class_id: null, scenario_id: 'incendio' })).toBe(true)
    expect(inCourse(senza, { class_id: 'c1', scenario_id: 'incendio' })).toBe(false)
  })
})
