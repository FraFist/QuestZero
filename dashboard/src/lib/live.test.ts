import { describe, expect, it } from 'vitest'
import { addEvents, buildCatalog, currentAttempt, describeEvent, elapsedMs, upsertById, type LiveEvent } from './live'

// Catalogo come quello di prova (backend/supabase/seed.sql).
const catalog = buildCatalog({
  objectives: [{ id: 'dare-allarme', label: "Dare l'allarme" }],
  choices: [{ id: 'tipo-estintore', label: "Scelta dell'estintore" }],
  errors: [{ code: 'estintore-acqua-su-quadro-elettrico', label: 'Acqua su incendio elettrico' }],
  zones: [{ id: 'zona-fumo-denso', label: 'Zona di fumo denso' }],
  situations: [{ id: 'quadro-elettrico', label: 'Quadro elettrico in fiamme' }],
})

const ev = (type: string, payload: object, seq = 1): LiveEvent => ({
  event_id: `e${seq}`,
  seq,
  type,
  occurred_at: '2026-12-10T10:15:00Z',
  attempt_id: 'a1',
  payload,
})

describe('describeEvent (RF-16, etichette dal catalogo RNF-14)', () => {
  it('RF-37: inizio tentativo con situazione (etichetta del catalogo) e variante', () => {
    expect(
      describeEvent(ev('scenario.started', { attemptNumber: 2, situationId: 'quadro-elettrico', variantId: 'quadro-2' }), catalog)
        .text,
    ).toBe('Tentativo 2 iniziato: Quadro elettrico in fiamme, variante quadro-2')
    expect(describeEvent(ev('scenario.started', { attemptNumber: 1 }), catalog).text).toBe('Tentativo 1 iniziato')
  })

  it('obiettivo con etichetta, avanzamento e punti', () => {
    const d = describeEvent(
      ev('objective.completed', { objectiveId: 'dare-allarme', objectivesCompleted: 1, objectivesTotal: 2, pointsAwarded: 10 }),
      catalog,
    )
    expect(d).toEqual({ text: "Obiettivo raggiunto: Dare l'allarme (1 di 2)", tone: 'ok', points: 10 })
  })

  it('scelta sbagliata: tono di errore, nessun punto', () => {
    const d = describeEvent(ev('choice.made', { choiceId: 'tipo-estintore', optionId: 'acqua', correct: false, pointsAwarded: 0 }), catalog)
    expect(d.tone).toBe('errore')
    expect(d.text).toBe("Scelta sbagliata: Scelta dell'estintore, acqua")
    expect(d.points).toBeUndefined()
  })

  it('errore e zona di pericolo con le etichette del catalogo', () => {
    expect(describeEvent(ev('error.committed', { errorCode: 'estintore-acqua-su-quadro-elettrico' }), catalog).text).toBe(
      'Errore: Acqua su incendio elettrico',
    )
    expect(describeEvent(ev('safety_distance.violated', { zoneId: 'zona-fumo-denso' }), catalog).text).toBe(
      'Entrato in zona di pericolo: Zona di fumo denso',
    )
  })

  it('codice assente dal catalogo: si mostra il codice grezzo (contratto)', () => {
    expect(describeEvent(ev('error.committed', { errorCode: 'codice-nuovo' }), catalog).text).toBe('Errore: codice-nuovo')
  })

  it('fine scenario: superato, non superato, interrotto dallo studente', () => {
    expect(describeEvent(ev('scenario.ended', { reason: 'completed', outcome: 'passed' }), catalog)).toMatchObject({
      text: 'Scenario completato: superato',
      tone: 'ok',
    })
    expect(describeEvent(ev('scenario.ended', { reason: 'completed', outcome: 'failed' }), catalog).tone).toBe('errore')
    expect(describeEvent(ev('scenario.ended', { reason: 'aborted_by_participant', outcome: null }), catalog).text).toBe(
      'Scenario interrotto dallo studente',
    )
  })

  it('catalogo mancante o rovinato: nessun crash', () => {
    const empty = buildCatalog(null)
    expect(describeEvent(ev('objective.completed', { objectiveId: 'x' }), empty).text).toBe('Obiettivo raggiunto: x')
  })
})

