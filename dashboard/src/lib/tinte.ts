// Tinte e disegni delle copertine (DESIGN.md, "Tinte delle classi"). Ogni classe ha i suoi,
// salvati nel database (punto 4, migrazione 19) e scelti con il pennello; per le classi già
// create la migrazione ha salvato quelli che prima si ricavavano dall'id (classLook). Gli scenari hanno un disegno proprio dedotto dalla situazione; uno scenario
// nuovo senza disegno usa quello generico. Funzioni pure, testate in tinte.test.ts.

export interface Tinta {
  nome: string
  /** Sfumatura della copertina: dallo scuro sotto il nome al vivo sotto il disegno. */
  sfumatura: string
  /** Tinta piena (etichette del Calendario, pulsanti dentro la classe). */
  piena: string
  /** Colore del testo sulla tinta piena. */
  testo: string
  chiaro: string
  medio: string
  scuro: string
}

export const TINTE: Tinta[] = [
  { nome: 'Blu', sfumatura: '#101d6b,#2443e0 55%,#4a74ff', piena: '#2b50ff', testo: '#fff', chiaro: '#d6deff', medio: '#8fa5ff', scuro: '#1a35b5' },
  { nome: 'Arancione', sfumatura: '#7a1f08,#c2410f 55%,#ff7a45', piena: '#c2410f', testo: '#fff', chiaro: '#ffe3d8', medio: '#ffb296', scuro: '#b93c14' },
  { nome: 'Verde', sfumatura: '#04392a,#0a7a50 55%,#17b878', piena: '#0a7a50', testo: '#fff', chiaro: '#d2f5e4', medio: '#79d8ae', scuro: '#07664a' },
  { nome: 'Giallo', sfumatura: '#ee9500,#ffbe1f 55%,#ffd95e', piena: '#ffbe1f', testo: '#141416', chiaro: '#fff6d9', medio: '#e39a00', scuro: '#6d4600' },
  { nome: 'Rosa', sfumatura: '#6b0f3a,#c22763 55%,#f95f98', piena: '#b81f5b', testo: '#fff', chiaro: '#ffdfea', medio: '#ffa3c4', scuro: '#a11d55' },
  { nome: 'Notte', sfumatura: '#070b1d,#18224a 55%,#3a4a8c', piena: '#18224a', testo: '#fff', chiaro: '#dce1f7', medio: '#7381b5', scuro: '#3b4878' },
]

/** Disegni delle classi, in ordine: d0…d5 in components/formatore/Disegni.tsx. */
export const DISEGNI = ['Casco', 'Furgone', 'Scatole', 'Cono', 'Muletto', 'Fabbrica'] as const

export interface Aspetto {
  tinta: number
  disegno: string
}

/** Numero stabile ricavato da un testo (FNV-1a): la stessa classe ha sempre lo stesso aspetto. */
export function hashOf(text: string): number {
  let h = 0x811c9dc5
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i)
    h = Math.imul(h, 0x01000193)
  }
  return h >>> 0
}

export function classLook(classId: string): Aspetto {
  const h = hashOf(classId)
  return { tinta: h % TINTE.length, disegno: `d${Math.floor(h / TINTE.length) % DISEGNI.length}` }
}

/** Aspetto salvato di una classe; senza valori salvati, quello ricavato dall'id. */
export function lookOf(c: { id: string; cover_tint?: number | null; cover_drawing?: number | null }): Aspetto {
  if (c.cover_tint == null || c.cover_drawing == null) return classLook(c.id)
  return { tinta: c.cover_tint, disegno: `d${c.cover_drawing}` }
}

/** "d3" → 3: il numero del disegno salvato nel database. */
export function drawingIndex(disegno: string): number {
  const n = Number(disegno.slice(1))
  return Number.isInteger(n) && n >= 0 && n < DISEGNI.length ? n : 0
}

/** Disegno e tinta dello scenario giocato, dedotti dalla situazione (il catalogo non li ha). */
export function situationLook(situationId: string | null | undefined): Aspetto {
  const id = situationId ?? ''
  if (/ciabatta|presa|ricarica|batteri/.test(id)) return { tinta: 1, disegno: 's1' }
  if (/quadro|elettric/.test(id)) return { tinta: 3, disegno: 's2' }
  if (/liquid|solvent/.test(id)) return { tinta: 4, disegno: 's5' }
  if (/scaffal/.test(id)) return { tinta: 0, disegno: 's4' }
  if (/carton|rifiut/.test(id)) return { tinta: 2, disegno: 's3' }
  if (!id) return { tinta: 5, disegno: 's0' }
  return { tinta: 5, disegno: 'sg' }
}

/** Variabili CSS di una copertina (--sf, --a, --b, --d, --c, --ct). */
export function tintVars(i: number): Record<string, string> {
  const t = TINTE[((i % TINTE.length) + TINTE.length) % TINTE.length]
  return { '--sf': t.sfumatura, '--a': t.chiaro, '--b': t.medio, '--d': t.scuro, '--c': t.piena, '--ct': t.testo }
}
