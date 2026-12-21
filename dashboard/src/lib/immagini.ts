// Immagini caricate dal formatore (punti 5 e 7 di docs/da-fare.md): banner della classe fino a
// 10 MB, profilo fino a 5 MB, solo JPG, PNG o WebP. Funzioni pure: controlli e nomi dei file.
// Le regole vere sono nel database e in Storage (migrazione 22).

export const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp']
export const COVER_MAX_MB = 10
export const AVATAR_MAX_MB = 5

/** Errore da mostrare per il file scelto; null se va bene. */
export function checkImageFile(file: { type: string; size: number }, maxMb: number): string | null {
  if (!IMAGE_TYPES.includes(file.type)) return 'Usa un file JPG, PNG o WebP.'
  if (file.size > maxMb * 1024 * 1024) return `L’immagine supera ${maxMb} MB: scegline una più leggera.`
  return null
}

/** Percorso nuovo nello spazio file: <cartella>/<id a caso>.<estensione>. */
export function imagePath(folder: string, type: string, id: string): string {
  const ext = type === 'image/png' ? 'png' : type === 'image/jpeg' ? 'jpg' : 'webp'
  return `${folder}/${id}.${ext}`
}

/** Misure dopo il rimpicciolimento: dentro max×max, senza ingrandire. */
export function fitSize(w: number, h: number, max: number): { w: number; h: number } {
  const k = Math.min(1, max / Math.max(w, h))
  return { w: Math.max(1, Math.round(w * k)), h: Math.max(1, Math.round(h * k)) }
}

/** Posizione verticale dell'immagine nel banner, da 0 (in alto) a 100 (in basso). */
export function clampPosition(n: number): number {
  return Number.isFinite(n) ? Math.min(100, Math.max(0, Math.round(n))) : 50
}