describe('elapsedMs (tempo trascorso, RF-16)', () => {
  const base = { id: 'a1', attempt_number: 1, started_at: '2026-12-10T10:15:00Z', ended_at: null, completion_time_ms: null }

  it('in corso: adesso meno inizio', () => {
    expect(elapsedMs(base, Date.parse('2026-12-10T10:19:07Z'))).toBe(247_000)
  })

  it('orologio del visore avanti: mai negativo', () => {
    expect(elapsedMs(base, Date.parse('2026-12-10T10:14:00Z'))).toBe(0)
  })

  it('finito: vale il tempo calcolato dal visore', () => {
    expect(elapsedMs({ ...base, ended_at: '2026-12-10T10:30:00Z', completion_time_ms: 412_300 }, Date.now())).toBe(412_300)
  })
})

describe('aggiornamenti in tempo reale', () => {
  it('currentAttempt sceglie il tentativo con il numero più alto', () => {
    const a = { id: 'a', attempt_number: 1, started_at: '', ended_at: null, completion_time_ms: null }
    const b = { ...a, id: 'b', attempt_number: 2 }
    expect(currentAttempt([b, a])?.id).toBe('b')
    expect(currentAttempt([])).toBeUndefined()
  })

  it('upsertById aggiorna senza doppioni', () => {
    const list = upsertById([{ id: 'a', v: 1 }], { id: 'a', v: 2 })
    expect(list).toEqual([{ id: 'a', v: 2 }])
    expect(upsertById(list, { id: 'b', v: 1 })).toHaveLength(2)
  })

  it('addEvents ignora i doppioni e tiene il più recente in testa', () => {
    let list = addEvents([], [ev('scenario.started', {}, 1)])
    list = addEvents(list, [ev('choice.made', {}, 3), ev('objective.completed', {}, 2)])
    list = addEvents(list, [ev('choice.made', {}, 3)])
    expect(list.map((e) => e.seq)).toEqual([3, 2, 1])
  })

  it('RF-16: oltre 50 eventi il primo obiettivo raggiunto resta nell’elenco', () => {
    let list = addEvents([], [ev('objective.completed', { objectiveId: 'dare-allarme' }, 1)])
    for (let seq = 2; seq <= 80; seq++) list = addEvents(list, [ev('choice.made', {}, seq)])
    expect(list).toHaveLength(80)
    expect(list.at(-1)?.type).toBe('objective.completed')
  })
})

describe('errori critici ed etichette delle opzioni (RF-14, RNF-14)', () => {
  const c = buildCatalog({
    choices: [{ id: 'mezzo', label: 'Mezzo', options: ['acqua', { id: 'co2', label: 'Estintore a CO2' }] }],
    errors: [{ code: 'grave', label: 'Errore grave', critical: true }, { code: 'lieve', label: 'Errore lieve' }],
    zones: [{ id: 'fiamme', label: 'Troppo vicino', critical: true }],
  })
  it('un errore critico si riconosce dal catalogo', () => {
    expect(describeEvent(ev('error.committed', { errorCode: 'grave' }), c)).toMatchObject({ text: 'Errore critico: Errore grave', critical: true })
    expect(describeEvent(ev('error.committed', { errorCode: 'lieve' }), c)).toMatchObject({ text: 'Errore: Errore lieve', critical: false })
    expect(describeEvent(ev('safety_distance.violated', { zoneId: 'fiamme' }), c).critical).toBe(true)
    expect(describeEvent(ev('error.committed', { errorCode: 'mai-visto', critical: true }), c).critical).toBe(true)
  })
  it('opzione con etichetta, o il codice se non ce l\'ha', () => {
    expect(describeEvent(ev('choice.made', { choiceId: 'mezzo', optionId: 'co2', correct: true }), c).text).toBe('Scelta corretta: Mezzo, Estintore a CO2')
    expect(describeEvent(ev('choice.made', { choiceId: 'mezzo', optionId: 'acqua', correct: false }), c).text).toBe('Scelta sbagliata: Mezzo, acqua')
  })
})
