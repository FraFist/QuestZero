// Date a voce nelle pagine del formatore (fuso di Roma).
import { describe, expect, it } from 'vitest'
import { clock, dayKey, dayTitle, longDate, ora, relDay, whenAt } from './quando'

const now = new Date('2026-12-21T10:00:00+01:00')

describe('quando', () => {
  it('dayKey usa il giorno di Roma, anche a mezzanotte passata', () => {
    expect(dayKey('2026-12-21T23:30:00Z')).toBe('2026-12-22')
  })
  it('ora senza zero davanti', () => {
    expect(clock('2026-12-22T08:00:00Z')).toBe('9:00')
  })
  it('oggi, domani, ieri e le altre date', () => {
    expect(relDay('2026-12-21T15:00:00+01:00', now)).toBe('oggi')
    expect(relDay('2026-12-22T09:00:00+01:00', now)).toBe('domani')
    expect(relDay('2026-12-20T09:00:00+01:00', now)).toBe('ieri')
    expect(relDay('2026-12-18T09:00:00+01:00', now)).toBe('18 dicembre')
    expect(relDay('2027-01-07T14:00:00+01:00', now)).toBe('giovedì 7 gennaio 2027')
  })
  it('nei sette giorni dopo il giorno della settimana, poi anche la data (punto 1b)', () => {
    expect(relDay('2026-12-24T14:00:00+01:00', now)).toBe('giovedì')
    expect(relDay('2026-12-27T14:00:00+01:00', now)).toBe('domenica')
    expect(relDay('2026-12-28T14:00:00+01:00', now)).toBe('lunedì 28 dicembre')
  })
  it('ore piene senza :00 nelle frasi', () => {
    expect(ora('2026-12-22T08:00:00Z')).toBe('9')
    expect(ora('2026-12-22T13:30:00Z')).toBe('14:30')
  })
  it('whenAt: cosa, poi quando', () => {
    expect(whenAt('2026-12-22T09:00:00+01:00', now)).toBe('domani alle 9')
    expect(whenAt('2026-12-24T14:30:00+01:00', now)).toBe('giovedì alle 14:30')
    expect(whenAt('2027-01-07T14:00:00+01:00', now)).toBe('giovedì 7 gennaio 2027 alle 14')
  })
  it('titoli dei gruppi per giorno', () => {
    expect(dayTitle('2026-12-21T09:00:00+01:00', now)).toBe('Oggi')
    expect(dayTitle('2026-12-18T09:00:00+01:00', now)).toBe('Venerdì 18 dicembre')
  })
  it('data lunga', () => {
    expect(longDate('2026-12-04T10:00:00+01:00')).toBe('4 dicembre 2026')
  })
})
