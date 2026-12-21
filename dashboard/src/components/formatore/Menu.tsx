// Menu "Altre azioni" (tre puntini), come nelle anteprime: un <details> che si chiude con un
// clic fuori, con Esc (il fuoco torna sul pulsante) e dopo aver scelto una voce.
import { useEffect, useRef, type ReactNode } from 'react'
import { FIcona } from './FIcona'

export function Menu({ label, className, children }: { label: string; className?: string; children: ReactNode }) {
  const ref = useRef<HTMLDetailsElement>(null)

  useEffect(() => {
    function onClick(e: MouseEvent) {
      const d = ref.current
      if (!d?.open) return
      const t = e.target as Node
      if (!d.contains(t) || (t instanceof Element && t.closest('.f-menu > div button, .f-menu > div a'))) d.open = false
    }
    function onKey(e: KeyboardEvent) {
      const d = ref.current
      if (e.key === 'Escape' && d?.open) {
        d.open = false
        d.querySelector('summary')?.focus()
      }
    }
    document.addEventListener('click', onClick)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('click', onClick)
      document.removeEventListener('keydown', onKey)
    }
  }, [])

  return (
    <details ref={ref} className={className ? `f-menu ${className}` : 'f-menu'}>
      <summary aria-label={label} title={label}>
        <FIcona name="altro" />
      </summary>
      <div>{children}</div>
    </details>
  )
}
