// Test della partita guidata (RF-48, RF-49, RF-50; contratto 0.12): aiuti, passo in corso e
// soprattutto che non entri mai nei numeri delle prove.
import { describe, expect, it } from 'vitest'
import { esitoProva, guidaFatta, passiDaRipassare, provaPrecedente, titoloProva, traguardi } from './classeStudente'
import { attemptsCsv } from './csv'
import { aiutiDaEventi, daSolo, guidaConsigliata, passiConAiuto, passoInCorso } from './guida'
import { buildCatalog, describeEvent, type LiveEvent } from './live'
import { outcomeOf, summarize, type AttemptOverview } from './results'
import { fraseProve, prove, testoEsito } from './schedaStudente'
import { latestAttempts } from './sessionList'
import type { StudyMaterial } from './study'

const catalog = buildCatalog({
  objectives: [
    { id: 'allarme', label: 'Dai l’allarme' },
    { id: 'corrente', label: 'Stacca la corrente' },
    { id: 'uscita', label: 'Raggiungi l’uscita' },
  ],
  errors: [{ code: 'naspo-corrente', label: 'Naspo aperto con la corrente' }],
})

const aiuto = (seq: number, payload: object): LiveEvent => ({
  event_id: `e${seq}`,
  seq,
  type: 'help.given',
  occurred_at: '2026-12-29T10:00:00Z',
  attempt_id: 'g',
  payload,
})

const attempt = (o: Partial<AttemptOverview>): AttemptOverview =>
  ({
    attempt_id: 'a', session_id: 's', participant_id: 'p', participant_code: 'MR-001', attempt_number: 1,
    started_at: '2026-12-29T10:00:00Z', ended_at: '2026-12-29T10:05:00Z', end_reason: 'completed', outcome: 'passed',
    guided: false, helps_total: 0, errors_total: 0, points_total: 80, completion_time_ms: 300000,
    objectives_completed: 3, objectives_total: 3,
    ...o,
  }) as AttemptOverview
const guidata = (o: Partial<AttemptOverview> = {}) =>
  attempt({ attempt_id: 'g', guided: true, outcome: null, helps_total: 2, points_total: 0, ...o })

describe('RF-49: guida già scelta', () => {
  it('sì alla prima volta, no a chi ha già provato e agli ospiti, niente finché non si sa chi entra', () => {
    const provati = new Set(['b'])
    expect(guidaConsigliata({ guest: false, studentId: 'a' }, provati)).toBe(true)
    expect(guidaConsigliata({ guest: false, studentId: 'b' }, provati)).toBe(false)
    expect(guidaConsigliata({ guest: true, studentId: '' }, provati)).toBe(false)
    expect(guidaConsigliata({ guest: false, studentId: '' }, provati)).toBeNull()
  })
})

describe('RF-50: aiuti', () => {
  const eventi = [
    aiuto(5, { kind: 'explained', objectiveId: 'corrente', errorCode: 'naspo-corrente' }),
    aiuto(2, { kind: 'simpler-text', objectiveId: 'allarme' }),
    aiuto(3, { kind: 'gesture-shown', objectiveId: 'allarme' }),
    aiuto(6, { kind: 'simpler-text', objectiveId: 'corrente' }),
    aiuto(7, { kind: 'simpler-text', objectiveId: 'corrente' }),
  ]
  it('raggruppati per passo, in ordine e senza doppioni, con le etichette del catalogo', () => {
    expect(passiConAiuto(aiutiDaEventi(eventi, catalog))).toEqual([
      { key: 'allarme', label: 'Dai l’allarme', aiuti: ['Spiegazione più semplice', 'Gesto mostrato'], codes: [] },
      {
        key: 'corrente',
        label: 'Stacca la corrente',
        aiuti: ['Sbaglio spiegato: Naspo aperto con la corrente', 'Spiegazione più semplice'],
        codes: ['naspo-corrente'],
      },
    ])
  })
  it('dal vivo: testo dell’aiuto, mai come errore', () => {
    expect(describeEvent(eventi[0], catalog)).toEqual({
      text: 'Stacca la corrente. Sbaglio spiegato: Naspo aperto con la corrente',
      tone: 'info',
    })
  })
  it('uscita prima di un passo: testo suo, perché non è un errore del catalogo', () => {
    const uscita = aiuto(8, { kind: 'stopped', objectiveId: 'uscita', errorCode: 'uscita-anticipata' })
    expect(passiConAiuto(aiutiDaEventi([uscita], catalog))[0].aiuti).toEqual(['Uscita fermata: mancava un passo'])
    expect(describeEvent(uscita, catalog).text).toBe('Raggiungi l’uscita. Uscita fermata: mancava un passo')
  })
  it('cosa ripassare: lezione dello sbaglio, se c’è', () => {
    const material = { lessons: [{ id: 'l', title: 'Elettricità', errorCodes: ['naspo-corrente'], zoneIds: [] }] } as unknown as StudyMaterial
    expect(passiDaRipassare(material, aiutiDaEventi(eventi, catalog)).map((p) => [p.text, p.lesson?.id ?? null])).toEqual([
      ['Dai l’allarme', null],
      ['Stacca la corrente', 'l'],
    ])
  })
})

