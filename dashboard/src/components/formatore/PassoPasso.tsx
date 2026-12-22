// Schermate a tutto schermo della lezione, del test e del quiz d'ingresso (docs/da-fare-studente.md,
// punto 5): in alto la X per uscire, il titolo e la barra di avanzamento; in basso Indietro e il
// pulsante per andare avanti. Una domanda alla volta: si sceglie, "Controlla", poi giusto o
// sbagliato con la spiegazione, scritto anche a parole. Dopo "Controlla" la risposta non si cambia.
import { useEffect, useRef, type FormEvent, type ReactNode } from 'react'
import { Link } from 'react-router'
import type { Question } from '../../lib/study'
import { FIcona } from './FIcona'

export function Schermo({
  title,
  exitTo,
  exitLabel,
  onExit,
  step,
  of,
  stepKey,
  footer,
  onSubmit,
  children,
}: {
  title: string
  exitTo: string
  exitLabel: string
  onExit?: () => void
  /** Passo attuale (da 0) e quanti sono; senza `of` la barra non c'è. */
  step?: number
  of?: number
  /** Cambia a ogni schermata: si torna in cima e il fuoco va sul titolo. */
  stepKey: string
  footer?: ReactNode
  onSubmit?: () => void
  children: ReactNode
}) {
  const box = useRef<HTMLFormElement>(null)
  useEffect(() => {
    box.current?.scrollTo(0, 0)
    box.current?.querySelector<HTMLElement>('[data-f]')?.focus()
  }, [stepKey])
  function submit(e: FormEvent) {
    e.preventDefault()
    onSubmit?.()
  }
  return (
    <form ref={box} className="fo f-pp" onSubmit={submit} aria-label={title}>
      <div className="f-pp-h">
        <Link className="f-pp-x" to={exitTo} aria-label={exitLabel} title={exitLabel} onClick={onExit}>
          <FIcona name="chiudi" />
        </Link>
        <strong>{title}</strong>
        {of ? (
          <div className="f-pp-b" role="progressbar" aria-label="Avanzamento" aria-valuemin={1} aria-valuemax={of} aria-valuenow={(step ?? 0) + 1}>
            {Array.from({ length: of }, (_, i) => (
              <i key={i} className={i <= (step ?? 0) ? 'f-si' : undefined} />
            ))}
          </div>
        ) : (
          <span className="f-pp-sp" />
        )}
      </div>
      {children}
      {footer ? (
        <div className="f-pp-f">
          <div>{footer}</div>
        </div>
      ) : (
        <div />
      )}
    </form>
  )
}

/** Una domanda del test o del quiz. `verified`: risposta controllata, non si cambia più. */
export function Domanda({
  q,
  chosen,
  verified,
  onChoose,
}: {
  q: Question
  chosen: number | null
  verified: boolean
  onChoose: (i: number) => void
}) {
  const right = chosen === q.answer
  return (
    <div className={verified ? 'f-pp-v' : undefined}>
      <fieldset className="f-pp-q">
        <legend tabIndex={-1} data-f>
          {q.text}
        </legend>
        {q.options.map((o, k) => {
          const giusta = verified && k === q.answer
          const sbagliata = verified && k === chosen && !right
          return (
            <label key={k} className={giusta ? 'f-pp-o f-pp-g' : sbagliata ? 'f-pp-o f-pp-s' : 'f-pp-o'}>
              <input type="radio" name={q.id} checked={chosen === k} disabled={verified} onChange={() => onChoose(k)} />
              <span>{o}</span>
              {giusta && <em>{right ? 'La tua risposta, giusta' : 'Risposta giusta'}</em>}
              {sbagliata && <em>La tua risposta</em>}
            </label>
          )
        })}
      </fieldset>
      <div role="status">
        {verified && (
          <p className="f-pp-sp2">
            <strong>{right ? 'Esatto.' : 'Non è così.'}</strong> {q.explanation}
          </p>
        )}
      </div>
    </div>
  )
}

/** Tutte le risposte, alla fine: la giusta, oppure quella data e la spiegazione. */
export function Risposte({ questions, answers }: { questions: Question[]; answers: (number | null)[] }) {
  return (
    <ul className="f-pp-ri">
      {questions.map((q, i) => {
        const ok = answers[i] === q.answer
        const data = answers[i]
        return (
          <li key={q.id} className={ok ? undefined : 'f-pp-no'}>
            <FIcona name={ok ? 'spunta' : 'croce'} />
            <div>
              <strong>
                {q.text}
                <span className="f-nv">{ok ? ' Risposta giusta.' : ' Risposta sbagliata.'}</span>
              </strong>
              <p>{ok ? q.options[q.answer] : `${data !== null ? `Hai risposto "${q.options[data]}". ` : ''}${q.explanation}`}</p>
            </div>
          </li>
        )
      })}
    </ul>
  )
}
