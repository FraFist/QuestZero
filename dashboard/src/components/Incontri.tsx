// Incontri in aula di una classe (RF-34): data, ora, luogo e tipo. Il formatore della classe
// li aggiunge e li toglie; lo studente li vede nel suo percorso. Niente presenze né ore.
import { useState, type FormEvent } from 'react'
import { MEETING_KINDS, meetingKindLabel, splitMeetings, type Meeting, type MeetingKind } from '../lib/courses'
import { addMeeting, deleteMeeting } from '../lib/coursesData'
import { formatDateTime, formatTime } from '../lib/format'

export function Incontri({
  meetings,
  classId,
  canEdit = false,
  onChange,
}: {
  meetings: Meeting[]
  classId: string
  canEdit?: boolean
  onChange?: () => void
}) {
  const [now] = useState(() => new Date())
  const { past, next } = splitMeetings(meetings, now)
  const [showForm, setShowForm] = useState(false)

  async function remove(id: string) {
    if (await deleteMeeting(id)) onChange?.()
  }

  return (
    <div className="incontri">
      {next.length === 0 ? (
        <p className="muted">{canEdit ? 'Nessuna data in programma. Aggiungi quando e dove vi vedete in aula.' : 'Le date non sono ancora fissate.'}</p>
      ) : (
        <ul className="elenco-incontri">
          {next.map((m) => (
            <Riga key={m.id} m={m} onRemove={canEdit ? () => void remove(m.id) : undefined} />
          ))}
        </ul>
      )}
      {past.length > 0 && (
        <details className="incontri-passati">
          <summary>Già fatti ({past.length})</summary>
          <ul className="elenco-incontri">
            {past.map((m) => (
              <Riga key={m.id} m={m} onRemove={canEdit ? () => void remove(m.id) : undefined} />
            ))}
          </ul>
        </details>
      )}
      {canEdit &&
        (showForm ? (
          <NuovoIncontro
            classId={classId}
            onDone={() => {
              setShowForm(false)
              onChange?.()
            }}
            onCancel={() => setShowForm(false)}
          />
        ) : (
          <button className="btn btn-secondario" type="button" onClick={() => setShowForm(true)}>
            Aggiungi un incontro
          </button>
        ))}
    </div>
  )
}

function Riga({ m, onRemove }: { m: Meeting; onRemove?: () => void }) {
  const d = new Date(m.starts_at)
  return (
    <li className="incontro">
      <span className="agenda-data tono-lavanda" aria-hidden="true">
        <span className="agenda-giorno">{d.getDate()}</span>
        <span className="agenda-mese">{d.toLocaleDateString('it-IT', { month: 'short' }).replace('.', '')}</span>
      </span>
      <span className="incontro-testo">
        <span className="incontro-quando">
          {meetingKindLabel(m.kind)}
          <span className="sr-only">, {formatDateTime(m.starts_at)}</span>
        </span>
        <span className="muted">
          {formatTime(m.starts_at)} · {m.place}
        </span>
        {m.note && <span className="muted incontro-nota">{m.note}</span>}
      </span>
      {onRemove && (
        <button className="link-pulsante incontro-togli" type="button" onClick={onRemove} aria-label={`Togli l'incontro del ${formatDateTime(m.starts_at)}`}>
          Togli
        </button>
      )}
    </li>
  )
}

function NuovoIncontro({ classId, onDone, onCancel }: { classId: string; onDone: () => void; onCancel: () => void }) {
  const [when, setWhen] = useState('')
  const [place, setPlace] = useState('')
  const [kind, setKind] = useState<MeetingKind>('corso')
  const [note, setNote] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (!when) return setError('Scegli giorno e ora.')
    if (!place.trim()) return setError('Scrivi il luogo.')
    setSending(true)
    // L'input datetime-local è nell'ora del browser: lo trasformo in un istante preciso.
    const ok = await addMeeting(classId, { startsAt: new Date(when).toISOString(), place, kind, note })
    setSending(false)
    if (!ok) return setError('Incontro non salvato. Riprova tra poco.')
    onDone()
  }

  return (
    <form className="modulo-incontro" onSubmit={(e) => void onSubmit(e)} noValidate>
      <div className="campo">
        <label htmlFor="incontro-quando">Giorno e ora</label>
        <input id="incontro-quando" className="input" type="datetime-local" value={when} onChange={(e) => setWhen(e.target.value)} />
      </div>
      <div className="campo">
        <label htmlFor="incontro-luogo">Luogo</label>
        <input
          id="incontro-luogo"
          className="input"
          value={place}
          maxLength={120}
          placeholder="Sede dell'ente, aula 2"
          onChange={(e) => setPlace(e.target.value)}
        />
      </div>
      <div className="campo">
        <label htmlFor="incontro-tipo">Tipo</label>
        <select id="incontro-tipo" className="select" value={kind} onChange={(e) => setKind(e.target.value as MeetingKind)}>
          {MEETING_KINDS.map((k) => (
            <option key={k.value} value={k.value}>
              {k.label}
            </option>
          ))}
        </select>
      </div>
      <div className="campo">
        <label htmlFor="incontro-nota">Nota (facoltativa)</label>
        <input id="incontro-nota" className="input" value={note} maxLength={200} placeholder="Portare scarpe chiuse" onChange={(e) => setNote(e.target.value)} />
      </div>
      {error && (
        <p className="errore-campo" role="alert">
          {error}
        </p>
      )}
      <div className="azioni-modulo">
        <button className="btn btn-secondario" type="button" onClick={onCancel}>
          Annulla
        </button>
        <button className="btn btn-primario" type="submit" disabled={sending}>
          {sending ? 'Salvataggio…' : 'Salva'}
        </button>
      </div>
    </form>
  )
}
