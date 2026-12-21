// Finestra della parte del formatore: un <dialog> nativo aperto con showModal, così il fuoco
// resta dentro, Esc la chiude e il resto della pagina non si può toccare (DESIGN.md, Finestre).
import { useEffect, useRef, type ReactNode } from 'react'

export function Finestra({
  open,
  onClose,
  className = 'f-fin',
  labelledBy,
  closeOnBackdrop = true,
  children,
}: {
  open: boolean
  onClose: () => void
  className?: string
  labelledBy?: string
  /** Un clic fuori dalla finestra la chiude (no mentre si compila un modulo). */
  closeOnBackdrop?: boolean
  children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const d = ref.current
    if (!d) return
    if (open && !d.open) d.showModal()
    if (!open && d.open) d.close()
  }, [open])

  return (
    <dialog
      ref={ref}
      className={`fo ${className}`}
      aria-labelledby={labelledBy}
      onClose={onClose}
      onPointerDown={(e) => {
        if (!closeOnBackdrop || e.target !== ref.current) return
        const r = ref.current.getBoundingClientRect()
        if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) onClose()
      }}
    >
      {open && children}
    </dialog>
  )
}
