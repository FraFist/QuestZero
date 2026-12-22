import { createContext, useContext } from 'react'

export const AvvisoContext = createContext<(text: string) => void>(() => {})

/** Mostra un avviso a scomparsa in basso (vedi Avviso.tsx). */
export function useAvviso(): (text: string) => void {
  return useContext(AvvisoContext)
}
