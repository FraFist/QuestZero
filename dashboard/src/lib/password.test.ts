// RF-40: cambio della propria password con controllo di quella attuale.
import { describe, expect, it } from 'vitest'
import { checkPasswordChange, passwordChangeError } from './password'

describe('checkPasswordChange (RF-40)', () => {
  it('chiede la password attuale', () => {
    expect(checkPasswordChange('', 'nuovapass', 'nuovapass')?.field).toBe('current')
  })
  it('la nuova ha almeno 8 caratteri', () => {
    expect(checkPasswordChange('vecchia1', '1234567', '1234567')).toEqual({
      field: 'next',
      message: 'La nuova password deve avere almeno 8 caratteri.',
    })
  })
  it('le due nuove devono coincidere', () => {
    expect(checkPasswordChange('vecchia1', 'nuovapass', 'nuovapas')?.field).toBe('repeat')
  })
  it('la nuova deve essere diversa dalla attuale', () => {
    expect(checkPasswordChange('stessapass', 'stessapass', 'stessapass')?.message).toMatch(/uguale/)
  })
  it('tutto giusto: si può inviare', () => {
    expect(checkPasswordChange('vecchia1', 'nuovapass', 'nuovapass')).toBeNull()
  })
})

describe('passwordChangeError (RF-40)', () => {
  it('password attuale sbagliata', () => {
    expect(passwordChangeError('verify', { code: 'invalid_credentials', status: 400 })).toEqual({
      field: 'current',
      message: 'La password attuale non è giusta.',
    })
  })
  it('troppi tentativi', () => {
    expect(passwordChangeError('verify', { status: 429 }).message).toMatch(/aspetta/)
  })
  it('password debole o uguale, mai il testo tecnico', () => {
    expect(passwordChangeError('update', { code: 'weak_password' }).field).toBe('next')
    expect(passwordChangeError('update', { code: 'same_password' }).message).toMatch(/uguale/)
    expect(passwordChangeError('update', { code: 'unexpected_failure' }).message).toBe('Password non salvata. Riprova tra poco.')
  })
})
