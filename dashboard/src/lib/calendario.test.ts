import { describe, expect, it } from 'vitest'
import { checkMeeting, monthGrid, monthKey, monthOf, monthTitle, romeInstant, romeParts, shiftMonth } from './calendario'

describe('mese del calendario (RF-41)', () => {
  it('dicembre 2026 parte da lunedì 30 novembre e finisce domenica 3 gennaio', () => {
    const g = monthGrid({ year: 2026, month: 11 })
    expect(g).toHaveLength(5)
    expect(g[0][0]).toBe('2026-11-30')
    expect(g[4][6]).toBe('2027-01-03')
    expect(g.every((w) => w.length === 7)).toBe(true)
  })
  it('un mese che inizia di lunedì non aggiunge giorni prima', () => {
    expect(monthGrid({ year: 2027, month: 1 })[0][0]).toBe('2027-02-01')
  })
  it('si sposta tra i mesi anche a cavallo dell’anno', () => {
    expect(shiftMonth({ year: 2026, month: 11 }, 1)).toEqual({ year: 2027, month: 0 })
    expect(shiftMonth({ year: 2027, month: 0 }, -1)).toEqual({ year: 2026, month: 11 })
    expect(monthKey(monthOf('2027-01-15'))).toBe('2027-01')
    expect(monthTitle({ year: 2026, month: 11 })).toBe('Dicembre 2026')
  })
})

describe('ora di Roma nel modulo', () => {
  it('le 9:00 di dicembre sono le 8:00 UTC, quelle di luglio le 7:00', () => {
    expect(romeInstant('2026-12-22', '09:00')).toBe('2026-12-22T08:00:00.000Z')
    expect(romeInstant('2027-07-01', '09:00')).toBe('2027-07-01T07:00:00.000Z')
  })
  it('rilegge giorno e ora a Roma', () => {
    expect(romeParts('2026-12-22T08:00:00.000Z')).toEqual({ day: '2026-12-22', time: '09:00' })
    expect(romeParts('2026-12-31T23:30:00.000Z')).toEqual({ day: '2027-01-01', time: '00:30' })
  })
})

describe('controllo del modulo', () => {
  const ok = { day: '2026-12-22', time: '09:00', place: 'Aula 2' }
  it('accetta un incontro completo di oggi o dopo', () => {
    expect(checkMeeting(ok, '2026-12-21')).toBeNull()
    expect(checkMeeting({ ...ok, day: '2026-12-21' }, '2026-12-21')).toBeNull()
  })
  it('rifiuta giorno mancante o passato, ora e luogo mancanti', () => {
    expect(checkMeeting({ ...ok, day: '' }, '2026-12-21')?.field).toBe('day')
    expect(checkMeeting({ ...ok, day: '2026-12-20' }, '2026-12-21')?.message).toMatch(/già passato/)
    expect(checkMeeting({ ...ok, time: '' }, '2026-12-21')?.field).toBe('time')
    expect(checkMeeting({ ...ok, place: '  ' }, '2026-12-21')?.field).toBe('place')
  })
})
