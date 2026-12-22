import { describe, expect, it, vi } from 'vitest'

vi.mock('./supabase', () => ({ supabase: {} }))

const {
  allowedSituations,
  formatPairingCode,
  msUntil,
  participantLabel,
  participantName,
  situationIcon,
  situationText,
  situationsOf,
  statusLabel,
  classeDellaSessione,
} = await import('./sessions')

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

  it('testo della sessione: etichetta, "estratto a caso" per Casuale, codice se sconosciuta', () => {
    const list = situationsOf(catalog)
    expect(situationText('quadro-elettrico', false, list)).toBe('Quadro elettrico in fiamme')
    expect(situationText('quadro-elettrico', true, list)).toBe('Quadro elettrico in fiamme (estratto a caso)')
    expect(situationText('nuova', false, list)).toBe('nuova')
    expect(situationText(null, false, list)).toBeNull()
  })
})

describe('situazioni abilitate per la classe (RF-39)', () => {
  const all = [
    { id: 'ciabatta-imballaggi', label: 'Ciabatta', description: null },
    { id: 'quadro-elettrico', label: 'Quadro', description: null },
  ]
  it('senza limiti della classe si propongono tutte', () => {
    expect(allowedSituations(all, null)).toEqual(all)
    expect(allowedSituations(all, undefined)).toEqual(all)
  })
  it('con i limiti della classe solo quelle abilitate, nell\'ordine del catalogo', () => {
    expect(allowedSituations(all, ['quadro-elettrico']).map((s) => s.id)).toEqual(['quadro-elettrico'])
    expect(allowedSituations(all, ['quadro-elettrico', 'ciabatta-imballaggi']).map((s) => s.id)).toEqual([
      'ciabatta-imballaggi',
      'quadro-elettrico',
    ])
  })
})

describe('chi è nel visore (RF-38)', () => {
  it('una sessione senza studente è di un ospite', () => {
    expect(participantLabel({ participant_id: null, participant: null })).toBe('Ospite')
  })
  it('altrimenti il codice dello studente', () => {
    expect(participantLabel({ participant_id: 'x', participant: { participant_code: 'MR-001' } })).toBe('MR-001')
    expect(participantLabel({ participant_id: 'x', participant: null })).toBe('Studente spostato')
    expect(participantName({ participant_id: 'x', participant: { participant_code: 'MR-001', first_name: 'Mario', last_name: 'Rossi' } })).toBe('Mario Rossi')
    expect(participantName({ participant_id: 'x', participant: { participant_code: 'MR-001', first_name: null, last_name: null } })).toBe('MR-001')
  })
})

describe('icone delle situazioni in Nuova sessione VR', () => {
  it('icone diverse per situazioni diverse', () => {
    expect(situationIcon('ciabatta-imballaggi')).toBe('presa')
    expect(situationIcon('quadro-elettrico')).toBe('fulmine')
    expect(situationIcon('incendio-liquido-merci')).toBe('goccia')
    expect(situationIcon('incendio-rifiuti')).toBe('fiamma')
    expect(situationIcon('caduta-dall-alto')).toBe('visore')
  })
})

describe('classe della sessione (RF-31)', () => {
  const classi = [
    { id: 'a', memberIds: ['uno', 'due'] },
    { id: 'b', memberIds: ['due', 'tre'] },
  ]
  it('con una classe nel filtro è quella', () => {
    expect(classeDellaSessione(classi, 'b', 'due')).toEqual({ cls: classi[1], scegli: false })
  })
  it('con tutte le classi è quella dello studente, se ne ha una sola', () => {
    expect(classeDellaSessione(classi, '', 'uno')).toEqual({ cls: classi[0], scegli: false })
  })
  it('se lo studente è in più classi va scelta', () => {
    expect(classeDellaSessione(classi, '', 'due')).toEqual({ cls: undefined, scegli: true })
  })
  it('senza classi, o per un ospite, resta senza classe', () => {
    expect(classeDellaSessione(classi, '', 'quattro')).toEqual({ cls: undefined, scegli: false })
    expect(classeDellaSessione(classi, '', '')).toEqual({ cls: undefined, scegli: false })
  })
})
