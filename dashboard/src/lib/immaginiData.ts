// Caricare, mostrare e togliere le immagini (migrazione 22). Prima di caricare, l'immagine si
// rimpicciolisce nel browser: il banner a 1600 px, il profilo a 256 px. Si mostrano con link
// firmati che scadono dopo un'ora, perché gli spazi file sono privati.
import { useEffect, useState } from 'react'
import { supabase } from './supabase'
import { fitSize, imagePath } from './immagini'

export type Bucket = 'copertine' | 'profili'

/** Rimpicciolisce l'immagine (WebP se il browser lo sa fare, altrimenti PNG). */
export async function resizeImage(file: Blob, max: number, square = false): Promise<Blob> {
  const bitmap = await createImageBitmap(file)
  const side = Math.min(bitmap.width, bitmap.height)
  const src = square
    ? { x: (bitmap.width - side) / 2, y: (bitmap.height - side) / 2, w: side, h: side }
    : { x: 0, y: 0, w: bitmap.width, h: bitmap.height }
  const out = fitSize(src.w, src.h, max)
  const canvas = document.createElement('canvas')
  canvas.width = out.w
  canvas.height = out.h
  canvas.getContext('2d')?.drawImage(bitmap, src.x, src.y, src.w, src.h, 0, 0, out.w, out.h)
  bitmap.close()
  return new Promise((resolve, reject) =>
    canvas.toBlob((b) => (b ? resolve(b) : reject(new Error('immagine'))), 'image/webp', 0.85),
  )
}

/** Carica l'immagine nella cartella; restituisce il percorso, o null se non riesce. */
export async function uploadImage(bucket: Bucket, folder: string, blob: Blob): Promise<string | null> {
  const path = imagePath(folder, blob.type, crypto.randomUUID())
  const { error } = await supabase.storage.from(bucket).upload(path, blob, { contentType: blob.type, upsert: false })
  return error ? null : path
}

/** Toglie il file; se non riesce resta un file in più, senza danni per chi usa la pagina. */
export async function removeImage(bucket: Bucket, path: string | null | undefined): Promise<void> {
  if (path) await supabase.storage.from(bucket).remove([path])
}

/** Mette o toglie l'immagine del banner della classe. */
export async function setClassCover(classId: string, path: string | null, position = 50): Promise<boolean> {
  const { data, error } = await supabase
    .from('classes')
    .update({ cover_image: path, cover_position: position })
    .eq('id', classId)
    .select('id')
  return !error && (data ?? []).length === 1
}

export async function setCoverPosition(classId: string, position: number): Promise<boolean> {
  const { error } = await supabase.from('classes').update({ cover_position: position }).eq('id', classId)
  return !error
}

/** Mette o toglie la propria immagine del profilo (funzione set_my_avatar). */
export async function setMyAvatar(path: string | null): Promise<boolean> {
  const { data, error } = await supabase.rpc('set_my_avatar', { p_path: path ?? '' })
  return !error && data === true
}

/** Link firmati per più file dello stesso spazio; i percorsi vuoti restano fuori. */
export function useSignedUrls(bucket: Bucket, paths: (string | null | undefined)[]): Map<string, string> {
  const key = [...new Set(paths.filter((p): p is string => Boolean(p)))].sort().join('|')
  const [urls, setUrls] = useState<{ key: string; map: Map<string, string> }>({ key: '', map: new Map() })
  useEffect(() => {
    if (!key) return
    let current = true
    void supabase.storage
      .from(bucket)
      .createSignedUrls(key.split('|'), 3600)
      .then(({ data }) => {
        if (!current) return
        const map = new Map<string, string>()
        for (const d of data ?? []) if (d.path && d.signedUrl) map.set(d.path, d.signedUrl)
        setUrls({ key, map })
      })
    return () => {
      current = false
    }
  }, [bucket, key])
  return urls.key === key ? urls.map : new Map()
}
