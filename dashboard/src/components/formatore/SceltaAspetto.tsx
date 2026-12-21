// Scelta di colore e disegno della copertina di una classe (punto 4 di docs/da-fare.md), come nel
// pannello del pennello delle anteprime classi.html e classe.html: 6 tinte e 6 disegni.
// L'immagine propria (punto 5) arriva più avanti: finché non funziona, qui non c'è.
import type { CSSProperties } from 'react'
import { DISEGNI, TINTE, tintVars, type Aspetto } from '../../lib/tinte'

export function SceltaAspetto({ aspetto, onChange }: { aspetto: Aspetto; onChange: (a: Aspetto) => void }) {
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
            aria-pressed={aspetto.tinta === i}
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
            aria-pressed={aspetto.disegno === `d${i}`}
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
