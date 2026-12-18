// Icone disegnate per la dashboard: un solo tratto (1.75) su griglia 24, angoli arrotondati.
// Decorative di norma (aria-hidden): il testo accanto dice già cosa sono.
import type { IconName } from '../lib/icons'

const PATHS: Record<IconName, string[]> = {
  classi: ['M4 5h7v7H4z', 'M13 5h7v7h-7z', 'M4 14h7v5H4z', 'M13 14h7v5h-7z'],
  studenti: [
    'M16 20v-1.5a3.5 3.5 0 0 0-3.5-3.5h-5A3.5 3.5 0 0 0 4 18.5V20',
    'M10 11a3.25 3.25 0 1 0 0-6.5 3.25 3.25 0 0 0 0 6.5z',
    'M20 20v-1.5a3.5 3.5 0 0 0-2.5-3.35',
    'M15.5 4.7a3.25 3.25 0 0 1 0 6.1',
  ],
  formatori: [
    'M12 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z',
    'M5 20a7 7 0 0 1 14 0',
    'M9.5 14.6 12 17l2.5-2.4',
  ],
  enti: ['M4 20h16', 'M6 20V8l6-4 6 4v12', 'M10 20v-4h4v4', 'M10 10h.01', 'M14 10h.01', 'M10 13h.01', 'M14 13h.01'],
  report: ['M4 20h16', 'M7 16v-5', 'M12 16V6', 'M17 16v-8'],
  profilo: ['M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8z', 'M4.5 20a7.5 7.5 0 0 1 15 0'],
  esci: ['M15 4h3a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-3', 'M10 16l-4-4 4-4', 'M6 12h10'],
  calendario: ['M5 6h14a1 1 0 0 1 1 1v12a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z', 'M4 10h16', 'M8 3v4', 'M16 3v4'],
  visore: [
    'M4 9a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-3l-1.5-2h-3L9 16H6a2 2 0 0 1-2-2z',
    'M8.5 11.5h.01',
    'M15.5 11.5h.01',
  ],
  lezioni: ['M4 5.5A1.5 1.5 0 0 1 5.5 4H11v16H5.5A1.5 1.5 0 0 1 4 18.5z', 'M20 5.5A1.5 1.5 0 0 0 18.5 4H13v16h5.5a1.5 1.5 0 0 0 1.5-1.5z'],
  luogo: ['M12 21s-6-5.3-6-10.5a6 6 0 0 1 12 0C18 15.7 12 21 12 21z', 'M12 12.5a2 2 0 1 0 0-4 2 2 0 0 0 0 4z'],
  piu: ['M12 5v14', 'M5 12h14'],
  freccia: ['M5 12h14', 'M13 6l6 6-6 6'],
  dado: [
    'M7 4h10a3 3 0 0 1 3 3v10a3 3 0 0 1-3 3H7a3 3 0 0 1-3-3V7a3 3 0 0 1 3-3z',
    'M8.5 8.5h.01',
    'M15.5 15.5h.01',
    'M12 12h.01',
  ],
  ospite: ['M10 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8z', 'M3 20a7 7 0 0 1 11-5.75', 'M18 14v6', 'M15 17h6'],
  spunta: ['M5 12.5l4.5 4.5L19 7.5'],
  presa: ['M9 3v4', 'M15 3v4', 'M6.5 7h11v3.5a5.5 5.5 0 0 1-11 0z', 'M12 16v5'],
  fulmine: ['M13 3 5.5 13.5H11L10 21l7.5-10.5H12z'],
  goccia: ['M12 3.5s-6 6.6-6 11a6 6 0 0 0 12 0c0-4.4-6-11-6-11z'],
  fiamma: ['M12 21a6 6 0 0 0 6-6c0-3.5-2.5-5.5-3.5-8-.8 1.7-2 2.7-3 3-.3-2.5-1.5-4.2-3-6 0 3.5-2.5 6-2.5 11a6 6 0 0 0 6 6z'],
}

export function Icona({ name, size = 20, className }: { name: IconName; size?: number; className?: string }) {
  return (
    <svg
      className={className ? `icona ${className}` : 'icona'}
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={1.75}
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      {PATHS[name].map((d) => (
        <path key={d} d={d} />
      ))}
    </svg>
  )
}
