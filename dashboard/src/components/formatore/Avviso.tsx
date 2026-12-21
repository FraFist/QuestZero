// Avviso a scomparsa in basso ("Password cambiata."). Usa un popover, che sta sopra anche
// alle finestre aperte. Lo legge anche chi usa uno screen reader (role="status").
import { useCallback, useRef, useState, type ReactNode } from 'react'
import { AvvisoContext } from './avviso-context'

export function AvvisoProvider({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLParagraphElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [text, setText] = useState('')

  const avvisa = useCallback((t: string) => {
    setText(t)
    const p = ref.current
    if (p) {
      // Riaperto ogni volta, così resta sopra a una finestra aperta dopo di lui.
      if (p.matches(':popover-open')) p.hidePopover()
      p.showPopover()
    }
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => {
      setText('')
      if (ref.current?.matches(':popover-open')) ref.current.hidePopover()
    }, 3500)
  }, [])

  return (
    <AvvisoContext.Provider value={avvisa}>
      {children}
      <p ref={ref} popover="manual" className="fo f-avv" role="status">
        {text}
      </p>
    </AvvisoContext.Provider>
  )
}
