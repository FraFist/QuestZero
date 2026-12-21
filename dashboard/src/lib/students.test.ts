import { describe, expect, it, vi } from 'vitest'

// students.ts importa il client Supabase, che senza .env.local si ferma: qui non serve.
vi.mock('./supabase', () => ({ supabase: {} }))

const { searchByCode, validateStudentForm, registerErrorFromResponse } = await import('./students')

describe('validateStudentForm (RF-20: codice obbligatorio, email facoltativa)', () => {
  it('codice valido senza email: nessun errore', () => {
    expect(validateStudentForm('P-0042', '')).toEqual({})
  })

  it('codice con spazi intorno: viene accettato (si tolgono gli spazi)', () => {
    expect(validateStudentForm('  P-0042 ', '')).toEqual({})
  })

  it('codice mancante: errore sul codice', () => {
    expect(validateStudentForm('', '').participantCode).toMatch(/Scrivi il codice/)
  })

  it('codice con caratteri non ammessi o troppo lungo: errore sul codice (RNF-19: mai un\'email)', () => {
    expect(validateStudentForm('mario@rossi.it', '').participantCode).toBeDefined()
    expect(validateStudentForm('P 42', '').participantCode).toBeDefined()
    expect(validateStudentForm('x'.repeat(33), '').participantCode).toBeDefined()
  })

  it('email scritta male: errore sull\'email', () => {
    expect(validateStudentForm('P-0042', 'mario.rossi').email).toMatch(/@/)
  })

  it('email corretta: nessun errore', () => {
    expect(validateStudentForm('P-0042', 'mario.rossi@esempio.it')).toEqual({})
  })
})

describe('registerErrorFromResponse (risposte di invite-participant)', () => {
  it('409 codice già usato: errore sul campo codice', () => {
    expect(registerErrorFromResponse(409, 'code_taken')).toMatchObject({ ok: false, field: 'participantCode' })
  })

  it('409 email già usata: errore sul campo email', () => {
    expect(registerErrorFromResponse(409, 'email_taken')).toMatchObject({ ok: false, field: 'email' })
  })

  it('403: solo i formatori registrano studenti (RF-22)', () => {
    const r = registerErrorFromResponse(403, 'forbidden')
    expect(r.ok).toBe(false)
    if (!r.ok) expect(r.message).toMatch(/Solo un formatore/)
  })

  it('errore sconosciuto: messaggio generico', () => {
    const r = registerErrorFromResponse(500, 'server_error')
    if (!r.ok) expect(r.message).toMatch(/Riprova/)
  })
})

describe('validateStudentForm con nome e cognome (RF-20, punto 1)', () => {
  it('chiede nome e cognome quando il modulo li ha', () => {
    expect(validateStudentForm('P-1', '', '', { firstName: ' ', lastName: '' })).toEqual({
      firstName: 'Scrivi il nome.',
      lastName: 'Scrivi il cognome.',
    })
    expect(validateStudentForm('P-1', '', '', { firstName: 'Anna', lastName: 'Neri' })).toEqual({})
  })
})

describe('validateStudentForm con password iniziale (RF-35)', () => {
  it('password solo insieme all’email, almeno 8 caratteri', () => {
    expect(validateStudentForm('P-1', 'a@b.it', 'abcdefgh')).toEqual({})
    expect(validateStudentForm('P-1', '', 'abcdefgh').password).toMatch(/email/)
    expect(validateStudentForm('P-1', 'a@b.it', 'abc').password).toMatch(/8/)
  })
})

describe('ricerca studenti per codice (RF-20)', () => {
  const list = [{ participant_code: 'OP-004' }, { participant_code: 'MR-014' }, { participant_code: null }]
  it('vuota mostra tutti, altrimenti cerca nel codice senza badare alle maiuscole', () => {
    expect(searchByCode(list, ' ')).toHaveLength(3)
    expect(searchByCode(list, 'op')).toEqual([{ participant_code: 'OP-004' }])
    expect(searchByCode(list, '4')).toHaveLength(2)
  })
})
