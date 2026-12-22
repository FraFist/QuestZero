// Icone della parte del formatore, disegnate nelle anteprime (tratto 1,7 su griglia 24).
// Decorative: il testo accanto, o l'aria-label del pulsante, dice già cosa sono.
const P = {
  classi: ['M4 5h7v6H4zM13 5h7v6h-7zM4 13h7v6H4zM13 13h7v6h-7z'],
  calendario: [
    'M6 5h12a2.5 2.5 0 0 1 2.5 2.5V18a2.5 2.5 0 0 1-2.5 2.5H6A2.5 2.5 0 0 1 3.5 18V7.5A2.5 2.5 0 0 1 6 5z',
    'M3.5 10h17M8 3v4M16 3v4',
  ],
  visore: [
    'M5.2 8.5C5.8 5.8 8.5 4.5 12 4.5s6.2 1.3 6.8 4',
    'M5 8.5h14a3 3 0 0 1 3 3v4a3 3 0 0 1-3 3h-2.6a2.5 2.5 0 0 1-2.1-1.15l-.95-1.45a1.6 1.6 0 0 0-2.7 0l-.95 1.45A2.5 2.5 0 0 1 7.6 18.5H5a3 3 0 0 1-3-3v-4a3 3 0 0 1 3-3z',
    'M6.5 12.3h2.5M15 12.3h2.5',
  ],
  studenti: ['M12 4a4 4 0 1 1 0 8 4 4 0 0 1 0-8z', 'M4.5 20c.8-4 3.7-6 7.5-6s6.7 2 7.5 6'],
  report: ['M6 3h9l4 4v14H6zM9 12h7M9 16h7'],
  impostazioni: [
    'M4 7h9M19 7h1M4 17h1M11 17h9',
    'M16 4.3a2.7 2.7 0 1 1 0 5.4 2.7 2.7 0 0 1 0-5.4z',
    'M8 14.3a2.7 2.7 0 1 1 0 5.4 2.7 2.7 0 0 1 0-5.4z',
  ],
  esci: ['M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4M10 8l-4 4 4 4M6 12h9'],
  chiudi: ['M6 6l12 12M18 6L6 18'],
  piu: ['M12 5v14M5 12h14'],
  cerca: ['M11 4.5a6.5 6.5 0 1 1 0 13 6.5 6.5 0 0 1 0-13z', 'm16 16 4 4'],
  indietro: ['m14 6-6 6 6 6'],
  avanti: ['m9 6 6 6-6 6'],
  pennello: [
    'M20.5 3.5c-4.5 1.8-8.3 5.1-10.6 9l2.6 2.6c3.9-2.3 7.1-6.2 8-11.6z',
    'M9.2 13.6c-2.2-.3-3.7 1.1-3.9 3-.1 1.3-.8 2.3-1.8 2.9 3.6 1.3 7.9.3 8.1-3.5',
  ],
  matita: ['M4 20h4L19 9l-4-4L4 16zM13 7l4 4'],
  archivio: ['M4 5h16v4H4zM5.5 9v10h13V9M10 13h4'],
  cestino: ['M5 7h14M10 7V4.5h4V7M7 7l.8 12.5h8.4L17 7M10.5 10.5v5.5M13.5 10.5v5.5'],
  spunta: ['m5 12.5 4.5 4.5L19 7.5'],
  croce: ['M7 7l10 10M17 7 7 17'],
  luogo: [
    'M12 21c4-4.5 6.5-7.8 6.5-11a6.5 6.5 0 0 0-13 0c0 3.2 2.5 6.5 6.5 11z',
    'M12 7.5a2.5 2.5 0 1 1 0 5 2.5 2.5 0 0 1 0-5z',
  ],
  nota: ['M5 6h14M5 11h14M5 16h8'],
  giorno: ['M4 6h16v14H4zM4 10h16M8 3v4M16 3v4'],
  avviso: ['M4 10v4h4l7 4V6l-7 4zM18.5 9.5a4 4 0 0 1 0 5'],
  lezione: ['M4 5h6a2 2 0 0 1 2 2v13a2 2 0 0 0-2-2H4zM20 5h-6a2 2 0 0 0-2 2v13a2 2 0 0 1 2-2h6z'],
  carica: ['M12 16V4M7 9l5-5 5 5M4 16v4h16v-4'],
  // Traguardi e lezioni dello studente (anteprima definitive/studente/classe.html).
  quiz: ['M7 3.5h10a2 2 0 0 1 2 2v13a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-13a2 2 0 0 1 2-2z', 'm8.5 9 1.5 1.5 3-3M8.5 15.5l1.5 1.5 3-3M15 10h.5M15 16.5h.5'],
  aula: ['M12 3.5 20 7.5V9H4V7.5zM6 10v7M10 10v7M14 10v7M18 10v7M3.5 20h17'],
  obiettivo: ['M12 3.5a8.5 8.5 0 1 1 0 17 8.5 8.5 0 0 1 0-17z', 'M12 7.5a4.5 4.5 0 1 1 0 9 4.5 4.5 0 0 1 0-9z', 'M12 11.2a.8.8 0 1 1 0 1.6.8.8 0 0 1 0-1.6z'],
  scudo: ['M12 3.5 19 6v5.5c0 4.3-3 7.5-7 9-4-1.5-7-4.7-7-9V6z', 'm9 12 2 2 4-4'],
  ripasso: ['M4 12a8 8 0 1 0 2.5-5.8', 'M4 4v4.5h4.5'],
} as const

export type FIconName = keyof typeof P | 'altro'

export function FIcona({ name, className, size }: { name: FIconName; className?: string; size?: number }) {
  return (
    <svg
      className={className ? `f-i ${className}` : 'f-i'}
      viewBox="0 0 24 24"
      aria-hidden="true"
      focusable="false"
      style={size ? { width: size, height: size } : undefined}
    >
      {name === 'altro' ? (
        <path strokeWidth={3} d="M5 12h.01M12 12h.01M19 12h.01" />
      ) : (
        P[name].map((d) => <path key={d} d={d} />)
      )}
    </svg>
  )
}

/** Il simbolo del marchio (la Z con il punto e la freccia), come nelle anteprime. */
export function Simbolo() {
  return (
    <svg viewBox="0 0 256 256" aria-hidden="true">
      <path
        fill="#2B50FF"
        d="M94 40H190A20 20 0 0 1 204.14 74.14L118.28 160H180V200H70A20 20 0 0 1 55.86 165.86L141.72 80H94ZM19 60A23 23 0 1 1 65 60A23 23 0 1 1 19 60ZM183.54 132.46L227.54 176.46A5 5 0 0 1 227.54 183.54L183.54 227.54A5 5 0 0 1 175 224L175 136A5 5 0 0 1 183.54 132.46Z"
      />
    </svg>
  )
}
