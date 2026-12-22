// Test dei contatti del formatore (RF-45).
import { describe, expect, it } from 'vitest'
import { BIO_MAX, controllaContatti } from './contatti'

describe('controllaContatti (RF-45)', () => {
  it('i due campi sono facoltativi', () => {
    expect(controllaContatti({ bio: '', email: '  ' })).toEqual({})
  })
  it('controlla la forma dell’email', () => {
    expect(controllaContatti({ bio: '', email: 'marco@esempio.it' })).toEqual({})
    expect(controllaContatti({ bio: '', email: 'marco@esempio' }).email).toBeTruthy()
    expect(controllaContatti({ bio: '', email: 'due parole@esempio.it' }).email).toBeTruthy()
  })
  it('limita la descrizione', () => {
    expect(controllaContatti({ bio: 'a'.repeat(BIO_MAX), email: '' })).toEqual({})
    expect(controllaContatti({ bio: 'a'.repeat(BIO_MAX + 1), email: '' }).bio).toBeTruthy()
  })
})
