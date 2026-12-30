import { describe, expect, it } from 'vitest'
import { leggiLink } from './linkEmail'

describe('leggiLink (RF-20: invito e recupero della password)', () => {
  it('riconosce invito e recupero', () => {
    expect(leggiLink('#access_token=a&type=recovery')).toEqual({ tipo: 'recovery', errore: null })
    expect(leggiLink('#access_token=a&type=invite')).toEqual({ tipo: 'invite', errore: null })
  })
  it('un link scaduto o già usato non chiede la password e spiega cosa fare', () => {
    const r = leggiLink('#error=access_denied&error_code=otp_expired&error_description=x&type=recovery')
    expect(r.tipo).toBeNull()
    expect(r.errore).toContain('non è più valido')
  })
  it('altri errori e indirizzi normali', () => {
    expect(leggiLink('#error=server_error').errore).toContain('non ha funzionato')
    expect(leggiLink('')).toEqual({ tipo: null, errore: null })
    expect(leggiLink('#type=magiclink')).toEqual({ tipo: null, errore: null })
  })
})
