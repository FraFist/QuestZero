import { describe, expect, it } from 'vitest'
import { filtra, nomeDi, primi, raggruppa, sigla, ultimaProva, type RigaStudente } from './elencoStudenti'

const now = new Date('2026-12-21T15:00:00Z')
const riga = (p: Partial<RigaStudente> & { id: string }): RigaStudente => ({
  code: p.id.toUpperCase(),
  firstName: null,
  lastName: null,
  classes: [],
  esito: 'no',
  errors: 0,
  lastAt: null,
  ...p,
})
const A = { id: 'a', name: 'Alfa' }
const B = { id: 'b', name: 'Beta' }

describe('ultima prova dello studente (punto 16)', () => {
  const base = { ended_at: '2026-12-20T10:10:00Z', end_reason: 'completed', errors_total: 0, guided: false }
  it('vale la più recente, con il suo esito ed errori', () => {
    const m = ultimaProva(
      [
        { ...base, participant_id: 'p', started_at: '2026-12-18T10:00:00Z', outcome: 'passed' },
        { ...base, participant_id: 'p', started_at: '2026-12-20T10:00:00Z', outcome: 'failed', errors_total: 3 },
      ],
      now.getTime(),
    )
    expect(m.get('p')).toEqual({ esito: 'ko', errors: 3, at: '2026-12-20T10:00:00Z' })
  })
  it('una prova ancora in corso non conta, una abbandonata da ore è Interrotta', () => {
    const live = { participant_id: 'p', started_at: '2026-12-21T14:50:00Z', ended_at: null, end_reason: null, outcome: null, errors_total: 1, guided: false }
    const old = { ...base, participant_id: 'p', started_at: '2026-12-19T10:00:00Z', outcome: 'passed' }
    expect(ultimaProva([live, old], now.getTime()).get('p')?.esito).toBe('ok')
    expect(ultimaProva([{ ...live, started_at: '2026-12-21T09:00:00Z' }], now.getTime()).get('p')?.esito).toBe('in')
  })
})

describe('nome e sigla', () => {
  it('senza nome si usa il codice (decisione del 21/12)', () => {
    expect(nomeDi(riga({ id: 'op-004' }))).toBe('OP-004')
    expect(sigla(riga({ id: 'op-004' }))).toBe('OP')
  })
  it('con il nome: cognome prima, o nome prima', () => {
    const s = riga({ id: 'x', firstName: 'Mario', lastName: 'Rossi' })
    expect(nomeDi(s)).toBe('Rossi Mario')
    expect(nomeDi(s, true)).toBe('Mario Rossi')
    expect(sigla(s)).toBe('MR')
  })
})

describe('filtri e gruppi', () => {
  const list = [
    riga({ id: 'c3', classes: [A, B], esito: 'ko', errors: 2, lastAt: '2026-12-21T09:00:00Z' }),
    riga({ id: 'a1', classes: [A], esito: 'ok', lastAt: '2026-12-20T09:00:00Z' }),
    riga({ id: 'b2', esito: 'ko', errors: 4, lastAt: '2026-12-21T08:00:00Z' }),
    riga({ id: 'd4', classes: [B] }),
  ]
  it('filtra per classe, senza classe, esito e ricerca', () => {
    expect(filtra(list, { classe: 'a', esito: '', cerca: '' }).map((s) => s.id)).toEqual(['c3', 'a1'])
    expect(filtra(list, { classe: 'x', esito: '', cerca: '' }).map((s) => s.id)).toEqual(['b2'])
    expect(filtra(list, { classe: '', esito: 'ko', cerca: '' }).map((s) => s.id)).toEqual(['c3', 'b2'])
    expect(filtra(list, { classe: '', esito: '', cerca: 'd4' }).map((s) => s.id)).toEqual(['d4'])
  })
  it('per classe chi è in due classi compare sotto entrambe, Senza classe in fondo', () => {
    const g = raggruppa(list, 'classe', '', now)
    expect(g.map((x) => [x.title, x.rows.map((s) => s.id)])).toEqual([
      ['Alfa', ['a1', 'c3']],
      ['Beta', ['c3', 'd4']],
      ['Senza classe', ['b2']],
    ])
    // Con una classe scelta nel filtro si raggruppa solo sotto quella.
    expect(raggruppa(filtra(list, { classe: 'b', esito: '', cerca: '' }), 'classe', 'b', now).map((x) => x.title)).toEqual(['Beta'])
  })
  it('per esito: da ripetere con più errori in alto, poi interrotta, mai provato, superata', () => {
    const g = raggruppa(list, 'esito', '', now)
    expect(g.map((x) => x.title)).toEqual(['Da ripetere', 'Mai provato', 'Superata'])
    expect(g[0].rows.map((s) => s.id)).toEqual(['b2', 'c3'])
  })
  it('per prova più recente: oggi, ieri, poi Mai provato', () => {
    expect(raggruppa(list, 'recente', '', now).map((x) => x.title)).toEqual(['Oggi', 'Ieri', 'Mai provato'])
  })
  it('mostra le prime righe e dice se ce ne sono altre', () => {
    const g = raggruppa(list, 'classe', '', now)
    const p = primi(g, 3)
    expect(p.more).toBe(true)
    expect(p.groups.map((x) => x.rows.length)).toEqual([2, 1])
    expect(primi(g, 10).more).toBe(false)
  })
})
