// Disegni delle copertine (DESIGN.md): sei per le classi (d0…d5) e quelli degli scenari
// (s0 casuale, s1 ciabatta, s2 quadro elettrico, s3 cartone, s4 scaffalatura, s5 liquido, sg generico per scenari senza disegno, punto 14).
// Si disegnano una volta sola nella pagina e si richiamano con <use>, colorati dalle variabili
// --a, --b, --d della copertina.
import type { CSSProperties, ReactNode } from 'react'
import { tintVars, type Aspetto } from '../../lib/tinte'

export function DisegniDefs() {
  return (
    <svg width="0" height="0" style={{ position: 'absolute' }} aria-hidden="true" focusable="false">
      <defs>
        <g id="d0">
          <path fill="var(--a)" d="M16 72C16 42 34 24 58 24s40 18 41 40l17 6c4 2 3 8-2 8H20c-3 0-4-3-4-6z" />
          <path fill="var(--d)" d="M46 20h20c4 0 6 3 6 6l3 38h-7l-4-36H52l-4 36h-7l3-38c0-3 0-6 2-6z" />
          <path fill="var(--d)" d="M16 66h84l16 5c3 2 2 7-2 7H20c-3 0-4-3-4-6z" />
          <path fill="none" stroke="var(--a)" strokeWidth="4" strokeLinecap="round" d="M28 78c2 8 10 10 18 10s16-3 18-10" />
        </g>
        <g id="d1">
          <path fill="var(--a)" d="M8 36h62v44H8z" />
          <path fill="var(--b)" d="M74 50h22l16 16v14H74z" />
          <path fill="var(--d)" d="M82 56h11l9 10H82z" />
          <circle cx="28" cy="82" r="10" fill="var(--a)" />
          <circle cx="28" cy="82" r="4" fill="var(--d)" />
          <circle cx="92" cy="82" r="10" fill="var(--a)" />
          <circle cx="92" cy="82" r="4" fill="var(--d)" />
        </g>
        <g id="d2">
          <path fill="var(--a)" d="M12 52h40v36H12z" />
          <path fill="var(--b)" d="M56 52h40v36H56zM34 14h40v34H34z" />
          <path fill="var(--d)" d="M27 52h10v13H27zM71 52h10v13H71zM49 14h10v12H49z" />
        </g>
        <g id="d3">
          <path fill="var(--a)" d="M53 16h14l24 64H29z" />
          <path fill="var(--d)" d="m46 35-6 16h40l-6-16zM36.5 60 31 74h58l-5.5-14z" />
          <path fill="var(--a)" d="M18 78h84v10H18z" />
        </g>
        <g id="d4">
          <path fill="var(--a)" d="M70 12h6v76h-6zM82 12h5v76h-5z" />
          <path fill="var(--b)" d="M12 52h22l6-28h24v52H12z" />
          <path fill="var(--d)" d="M44 31h14v20H40z" />
          <path fill="var(--a)" d="M87 78h27v5H87z" />
          <path fill="var(--b)" d="M91 52h22v24H91z" />
          <circle cx="24" cy="79" r="9" fill="var(--a)" />
          <circle cx="24" cy="79" r="3.5" fill="var(--d)" />
          <circle cx="56" cy="79" r="9" fill="var(--a)" />
          <circle cx="56" cy="79" r="3.5" fill="var(--d)" />
        </g>
        <g id="d5">
          <path fill="var(--b)" d="M14 42 44 26v18l30-18v18l30-18v62H14z" />
          <path fill="var(--a)" d="M14 56h90v32H14zM88 6h12v50H88z" />
          <path fill="var(--d)" d="M24 64h12v10H24zM44 64h12v10H44zM64 64h12v10H64zM84 64h12v24H84z" />
        </g>
        <g id="s0">
          <path fill="var(--b)" d="m18 52 26-9a7 7 0 0 1 9 4l9 26a7 7 0 0 1-4 9l-26 9a7 7 0 0 1-9-4l-9-26a7 7 0 0 1 4-9z" />
          <circle fill="var(--d)" cx="29" cy="60" r="4" />
          <circle fill="var(--d)" cx="46" cy="75" r="4" />
          <rect fill="var(--a)" x="54" y="18" width="54" height="54" rx="10" />
          <g fill="var(--d)">
            <circle cx="68" cy="32" r="5" />
            <circle cx="94" cy="32" r="5" />
            <circle cx="81" cy="45" r="5" />
            <circle cx="68" cy="58" r="5" />
            <circle cx="94" cy="58" r="5" />
          </g>
        </g>
        <g id="s1">
          <path fill="none" stroke="var(--b)" strokeWidth="6" d="M42 56V34c0-14 20-14 20 0M98 68h24" />
          <rect fill="var(--a)" x="10" y="52" width="90" height="34" rx="9" />
          <g fill="var(--d)">
            <circle cx="54" cy="69" r="10" />
            <circle cx="80" cy="69" r="10" />
          </g>
          <rect fill="var(--b)" x="19" y="46" width="24" height="32" rx="6" />
          <g fill="var(--a)">
            <circle cx="50.5" cy="69" r="2" />
            <circle cx="57.5" cy="69" r="2" />
            <circle cx="76.5" cy="69" r="2" />
            <circle cx="83.5" cy="69" r="2" />
          </g>
          <rect fill="var(--b)" x="52" y="28" width="20" height="16" rx="4" />
        </g>
        <g id="s2">
          <rect fill="var(--b)" x="30" y="8" width="66" height="86" rx="6" />
          <rect fill="var(--a)" x="38" y="16" width="50" height="48" rx="3" />
          <path fill="var(--d)" d="M67 21 48 43h13l-4 16 20-23H63z" />
          <g fill="var(--d)">
            <rect x="40" y="72" width="8" height="14" rx="2" />
            <rect x="53" y="72" width="8" height="14" rx="2" />
            <rect x="66" y="72" width="8" height="14" rx="2" />
            <rect x="79" y="72" width="8" height="14" rx="2" />
          </g>
        </g>
        <g id="s3">
          <path fill="var(--b)" d="M20 52h38v36H20zM62 58h40v30H62z" />
          <path fill="var(--d)" d="M34 52h10v12H34zM77 58h10v10H77z" />
          <path fill="var(--a)" d="M58 8c4 12 20 18 20 34 0 12-9 20-20 20s-20-8-20-19c0-8 5-12 8-18 3 4 5 6 7 7 1-9 1-16 5-24z" />
          <path fill="var(--d)" d="M58 36c2 6 9 9 9 16 0 6-4 10-9 10s-9-4-9-9c0-7 7-10 9-17z" />
        </g>
        <g id="s4">
          <path fill="var(--b)" d="M16 10h7v80h-7zM97 10h7v80h-7z" />
          <path fill="var(--a)" d="M16 34h88v6H16zM16 62h88v6H16z" />
          <path fill="var(--b)" d="M28 18h22v16H28zM28 46h22v16H28zM28 74h22v16H28zM70 74h22v16H70z" />
          <path fill="var(--a)" d="M78 2c2 8 13 12 13 22 0 6-5 10-13 10s-13-5-13-11c0-5 3-8 5-12 2 3 3 4 5 5 0-6 1-10 3-14zM78 38c2 6 10 8 10 15 0 6-4 9-10 9s-10-4-10-9c0-6 8-9 10-15z" />
        </g>
        <g id="s5">
          <path fill="var(--b)" d="M50 10h22v8h14l10 12v52a6 6 0 0 1-6 6H36a6 6 0 0 1-6-6V28a10 10 0 0 1 10-10h10z" />
          <path fill="var(--d)" d="M56 24h22v6H56z" />
          <path fill="var(--a)" d="M63 38c4 10 15 17 15 28a15 15 0 0 1-30 0c0-11 11-18 15-28z" />
          <path fill="var(--a)" d="M10 88h100v5H10z" />
        </g>
        <g id="sg">
          <path fill="none" stroke="var(--d)" strokeWidth="6" strokeLinecap="round" d="M30 36c6-15 54-15 60 0" />
          <rect fill="var(--b)" x="12" y="34" width="96" height="46" rx="17" />
          <rect fill="var(--a)" x="22" y="43" width="34" height="27" rx="10" />
          <rect fill="var(--a)" x="64" y="43" width="34" height="27" rx="10" />
          <path fill="var(--d)" d="M50 80h20l-4 9H54z" />
        </g>
      </defs>
    </svg>
  )
}

/** Copertina con sfumatura e disegno (DESIGN.md, Copertine). */
export function Copertina({
  aspetto,
  className,
  foto,
  children,
}: {
  aspetto: Aspetto
  className?: string
  /** Immagine propria (punto 5): al posto del disegno, spostata in alto o in basso. */
  foto?: { url: string; pos: number } | null
  children?: ReactNode
}) {
  return (
    <div className={className ? `f-cop ${className}` : 'f-cop'} style={tintVars(aspetto.tinta) as CSSProperties}>
      {foto ? (
        <img className="f-foto" alt="" src={foto.url} style={{ objectPosition: `50% ${foto.pos}%` }} />
      ) : (
        <svg viewBox="0 0 120 100" aria-hidden="true" focusable="false">
          <use href={`#${aspetto.disegno}`} />
        </svg>
      )}
      {children}
    </div>
  )
}
