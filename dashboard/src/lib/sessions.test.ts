import { describe, expect, it, vi } from 'vitest'

vi.mock('./supabase', () => ({ supabase: {} }))

const { formatPairingCode, msUntil, situationText, situationsOf, statusLabel } = await import('./sessions')

describe('codice di abbinamento (RF-11, contratto "Avvio sul visore")', () => {
  it('si mostra in due gruppi da tre cifre', () => {
    expect(formatPairingCode('482913')).toBe('482 913')
    expect(formatPairingCode('007001')).toBe('007 001')
  })

  it('il tempo rimasto scende fino a zero e non diventa negativo', () => {
    const expires = '2026-11-25T10:10:00Z'
    expect(msUntil(expires, Date.parse('2026-11-25T10:00:00Z'))).toBe(600_000)
    expect(msUntil(expires, Date.parse('2026-11-25T10:09:59Z'))).toBe(1_000)
    expect(msUntil(expires, Date.parse('2026-11-25T10:11:00Z'))).toBe(0)
  })
})

describe('statusLabel (RF-23)', () => {
  it('traduce i tre stati della sessione', () => {
    expect(statusLabel('waiting')).toBe('In attesa del visore')
    expect(statusLabel('active')).toBe('In corso')
    expect(statusLabel('closed')).toBe('Chiusa')
  })
})

describe('situazioni dal catalogo (RF-37)', () => {
  const catalog = {
    situations: [
      { id: 'ciabatta-imballaggi', label: 'Ciabatta sovraccarica', description: 'Area imballaggi' },
      { id: 'quadro-elettrico', label: 'Quadro elettrico in fiamme' },
      { id: 'senza-etichetta' },
      'non un oggetto',
    ],
  }

  it('legge solo le voci con id ed etichetta', () => {
    expect(situationsOf(catalog)).toEqual([
      { id: 'ciabatta-imballaggi', label: 'Ciabatta sovraccarica', description: 'Area imballaggi' },
      { id: 'quadro-elettrico', label: 'Quadro elettrico in fiamme', description: null },
    ])
  })

  it('un catalogo senza situazioni dà un elenco vuoto (niente menu)', () => {
    expect(situationsOf({})).toEqual([])
    expect(situationsOf(null)).toEqual([])
  })

  it('testo della sessione: etichetta, "estratta a caso" per Casuale, codice se sconosciuta', () => {
    const list = situationsOf(catalog)
    expect(situationText('quadro-elettrico', false, list)).toBe('Quadro elettrico in fiamme')
    expect(situationText('quadro-elettrico', true, list)).toBe('Quadro elettrico in fiamme (estratta a caso)')
    expect(situationText('nuova', false, list)).toBe('nuova')
    expect(situationText(null, false, list)).toBeNull()
  })
})
