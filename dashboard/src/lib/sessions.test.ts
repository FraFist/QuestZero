import { describe, expect, it, vi } from 'vitest'

vi.mock('./supabase', () => ({ supabase: {} }))

const {
  allowedSituations,
  formatPairingCode,
  msUntil,
  participantLabel,
  situationIcon,
  situationText,
  situationsOf,
  sortByStatus,
  statusLabel,
  studentStatuses,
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

  it('testo della sessione: etichetta, "estratta a caso" per Casuale, codice se sconosciuta', () => {
    const list = situationsOf(catalog)
    expect(situationText('quadro-elettrico', false, list)).toBe('Quadro elettrico in fiamme')
    expect(situationText('quadro-elettrico', true, list)).toBe('Quadro elettrico in fiamme (estratta a caso)')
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
  })
})

describe('stato degli studenti in Nuova sessione VR', () => {
  const a = (participant_id: string, outcome: string | null, extra: Partial<{ scenario_id: string; ended_at: string | null; end_reason: string | null }> = {}) => ({
    participant_id,
    scenario_id: 'incendio-magazzino',
    ended_at: '2026-12-18T10:00:00Z',
    end_reason: 'completed',
    outcome,
    ...extra,
  })

  it('completato con un tentativo superato, da ripetere senza, da fare senza tentativi conclusi', () => {
    const st = studentStatuses(
      [
        a('p1', 'failed'),
        a('p1', 'passed'),
        a('p2', 'failed'),
        a('p3', null, { end_reason: 'aborted_by_participant' }),
        a('p4', null, { ended_at: null }),
        a('p5', 'passed', { scenario_id: 'altro' }),
        a('p6', 'passed', { end_reason: 'aborted_by_participant' }),
      ],
      'incendio-magazzino',
    )
    expect(st.get('p1')).toBe('completato')
    expect(st.get('p2')).toBe('da-ripetere')
    expect(st.get('p3')).toBe('da-ripetere')
    expect(st.has('p4')).toBe(false)
    expect(st.has('p5')).toBe(false)
    expect(st.get('p6')).toBe('da-ripetere')
  })

  it('un superato resta completato anche se dopo ne fallisce un altro', () => {
    expect(studentStatuses([a('p1', 'passed'), a('p1', 'failed')], 'incendio-magazzino').get('p1')).toBe('completato')
  })

  it('in cima chi deve ancora farlo, poi da ripetere, poi completati; a parità per codice', () => {
    const st = new Map([
      ['b', 'completato' as const],
      ['c', 'da-ripetere' as const],
    ])
    const list = [
      { id: 'b', label: 'MR-001' },
      { id: 'c', label: 'MR-002' },
      { id: 'd', label: 'MR-004' },
      { id: 'e', label: 'MR-003' },
    ]
    expect(sortByStatus(list, st).map((s) => s.label)).toEqual(['MR-003', 'MR-004', 'MR-002', 'MR-001'])
  })

  it('icone diverse per situazioni diverse', () => {
    expect(situationIcon('ciabatta-imballaggi')).toBe('presa')
    expect(situationIcon('quadro-elettrico')).toBe('fulmine')
    expect(situationIcon('incendio-liquido-merci')).toBe('goccia')
    expect(situationIcon('rifiuti-uscita')).toBe('fiamma')
  })
})
