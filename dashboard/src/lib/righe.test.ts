import { describe, expect, it } from 'vitest'
import { GRUPPO, PAGINA, righePerId, tutteLeRighe } from './righe'

/** Finto database: come Supabase, mai più di 1000 righe per richiesta. */
const db = (n: number) => {
  const righe = Array.from({ length: n }, (_, i) => i)
  return async (da: number, a: number) => ({ data: righe.slice(da, Math.min(a + 1, da + 1000)), error: null })
}

describe('letture complete (RF-30)', () => {
  it.each([0, 999, 1000, 1001, 2500])('legge tutte le %i righe, una volta sola', async (n) => {
    const r = await tutteLeRighe(db(n))
    expect(r.error).toBe(false)
    expect(r.data).toEqual(Array.from({ length: n }, (_, i) => i))
  })

  it('se una pagina non arriva lo dice e tiene quello che ha letto', async () => {
    const ok = db(3000)
    const r = await tutteLeRighe(async (da, a) => (da >= PAGINA ? { data: null, error: 'rete' } : ok(da, a)))
    expect(r.error).toBe(true)
    expect(r.data).toHaveLength(PAGINA)
  })

  it('divide gli id in gruppi, senza ripetizioni né vuoti', async () => {
    const ids = Array.from({ length: 250 }, (_, i) => `id${i}`)
    const gruppi: number[] = []
    const r = await righePerId([...ids, 'id0', null, undefined], async (g) => {
      gruppi.push(g.length)
      return { data: g, error: null }
    })
    expect(gruppi).toEqual([GRUPPO, GRUPPO, 50])
    expect(r.data).toEqual(ids)
  })

  it('senza id non chiede niente; un gruppo fallito si segnala', async () => {
    expect(await righePerId([], () => Promise.reject(new Error('mai')))).toEqual({ data: [], error: false })
    const ids = Array.from({ length: 150 }, (_, i) => `id${i}`)
    const r = await righePerId(ids, async (g) => (g.length < GRUPPO ? { data: null, error: 'x' } : { data: g, error: null }))
    expect(r.error).toBe(true)
    expect(r.data).toHaveLength(GRUPPO)
  })
})