describe('RF-49: passo in corso', () => {
  const passi = (fatti: string[]) => ['allarme', 'corrente', 'uscita'].map((id) => ({ id, label: id, done: fatti.includes(id) }))
  it('il primo da fare; dopo un aiuto, il passo dell’aiuto', () => {
    expect(passoInCorso(passi(['allarme']), 3, [])).toBe('corrente')
    expect(passoInCorso(passi(['allarme']), 3, [aiuto(2, { kind: 'gesture-shown', objectiveId: 'uscita' })])).toBe('uscita')
  })
  it('se la variante ha meno passi del catalogo non si indovina', () => {
    expect(passoInCorso(passi(['allarme']), 2, [])).toBeNull()
  })
  it('passi finiti: nessuno in corso', () => {
    expect(passoInCorso(passi(['allarme', 'corrente', 'uscita']), 3, [])).toBeNull()
  })
})

describe('RF-50: la partita guidata non è una prova', () => {
  it('esito a parte, fuori dai numeri', () => {
    expect(outcomeOf(guidata())).toBe('guidata')
    expect(outcomeOf(guidata({ end_reason: 'aborted_by_participant' }))).toBe('interrotto')
    expect(daSolo([guidata(), attempt({})])).toHaveLength(1)
    expect(summarize([guidata(), guidata({ end_reason: 'aborted_by_participant' }), attempt({})])).toEqual(summarize([attempt({})]))
  })
  it('non finisce nel CSV', () => {
    expect(attemptsCsv([guidata(), attempt({})])).toBe(attemptsCsv([attempt({})]))
  })
  it('nell’elenco una guida rifatta dopo non nasconde l’esito già ottenuto', () => {
    const map = latestAttempts([attempt({ attempt_number: 1 }), guidata({ attempt_number: 2 })] as Parameters<typeof latestAttempts>[0])
    expect(map.get('s')?.guided).toBe(false)
  })
  it('scheda studente', () => {
    const list = prove([attempt({}), guidata({ session_id: 's2' })])
    expect(fraseProve(list)).toBe('1 prova: 1 superata. In più 1 partita con la guida.')
    expect(fraseProve(list.filter((p) => p.guided))).toBe('1 partita con la guida, ancora nessuna prova senza.')
    expect(testoEsito(list.find((p) => p.guided)!)).toBe('Con la guida, completata')
  })
  it('studente: nome, confronto e invito a provare senza guida', () => {
    const prima = attempt({ attempt_id: '1' })
    const g = guidata()
    const dopo = attempt({ attempt_id: '2' })
    const list = [dopo, g, prima]
    expect(list.map((a) => titoloProva(list, a))).toEqual([titoloProva([dopo, prima], dopo), 'Con la guida', titoloProva([prima], prima)])
    expect(provaPrecedente(list, dopo)).toBe(prima)
    expect(provaPrecedente(list, g)).toBeNull()
    expect(esitoProva(g).text).toBe('Con la guida, completata')
    expect(guidaFatta([g])).toBe(true)
    expect(guidaFatta(list)).toBe(false)
    expect(guidaFatta([guidata({ end_reason: 'aborted_by_participant' })])).toBe(false)
  })
  it('nessun traguardo', () => {
    const t = (attempts: AttemptOverview[]) =>
      traguardi({ material: null, progress: [], attempts, errors: [], quiz: null, hasQuiz: false } as unknown as Parameters<typeof traguardi>[0])
    expect(t([guidata()])).toEqual(t([]))
  })
})
