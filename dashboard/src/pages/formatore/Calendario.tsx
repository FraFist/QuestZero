// Calendario del formatore (RF-41, RF-34), sul modello di anteprime/definitive/calendario.html:
// gli incontri di tutte le classi non archiviate, in una griglia del mese (schermi larghi) o in
// un elenco per giorno (telefono e tablet). Da qui si aggiunge, si modifica e si elimina un
// incontro; la RLS lascia toccare solo gli incontri delle proprie classi (RF-22).
// Lo stesso calendario serve allo studente in sola lettura (docs/da-fare-studente.md, punto 6):
// gli incontri delle sue classi, senza "Nuovo incontro", "+", "Modifica" ed "Elimina".
import { useEffect, useLayoutEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { Link } from 'react-router'
import { loadClasses } from '../../lib/classesData'
import type { ClassItem } from '../../lib/classes'
import { addMeeting, deleteMeeting, leggiIncontri, updateMeeting } from '../../lib/coursesData'
import { MEETING_KINDS, meetingKindLabel, type Meeting, type MeetingKind } from '../../lib/courses'
import {
  checkMeeting,
  monthGrid,
  monthKey,
  monthOf,
  monthTitle,
  romeInstant,
  romeParts,
  shiftMonth,
  WEEKDAYS,
  type CampoIncontro,
  type Mese,
} from '../../lib/calendario'
import { clock, dayKey, ora, weekdayDate } from '../../lib/quando'
import { lookOf, tintVars } from '../../lib/tinte'
import { Copertina } from '../../components/formatore/Disegni'
import { FIcona } from '../../components/formatore/FIcona'
import { Finestra } from '../../components/formatore/Finestra'
import { useAvviso } from '../../components/formatore/avviso-context'

const WIDE = '(min-width: 1001px)'

/** true sugli schermi dove la griglia del mese ci sta. */
function useWide(): boolean {
  const [wide, setWide] = useState(() => window.matchMedia(WIDE).matches)
  useEffect(() => {
    const mq = window.matchMedia(WIDE)
    const on = () => setWide(mq.matches)
    mq.addEventListener('change', on)
    return () => mq.removeEventListener('change', on)
  }, [])
  return wide
}

type Aperta = { kind: 'incontro'; id: string; anchor: HTMLElement } | { kind: 'giorno'; day: string; anchor: HTMLElement }
type Modulo = { meeting: Meeting | null; day: string } | null

export function Calendario({ soloLettura = false }: { soloLettura?: boolean }) {
  const avviso = useAvviso()
  const wide = useWide()
  const [today] = useState(() => dayKey(new Date()))
  const [classes, setClasses] = useState<ClassItem[] | null>(null)
  const [meetings, setMeetings] = useState<Meeting[]>([])
  const [error, setError] = useState(false)
  const [mese, setMese] = useState<Mese>(() => monthOf(today))
  const [vista, setVista] = useState<'mese' | 'lista'>('mese')
  const [filtro, setFiltro] = useState('')
  const [passati, setPassati] = useState(false)
  const [aperta, setAperta] = useState<Aperta | null>(null)
  const [modulo, setModulo] = useState<Modulo>(null)

  async function reload() {
    const { classes: all, error: e1 } = await loadClasses()
    // Gli incontri delle classi archiviate non compaiono nel Calendario.
    const active = all.filter((c) => !c.archived_at)
    const list = await leggiIncontri(active.map((c) => c.id))
    setClasses(active)
    setMeetings(list.data)
    setError(e1 || list.error)
  }

  useEffect(() => {
    let current = true
    void (async () => {
      const { classes: all, error: e1 } = await loadClasses()
      const active = all.filter((c) => !c.archived_at)
      const list = await leggiIncontri(active.map((c) => c.id))
      if (!current) return
      setClasses(active)
      setMeetings(list.data)
      setError(e1 || list.error)
    })()
    return () => {
      current = false
    }
  }, [])

  const byId = new Map((classes ?? []).map((c) => [c.id, c]))
  const shown = meetings
    .filter((m) => byId.has(m.class_id) && (filtro === '' || m.class_id === filtro))
    .sort((a, b) => a.starts_at.localeCompare(b.starts_at))
  const pf = monthKey(mese)
  const inMonth = shown.filter((m) => dayKey(m.starts_at).startsWith(pf))
  const grid = vista === 'mese' && wide
  const selected = aperta?.kind === 'incontro' ? meetings.find((m) => m.id === aperta.id) : undefined

  function go(n: number) {
    setMese((m) => shiftMonth(m, n))
    setPassati(false)
  }

  async function onSaved(m: { id: string | null; classId: string; day: string }) {
    await reload()
    setMese(monthOf(m.day))
    if (filtro !== '' && filtro !== m.classId) setFiltro('')
    setModulo(null)
    avviso(m.id ? 'Incontro modificato.' : 'Incontro aggiunto.')
  }

  async function onDelete(id: string): Promise<boolean> {
    const ok = await deleteMeeting(id)
    if (!ok) return false
    setAperta(null)
    setMeetings((list) => list.filter((m) => m.id !== id))
    avviso('Incontro eliminato.')
    return true
  }

  const noClasses = classes !== null && classes.length === 0 && !error

  return (
    <div className="f-dentro f-cal">
      <div className="f-capo">
        <h1 className="f-h1">Calendario</h1>
        {!noClasses && !soloLettura && (
          <button className="f-btn" type="button" onClick={() => setModulo({ meeting: null, day: '' })} disabled={!classes}>
            <FIcona name="piu" />
            Nuovo incontro
          </button>
        )}
      </div>

      <div className="f-cbar">
        <div className="f-fr">
          <button type="button" onClick={() => go(-1)} aria-label="Mese precedente" title="Mese precedente">
            <FIcona name="indietro" />
          </button>
          <button type="button" onClick={() => go(1)} aria-label="Mese successivo" title="Mese successivo">
            <FIcona name="avanti" />
          </button>
        </div>
        <h2 aria-live="polite">{monthTitle(mese)}</h2>
        <button
          className="f-btn f-due"
          type="button"
          disabled={today.startsWith(pf)}
          onClick={() => {
            setMese(monthOf(today))
            setPassati(false)
          }}
        >
          Oggi
        </button>
        <select className="f-campo" aria-label="Classe" value={filtro} onChange={(e) => setFiltro(e.target.value)}>
          <option value="">Tutte le classi</option>
          {(classes ?? []).map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
        <div className="f-seg" role="group" aria-label="Vista">
          <button type="button" aria-pressed={vista === 'mese'} onClick={() => setVista('mese')}>
            Mese
          </button>
          <button type="button" aria-pressed={vista === 'lista'} onClick={() => setVista('lista')}>
            Elenco
          </button>
        </div>
      </div>

      {error && <p className="f-errp">Classi non caricate del tutto: controlla la connessione e ricarica la pagina.</p>}

      {classes === null ? (
        <p className="f-gr">Caricamento…</p>
      ) : noClasses ? (
        <div className="f-cvuo">
          <strong>{soloLettura ? 'Non sei ancora in una classe' : 'Per gli incontri serve una classe'}</strong>
          {soloLettura
            ? 'Quando il formatore ti iscrive a una classe, qui trovi i suoi incontri.'
            : 'Crea una classe, poi aggiungi giorno, ora e luogo dei suoi incontri.'}
          {!soloLettura && (
            <div>
              <Link className="f-btn" to="/">
                Vai alle classi
              </Link>
            </div>
          )}
        </div>
      ) : grid ? (
        <>
          {meetings.length === 0 && !error && <Vuoto any={false} filtered={false} soloLettura={soloLettura} />}
          <table className="f-mese">
            <thead>
              <tr>
                {WEEKDAYS.map((g) => (
                  <th key={g} scope="col">
                    {g}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {monthGrid(mese).map((week) => (
                <tr key={week[0]}>
                  {week.map((d) => {
                    const list = shown.filter((m) => dayKey(m.starts_at) === d)
                    const visible = list.length > 2 ? list.slice(0, 2) : list
                    const dayNum = Number(d.slice(8))
                    return (
                      <td key={d} className={`${d.startsWith(pf) ? '' : 'f-fuori'}${d === today ? ' f-oggi' : ''}`}>
                        <span className="f-gio" aria-label={d === today ? `Oggi, ${dayNum}` : undefined}>
                          {dayNum}
                        </span>
                        {d >= today && !soloLettura && (
                          <button
                            className="f-piu1"
                            type="button"
                            tabIndex={-1}
                            aria-label={`Aggiungi un incontro ${weekdayDate(`${d}T12:00:00Z`)}`}
                            title="Aggiungi un incontro"
                            onClick={() => setModulo({ meeting: null, day: d })}
                          >
                            <FIcona name="piu" />
                          </button>
                        )}
                        {visible.map((m) => (
                          <Evento
                            key={m.id}
                            m={m}
                            cls={byId.get(m.class_id)!}
                            past={d < today}
                            onOpen={(el) => setAperta({ kind: 'incontro', id: m.id, anchor: el })}
                          />
                        ))}
                        {list.length > 2 && (
                          <button
                            type="button"
                            className="f-alt"
                            onClick={(e) => setAperta({ kind: 'giorno', day: d, anchor: e.currentTarget })}
                          >
                            {list.length === 3 ? 'Un altro' : `Altri ${list.length - 2}`}
                          </button>
                        )}
                      </td>
                    )
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </>
      ) : inMonth.length === 0 && error ? null : inMonth.length === 0 ? (
        <Vuoto any={meetings.length > 0} filtered={filtro !== ''} soloLettura={soloLettura} />
      ) : (
        <Elenco
          list={inMonth}
          byId={byId}
          today={today}
          hidePast={today.startsWith(pf) && !passati}
          onShowPast={() => setPassati(true)}
          onOpen={(m, el) => setAperta({ kind: 'incontro', id: m.id, anchor: el })}
        />
      )}

      <Popover anchor={aperta?.anchor ?? null} onClose={() => setAperta(null)} list={aperta?.kind === 'giorno'}>
        {aperta?.kind === 'giorno' && (
          <div className="f-li">
            <h2 id="f-evt">{weekdayDate(`${aperta.day}T12:00:00Z`)}</h2>
            {shown
              .filter((m) => dayKey(m.starts_at) === aperta.day)
              .map((m) => (
                <Evento
                  key={m.id}
                  m={m}
                  cls={byId.get(m.class_id)!}
                  past={aperta.day < today}
                  onOpen={() => setAperta({ kind: 'incontro', id: m.id, anchor: aperta.anchor })}
                />
              ))}
          </div>
        )}
        {selected && byId.get(selected.class_id) && (
          <Scheda
            key={selected.id}
            m={selected}
            cls={byId.get(selected.class_id)!}
            past={dayKey(selected.starts_at) < today}
            onClose={() => setAperta(null)}
            onEdit={() => {
              setAperta(null)
              setModulo({ meeting: selected, day: '' })
            }}
            onDelete={() => onDelete(selected.id)}
            soloLettura={soloLettura}
          />
        )}
      </Popover>

      <Finestra open={modulo !== null} onClose={() => setModulo(null)} labelledBy="f-nin-tit" closeOnBackdrop={false}>
        {modulo && classes && (
          <ModuloIncontro
            meeting={modulo.meeting}
            day={modulo.day}
            classes={classes}
            defaultClass={filtro || classes[0]?.id || ''}
            today={today}
            onCancel={() => setModulo(null)}
            onSaved={(m) => void onSaved(m)}
          />
        )}
      </Finestra>
    </div>
  )
}

function Vuoto({ any, filtered, soloLettura }: { any: boolean; filtered: boolean; soloLettura: boolean }) {
  return any ? (
    <div className="f-cvuo">
      <strong>Nessun incontro in questo mese</strong>
      {filtered
        ? 'La classe scelta non ha incontri: prova un altro mese.'
        : soloLettura
          ? 'Scegli un altro mese.'
          : 'Scegli un altro mese o aggiungine uno.'}
    </div>
  ) : (
    <div className="f-cvuo">
      <strong>Ancora nessun incontro</strong>
      {soloLettura
        ? 'Quando il formatore fissa un incontro, lo trovi qui.'
        : 'Aggiungi giorno, ora e luogo: gli studenti della classe li vedono subito.'}
    </div>
  )
}

/** Un incontro nella griglia del mese: colore pieno della classe, grigio se già passato. */
function Evento({ m, cls, past, onOpen }: { m: Meeting; cls: ClassItem; past: boolean; onOpen: (el: HTMLElement) => void }) {
  const kind = meetingKindLabel(m.kind)
  return (
    <button
      type="button"
      className={past ? 'f-cev f-pas' : 'f-cev'}
      style={tintVars(lookOf(cls).tinta)}
      title={`${cls.name}, ${kind}`}
      onClick={(e) => onOpen(e.currentTarget)}
    >
      <b>{cls.name}</b>
      <span>
        {clock(m.starts_at)}, {kind.toLowerCase()}
      </span>
    </button>
  )
}

function Elenco({
  list,
  byId,
  today,
  hidePast,
  onShowPast,
  onOpen,
}: {
  list: Meeting[]
  byId: Map<string, ClassItem>
  today: string
  hidePast: boolean
  onShowPast: () => void
  onOpen: (m: Meeting, el: HTMLElement) => void
}) {
  const past = list.filter((m) => dayKey(m.starts_at) < today)
  const hide = hidePast && past.length > 0
  const rows = hide ? list.filter((m) => dayKey(m.starts_at) >= today) : list
  const days = [...new Set(rows.map((m) => dayKey(m.starts_at)))]
  const tomorrow = dayKey(new Date(Date.parse(`${today}T12:00:00Z`) + 86400000))
  return (
    <>
      {hide && (
        <button type="button" className="f-gia" onClick={onShowPast}>
          {past.length === 1 ? 'Mostra un incontro già svolto' : `Mostra ${past.length} incontri già svolti`}
        </button>
      )}
      {days.map((d) => (
        <section className="f-gg" key={d}>
          <h3>
            {weekdayDate(`${d}T12:00:00Z`)}
            {d === today && <small>Oggi</small>}
            {d === tomorrow && <small>Domani</small>}
          </h3>
          {rows
            .filter((m) => dayKey(m.starts_at) === d)
            .map((m) => {
              const cls = byId.get(m.class_id)!
              return (
                <button
                  type="button"
                  key={m.id}
                  className={d < today ? 'f-ri f-pas' : 'f-ri'}
                  onClick={(e) => onOpen(m, e.currentTarget)}
                >
                  <time dateTime={m.starts_at}>{clock(m.starts_at)}</time>
                  <Copertina aspetto={lookOf(cls)} />
                  <div>
                    <strong>{cls.name}</strong>
                    <p>{meetingKindLabel(m.kind)}</p>
                  </div>
                  <span>{m.place}</span>
                </button>
              )
            })}
        </section>
      ))}
    </>
  )
}

/**
 * Riquadro che si apre accanto all'incontro cliccato (sul telefono sale dal basso). È un
 * <dialog> modale: il fuoco resta dentro ed Esc lo chiude.
 */
function Popover({
  anchor,
  onClose,
  list,
  children,
}: {
  anchor: HTMLElement | null
  onClose: () => void
  list: boolean
  children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const open = anchor !== null

  useLayoutEffect(() => {
    const d = ref.current
    if (!d) return
    if (!open) {
      if (d.open) d.close()
      return
    }
    if (!d.open) d.showModal()
    if (window.innerWidth <= 760 || !anchor) {
      d.style.left = ''
      d.style.top = ''
      return
    }
    const r = anchor.getBoundingClientRect()
    const w = d.offsetWidth
    const h = d.offsetHeight
    const row = anchor.classList.contains('f-ri')
    let x = row ? r.left + 140 : r.right + 10
    if (x + w > window.innerWidth - 12) x = r.left - w - 10
    d.style.left = `${Math.max(12, Math.min(x, window.innerWidth - w - 12))}px`
    d.style.top = `${Math.max(12, Math.min(row ? r.bottom - 6 : r.top - 20, window.innerHeight - h - 12))}px`
  })

  return (
    <dialog
      ref={ref}
      className={`fo f-evp${list ? ' f-evp-li' : ''}`}
      aria-labelledby="f-evt"
      onClose={onClose}
      onPointerDown={(e) => {
        if (e.target !== ref.current) return
        const r = ref.current.getBoundingClientRect()
        if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) onClose()
      }}
    >
      {open && children}
    </dialog>
  )
}

function Scheda({
  m,
  cls,
  past,
  onClose,
  onEdit,
  onDelete,
  soloLettura,
}: {
  m: Meeting
  cls: ClassItem
  past: boolean
  onClose: () => void
  onEdit: () => void
  onDelete: () => Promise<boolean>
  soloLettura: boolean
}) {
  const [confirm, setConfirm] = useState(false)
  const [busy, setBusy] = useState(false)
  const [failed, setFailed] = useState(false)
  const { day } = romeParts(m.starts_at)
  return (
    <>
      <Copertina aspetto={lookOf(cls)} />
      <button className="f-chi" type="button" onClick={onClose} aria-label="Chiudi" title="Chiudi">
        <FIcona name="chiudi" />
      </button>
      <div className="f-co">
        <h2 id="f-evt">{meetingKindLabel(m.kind)}</h2>
        <p>{cls.name}</p>
        <div className="f-dd">
          <FIcona name="giorno" />
          <p>
            {weekdayDate(`${day}T12:00:00Z`)} alle {ora(m.starts_at)}
          </p>
          <FIcona name="luogo" />
          <p>{m.place}</p>
          {m.note && (
            <>
              <FIcona name="nota" />
              <p>{m.note}</p>
            </>
          )}
        </div>
        {confirm ? (
          <div>
            <p className="f-sic">Eliminare questo incontro? Gli studenti non lo vedranno più.</p>
            {failed && <p className="f-err">Incontro non eliminato. Riprova tra poco.</p>}
            <div className="f-azi">
              <button
                className="f-btn f-per"
                type="button"
                disabled={busy}
                onClick={() => {
                  setBusy(true)
                  void onDelete().then((ok) => {
                    setBusy(false)
                    setFailed(!ok)
                  })
                }}
              >
                {busy ? 'Eliminazione…' : 'Elimina'}
              </button>
              <button className="f-btn f-due" type="button" autoFocus onClick={() => setConfirm(false)}>
                Annulla
              </button>
            </div>
          </div>
        ) : (
          <div className="f-azi">
            <Link className="f-btn f-due" to={`/classi/${cls.id}`}>
              Apri la classe
            </Link>
            {!past && !soloLettura && (
              <button className="f-btn f-due" type="button" onClick={onEdit}>
                Modifica
              </button>
            )}
            {!soloLettura && (
              <button className="f-ros" type="button" onClick={() => setConfirm(true)}>
                Elimina
              </button>
            )}
          </div>
        )}
      </div>
    </>
  )
}

/** Modulo per aggiungere o modificare un incontro, anche dalla pagina della classe. */
export function ModuloIncontro({
  meeting,
  day: startDay,
  classes,
  defaultClass,
  today,
  onCancel,
  onSaved,
}: {
  meeting: Meeting | null
  day: string
  classes: Pick<ClassItem, 'id' | 'name'>[]
  defaultClass: string
  today: string
  onCancel: () => void
  onSaved: (m: { id: string | null; classId: string; day: string }) => void
}) {
  const start = meeting ? romeParts(meeting.starts_at) : { day: startDay, time: '09:00' }
  const [classId, setClassId] = useState(meeting?.class_id ?? defaultClass)
  const [kind, setKind] = useState<MeetingKind>((meeting?.kind as MeetingKind) ?? 'corso')
  const [day, setDay] = useState(start.day)
  const [time, setTime] = useState(start.time)
  const [place, setPlace] = useState(meeting?.place ?? '')
  const [note, setNote] = useState(meeting?.note ?? '')
  const [error, setError] = useState<{ field: CampoIncontro | null; message: string } | null>(null)
  const [sending, setSending] = useState(false)
  const refs = {
    day: useRef<HTMLInputElement>(null),
    time: useRef<HTMLInputElement>(null),
    place: useRef<HTMLInputElement>(null),
  }
  const placeFirst = Boolean(meeting || startDay)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    const bad = checkMeeting({ day, time, place }, today)
    if (bad) {
      setError(bad)
      refs[bad.field].current?.focus()
      return
    }
    setSending(true)
    const data = { classId, startsAt: romeInstant(day, time), place, kind, note }
    const ok = meeting ? await updateMeeting(meeting.id, data) : await addMeeting(classId, data)
    setSending(false)
    if (!ok) return setError({ field: null, message: 'Incontro non salvato. Riprova tra poco.' })
    onSaved({ id: meeting?.id ?? null, classId, day })
  }

  return (
    <form className="f-form" onSubmit={(e) => void onSubmit(e)} noValidate>
      <h2 id="f-nin-tit">{meeting ? 'Modifica incontro' : 'Nuovo incontro'}</h2>
      <label>
        Classe
        <select value={classId} onChange={(e) => setClassId(e.target.value)} autoFocus={!placeFirst}>
          {classes.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </label>
      <label>
        Tipo
        <select value={kind} onChange={(e) => setKind(e.target.value as MeetingKind)}>
          {MEETING_KINDS.map((k) => (
            <option key={k.value} value={k.value}>
              {k.label}
            </option>
          ))}
        </select>
      </label>
      <div className="f-due2">
        <label>
          Giorno
          <input
            ref={refs.day}
            type="date"
            min={today}
            value={day}
            aria-invalid={error?.field === 'day'}
            onChange={(e) => setDay(e.target.value)}
          />
        </label>
        <label>
          Ora
          <input
            ref={refs.time}
            type="time"
            value={time}
            aria-invalid={error?.field === 'time'}
            onChange={(e) => setTime(e.target.value)}
          />
        </label>
      </div>
      <label>
        Luogo
        <input
          ref={refs.place}
          value={place}
          maxLength={120}
          placeholder="Per esempio: Aula 2, sede dell'ente"
          aria-invalid={error?.field === 'place'}
          autoFocus={placeFirst}
          onChange={(e) => setPlace(e.target.value)}
        />
      </label>
      <label>
        Nota per gli studenti (facoltativa)
        <input value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
      </label>
      <p className="f-err" role="alert">
        {error?.message ?? ''}
      </p>
      <div className="f-pie">
        <button className="f-btn" type="submit" disabled={sending}>
          {sending ? 'Salvataggio…' : meeting ? 'Salva' : 'Aggiungi'}
        </button>
        <button className="f-btn f-due" type="button" onClick={onCancel}>
          Annulla
        </button>
      </div>
    </form>
  )
}
