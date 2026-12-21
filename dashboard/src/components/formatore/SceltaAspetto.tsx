// Scelta di colore e disegno della copertina di una classe (punto 4 di docs/da-fare.md), come nel
// pannello del pennello delle anteprime classi.html e classe.html: 6 tinte e 6 disegni.
// Sotto, l'immagine propria (punto 5): con l'immagine, colore e disegno non si vedono.
import type { CSSProperties } from 'react'
import { DISEGNI, TINTE, tintVars, type Aspetto } from '../../lib/tinte'
import { COVER_MAX_MB, IMAGE_TYPES } from '../../lib/immagini'
import { FIcona } from './FIcona'

export function SceltaAspetto({
  aspetto,
  onChange,
  conImmagine = false,
}: {
  aspetto: Aspetto
  onChange: (a: Aspetto) => void
  /** Con l'immagine propria nessun colore e nessun disegno risultano scelti. */
  conImmagine?: boolean
}) {
  return (
    <div className="f-scelta">
      <h3>Colore</h3>
      <div className="f-scelte">
        {TINTE.map((t, i) => (
          <button
            key={t.nome}
            type="button"
            style={tintVars(i) as CSSProperties}
            aria-label={t.nome}
            title={t.nome}
            aria-pressed={!conImmagine && aspetto.tinta === i}
            onClick={() => onChange({ ...aspetto, tinta: i })}
          />
        ))}
      </div>
      <h3>Disegno</h3>
      <div className="f-scelte">
        {DISEGNI.map((d, i) => (
          <button
            key={d}
            type="button"
            style={tintVars(aspetto.tinta) as CSSProperties}
            aria-label={d}
            title={d}
            aria-pressed={!conImmagine && aspetto.disegno === `d${i}`}
            onClick={() => onChange({ ...aspetto, disegno: `d${i}` })}
          >
            <svg viewBox="0 0 120 100" aria-hidden="true" focusable="false">
              <use href={`#d${i}`} />
            </svg>
          </button>
        ))}
      </div>
    </div>
  )
}

/**
 * Immagine propria del banner (punto 5): caricarla, spostarla in alto o in basso, toglierla.
 * Il file si controlla qui (tipo e peso); caricamento e salvataggio li fa chi usa il componente.
 */
export function SceltaImmagine({
  hasImage,
  position,
  busy,
  error,
  onFile,
  onPosition,
  onRemove,
}: {
  hasImage: boolean
  position: number
  busy: boolean
  error: string | null
  onFile: (file: File) => void
  onPosition: (n: number) => void
  onRemove: () => void
}) {
  return (
    <div className="f-scelta f-img">
      <h3>Immagine tua</h3>
      <label className="f-btn f-due f-carica">
        <FIcona name="carica" />
        {busy ? 'Caricamento…' : hasImage ? 'Cambia immagine' : 'Carica un’immagine'}
        <input
          type="file"
          accept={IMAGE_TYPES.join(',')}
          disabled={busy}
          onChange={(e) => {
            const f = e.target.files?.[0]
            e.target.value = ''
            if (f) onFile(f)
          }}
        />
      </label>
      <p className="f-aiu">JPG, PNG o WebP, fino a {COVER_MAX_MB} MB.</p>
      {error && (
        <p className="f-err" role="alert">
          {error}
        </p>
      )}
      {hasImage && (
        <>
          <label className="f-sposta">
            Sposta in alto o in basso
            <input type="range" min={0} max={100} value={position} onChange={(e) => onPosition(Number(e.target.value))} />
          </label>
          <button className="f-txt" type="button" disabled={busy} onClick={onRemove}>
            Togli l’immagine
          </button>
        </>
      )}
    </div>
  )
}
