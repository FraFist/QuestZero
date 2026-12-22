// Annunci nella bacheca della classe (RF-42), come nell'anteprima classe.html: "Scrivi un
// annuncio alla classe" apre il modulo con tre tipi (avviso, incontro, lezione consigliata), poi
// gli annunci dal più recente. L'annuncio di un incontro crea un vero incontro (RF-34), che si
// vede anche nel Calendario; eliminandolo, dopo una conferma, si elimina anche l'incontro.
import { useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { annunciDaMostrare, BODY_MAX, checkBody, TIPI_ANNUNCIO, titoloAnnuncio, type Annuncio, type TipoAnnuncio } from '../../lib/annunci'
import { deletePost, publishMeeting, publishPost } from '../../lib/annunciData'
import { checkMeeting, romeInstant, type CampoIncontro } from '../../lib/calendario'
import { MEETING_KINDS, meetingKindLabel, type Meeting, type MeetingKind } from '../../lib/courses'
import { clock, dayKey, whenAt } from '../../lib/quando'
import { useAvviso } from './avviso-context'
import { FIcona, type FIconName } from './FIcona'
import { Finestra } from './Finestra'
import { Menu } from './Menu'

const ICONA: Record<TipoAnnuncio, FIconName> = { avviso: 'avviso', incontro: 'giorno', lezione: 'lezione' }

export interface LezioneScelta {
  id: string
  title: string
}

/** Giorno e mese di un incontro, nel riquadro grigio. */
export function DataTile({ iso }: { iso: string }) {
  const d = new Date(iso)
  const mese = new Intl.DateTimeFormat('it-IT', { month: 'short', timeZone: 'Europe/Rome' }).format(d).replace('.', '')
  return (
    <div className="f-data">
      <b>{Number(dayKey(iso).slice(8))}</b>
      <span>{mese}</span>
    </div>
  )
}

export function Annunci({
  classId,
  posts,
  meetings,
  lessons,
  canWrite,
  canDelete,
  consiglia,
  onChanged,
  lessonHref,
}: {
  classId: string
  /** null = non caricati. */
  posts: Annuncio[] | null
  meetings: Meeting[]
  lessons: LezioneScelta[]
  /** Formatore della classe e classe attiva. */
  canWrite: boolean
  /** Formatore della classe, anche se archiviata. */
  canDelete: boolean
  /** Lezione da consigliare, scelta dalla scheda Lezioni: il modulo si apre già pronto. */
  consiglia: string | null
  onChanged: () => void
  /** Per lo studente: dove porta "Apri la lezione" (la lezione stessa). Senza, la scheda Lezioni. */
  lessonHref?: (lessonId: string) => string
}) {
  const avviso = useAvviso()
  const navigate = useNavigate()
  const [now] = useState(() => new Date())
  const [open, setOpen] = useState(Boolean(consiglia && canWrite))
  const [elimina, setElimina] = useState<Annuncio | null>(null)
  const [eliminando, setEliminando] = useState(false)
  const scrivi = useRef<HTMLButtonElement>(null)
  const byId = new Map(meetings.map((m) => [m.id, m]))
  const titles = new Map(lessons.map((l) => [l.id, l.title]))
  const shown = annunciDaMostrare(posts ?? [], meetings)

  async function remove(p: Annuncio) {
    setEliminando(true)
    const ok = await deletePost(p.id)
    setEliminando(false)
    setElimina(null)
    avviso(ok ? (p.kind === 'incontro' ? 'Annuncio e incontro eliminati.' : 'Annuncio eliminato.') : 'Annuncio non eliminato. Riprova tra poco.')
    if (ok) onChanged()
  }

  return (
    <>
      {canWrite &&
        (open ? (
          <Componi
            classId={classId}
            lessons={lessons}
            consiglia={consiglia}
            today={dayKey(now.toISOString())}
            onCancel={() => {
              setOpen(false)
              requestAnimationFrame(() => scrivi.current?.focus())
            }}
            onDone={() => {
              setOpen(false)
              avviso('Annuncio pubblicato.')
              onChanged()
              requestAnimationFrame(() => scrivi.current?.focus())
            }}
          />
        ) : (
          <button ref={scrivi} className="f-scrivi" type="button" onClick={() => setOpen(true)}>
            <FIcona name="avviso" />
            Scrivi un annuncio alla classe
          </button>
        ))}

      {posts === null ? (
        <p className="f-errp f-ann-no" role="alert">
          Annunci non caricati: controlla la connessione e ricarica la pagina.
        </p>
      ) : shown.length === 0 ? (
        <p className="f-gr f-ann-no">Ancora nessun annuncio.</p>
      ) : (
        shown.map((p) => {
          const m = p.meetingId ? byId.get(p.meetingId) : undefined
          const lesson = p.lessonId ? titles.get(p.lessonId) : undefined
          const tinta = TIPI_ANNUNCIO.findIndex((t) => t.value === p.kind)
          return (
            <article key={p.id} className="f-post">
              <header>
                <div className={`f-tondo f-tondo-${tinta}`} aria-hidden="true">
                  <FIcona name={ICONA[p.kind]} />
                </div>
                <div>
                  <strong>{titoloAnnuncio(p.kind)}</strong>
                  <p>
                    {p.author ?? 'Il formatore'}, <time dateTime={p.createdAt}>{whenAt(p.createdAt, now)}</time>
                  </p>
                </div>
                {canDelete && (
                  <Menu label="Azioni per l’annuncio">
                    <button type="button" className="f-rosso" onClick={() => (p.kind === 'incontro' ? setElimina(p) : void remove(p))}>
                      Elimina
                    </button>
                  </Menu>
                )}
              </header>
              {p.body && <p className="f-corpo">{p.body}</p>}
              {m && (
                <>
                  {m.note && <p className="f-corpo">{m.note}</p>}
                  <div className="f-alleg">
                    <DataTile iso={m.starts_at} />
                    <div>
                      <strong>{meetingKindLabel(m.kind)}</strong>
                      <span>
                        {clock(m.starts_at)}, {m.place}
                      </span>
                    </div>
                  </div>
                </>
              )}
              {p.lessonId &&
                (lessonHref ? (
                  lesson ? (
                    <Link className="f-alleg" to={lessonHref(p.lessonId)}>
                      <FIcona name="lezione" />
                      <div>
                        <strong>{lesson}</strong>
                        <span>Apri la lezione</span>
                      </div>
                    </Link>
                  ) : (
                    <div className="f-alleg">
                      <FIcona name="lezione" />
                      <div>
                        <strong>Lezione non più disponibile</strong>
                      </div>
                    </div>
                  )
                ) : (
                  <button
                    className="f-alleg"
                    type="button"
                    onClick={() => navigate(`/classi/${classId}/lezioni`, { state: { apri: p.lessonId } })}
                  >
                    <FIcona name="lezione" />
                    <div>
                      <strong>{lesson ?? 'Lezione non più disponibile'}</strong>
                      <span>Apri la lezione</span>
                    </div>
                  </button>
                ))}
            </article>
          )
        })
      )}

      <Finestra open={elimina !== null} onClose={() => setElimina(null)} labelledBy="f-ela-tit">
        <div className="f-form">
          <h2 id="f-ela-tit">Eliminare l’annuncio e l’incontro?</h2>
          <p className="f-gr">L’incontro sparisce anche dal Calendario e dal percorso degli studenti. Non si può annullare.</p>
          <div className="f-pie">
            <button className="f-btn f-per" type="button" disabled={eliminando} onClick={() => elimina && void remove(elimina)}>
              {eliminando ? 'Eliminazione…' : 'Elimina'}
            </button>
            <button className="f-btn f-due" type="button" onClick={() => setElimina(null)}>
              Annulla
            </button>
          </div>
        </div>
      </Finestra>
    </>
  )
}

type Campo = CampoIncontro | 'body' | 'lesson'

function Componi({
  classId,
  lessons,
  consiglia,
  today,
  onCancel,
  onDone,
}: {
  classId: string
  lessons: LezioneScelta[]
  consiglia: string | null
  today: string
  onCancel: () => void
  onDone: () => void
}) {
  const [tipo, setTipo] = useState<TipoAnnuncio>(consiglia ? 'lezione' : 'avviso')
  const [body, setBody] = useState('')
  const [lessonId, setLessonId] = useState(consiglia ?? lessons[0]?.id ?? '')
  const [kind, setKind] = useState<MeetingKind>('corso')
  const [day, setDay] = useState('')
  const [time, setTime] = useState('09:00')
  const [place, setPlace] = useState('')
  const [note, setNote] = useState('')
  const [error, setError] = useState<{ field: Campo | null; message: string } | null>(null)
  const [sending, setSending] = useState(false)
  const refs = {
    body: useRef<HTMLTextAreaElement>(null),
    day: useRef<HTMLInputElement>(null),
    time: useRef<HTMLInputElement>(null),
    place: useRef<HTMLInputElement>(null),
    lesson: useRef<HTMLSelectElement>(null),
  }

  function fail(field: Campo | null, message: string) {
    setError({ field, message })
    if (field) refs[field].current?.focus()
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (sending) return
    let ok: boolean
    if (tipo === 'incontro') {
      const bad = checkMeeting({ day, time, place }, today)
      if (bad) return fail(bad.field, bad.message)
      setSending(true)
      ok = await publishMeeting(classId, { startsAt: romeInstant(day, time), place, kind, note })
    } else {
      const bad = checkBody(tipo, body)
      if (bad) return fail('body', bad)
      if (tipo === 'lezione' && !lessonId) return fail('lesson', 'Scegli la lezione.')
      setSending(true)
      ok = await publishPost(classId, tipo === 'avviso' ? { kind: 'avviso', body } : { kind: 'lezione', lessonId, body })
    }
    setSending(false)
    if (!ok) return fail(null, 'Annuncio non pubblicato. Riprova tra poco.')
    onDone()
  }

  const messaggio = (label: string, placeholder: string) => (
    <label className="f-w">
      {label}
      <textarea
        ref={refs.body}
        value={body}
        maxLength={BODY_MAX}
        placeholder={placeholder}
        autoFocus={tipo !== 'lezione'}
        aria-invalid={error?.field === 'body' ? true : undefined}
        onChange={(e) => setBody(e.target.value)}
      />
    </label>
  )

  return (
    <form className="f-comp" onSubmit={(e) => void onSubmit(e)} noValidate aria-label="Nuovo annuncio">
      <div className="f-tipi" role="group" aria-label="Tipo di annuncio">
        {TIPI_ANNUNCIO.map((t, i) => (
          <button
            key={t.value}
            type="button"
            className={`f-tondo-${i}`}
            aria-pressed={tipo === t.value}
            onClick={() => {
              setTipo(t.value)
              setError(null)
            }}
          >
            <FIcona name={ICONA[t.value]} />
            {t.label}
          </button>
        ))}
      </div>
      <div className="f-campi">
        {tipo === 'avviso' && messaggio('Messaggio', 'Scrivi agli studenti della classe')}
        {tipo === 'incontro' && (
          <>
            <label className="f-w">
              Tipo
              <select value={kind} autoFocus onChange={(e) => setKind(e.target.value as MeetingKind)}>
                {MEETING_KINDS.map((k) => (
                  <option key={k.value} value={k.value}>
                    {k.label}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Giorno
              <input
                ref={refs.day}
                type="date"
                min={today}
                value={day}
                aria-invalid={error?.field === 'day' ? true : undefined}
                onChange={(e) => setDay(e.target.value)}
              />
            </label>
            <label>
              Ora
              <input
                ref={refs.time}
                type="time"
                value={time}
                aria-invalid={error?.field === 'time' ? true : undefined}
                onChange={(e) => setTime(e.target.value)}
              />
            </label>
            <label className="f-w">
              Luogo
              <input
                ref={refs.place}
                value={place}
                maxLength={120}
                placeholder="Per esempio: Aula 2, sede dell'ente"
                aria-invalid={error?.field === 'place' ? true : undefined}
                onChange={(e) => setPlace(e.target.value)}
              />
            </label>
            <label className="f-w">
              Nota, se serve
              <textarea value={note} maxLength={200} placeholder="Cosa portare, dove trovarsi" onChange={(e) => setNote(e.target.value)} />
            </label>
          </>
        )}
        {tipo === 'lezione' &&
          (lessons.length === 0 ? (
            <p className="f-gr f-w">Le lezioni di questo scenario non sono ancora pubblicate.</p>
          ) : (
            <>
              <label className="f-w">
                Lezione
                <select
                  ref={refs.lesson}
                  value={lessonId}
                  autoFocus
                  aria-invalid={error?.field === 'lesson' ? true : undefined}
                  onChange={(e) => setLessonId(e.target.value)}
                >
                  {lessons.map((l) => (
                    <option key={l.id} value={l.id}>
                      {l.title}
                    </option>
                  ))}
                </select>
              </label>
              {messaggio('Messaggio, se serve', 'Perché la consigli')}
            </>
          ))}
      </div>
      <p className="f-err" role="alert">
        {error?.message ?? ''}
      </p>
      <div className="f-fine">
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
        <button className="f-btn" type="submit" disabled={sending || (tipo === 'lezione' && lessons.length === 0)}>
          {sending ? 'Pubblicazione…' : 'Pubblica'}
        </button>
      </div>
    </form>
  )
}
