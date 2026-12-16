// Test di RF-35: creazione di account dall'amministratore.
import { describe, expect, it, vi } from 'vitest'
vi.mock('./supabase', () => ({ supabase: {} }))
import { passwordError, staffErrorFromResponse, suggestPassword, validateStaffForm } from './accounts'

describe('validateStaffForm (RF-35)', () => {
  it('accetta nome, email e password vuota (invito)', () => {
    expect(validateStaffForm('Anna Bianchi', 'anna@ente.it', '')).toEqual({})
  })
  it('segnala ogni campo sbagliato', () => {
    const e = validateStaffForm(' ', 'anna', '123')
    expect(Object.keys(e).sort()).toEqual(['email', 'name', 'password'])
  })
})

describe('password (RF-35)', () => {
  it('almeno 8 caratteri, facoltativa', () => {
    expect(passwordError('')).toBeNull()
    expect(passwordError('12345678')).toBeNull()
    expect(passwordError('1234567')).toMatch(/8/)
  })
  it('la password proposta è lunga 10 e senza caratteri ambigui', () => {
    let i = 0
    const p = suggestPassword(() => i++)
    expect(p).toHaveLength(10)
    expect(p).not.toMatch(/[0O1lI]/)
  })
})

describe('staffErrorFromResponse (RF-35)', () => {
  it('email già usata sul campo email', () => {
    expect(staffErrorFromResponse(409, 'email_taken')).toEqual({ ok: false, field: 'email', message: 'Esiste già un account con questa email.' })
  })
  it('permessi', () => {
    expect(staffErrorFromResponse(403, 'forbidden')).toMatchObject({ ok: false, message: expect.stringContaining('amministratore') })
  })
})
