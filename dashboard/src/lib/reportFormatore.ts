// Report del formatore in una pagina sola (punto 18 di docs/da-fare.md; RF-29, RF-30, RF-18):
// periodo, frase di riassunto, classi o studenti, errori più frequenti. Funzioni pure, testate in
// reportFormatore.test.ts. Contano solo le prove finite nel visore; l'esito è quello del visore (RF-8).
import { outcomeOf, type AttemptError, type AttemptOverview } from './results'
import { esitoDi, type Esito } from './elencoSessioni'
import { daSolo } from './guida'
import { romeInstant } from './calendario'
import { confrontaPersone, type Persona } from './nomi'

export type Periodo = '7' | '30' | 'anno' | 'date'

export const PERIODI: { value: Periodo; label: string }[] = [
  { value: '7', label: 'Ultimi 7 giorni' },
  { value: '30', label: 'Ultimi 30 giorni' },
  { value: 'anno', label: "Quest'anno" },
  { value: 'date', label: 'Scegli le date' },
]

const addDays = (day: string, n: number) => {
  const d = new Date(Date.parse(`${day}T12:00:00Z`) + n * 86400000)
  return d.toISOString().slice(0, 10)
}

/** Giorni "AAAA-MM-GG" del periodo, inizio e fine compresi, o il motivo per cui non va. */
export function giorniDel(
  p: Periodo,
  today: string,
  d1: string,
  d2: string,
): { from: string; to: string } | { error: string } {
  if (p === '7') return { from: addDays(today, -6), to: today }
  if (p === '30') return { from: addDays(today, -29), to: today }
  if (p === 'anno') return { from: `${today.slice(0, 4)}-01-01`, to: today }
  if (!d1 || !d2) return { error: 'Scegli tutte e due le date.' }
  if (d1 > d2) return { error: 'La data di inizio viene dopo quella di fine.' }
  return { from: d1, to: d2 }
}

/** Istanti per leggere i tentativi: dall'inizio del primo giorno a Roma all'inizio del giorno dopo l'ultimo. */
export function istantiDel(from: string, to: string): { fromIso: string; toIso: string } {
  return { fromIso: romeInstant(from, '00:00'), toIso: romeInstant(addDays(to, 1), '00:00') }
}

const MESI = ['gennaio', 'febbraio', 'marzo', 'aprile', 'maggio', 'giugno', 'luglio', 'agosto', 'settembre', 'ottobre', 'novembre', 'dicembre']

function giorno(day: string, withYear: boolean): string {
  const n = Number(day.slice(8))
  return `${n === 1 ? '1°' : n} ${MESI[Number(day.slice(5, 7)) - 1]}${withYear ? ` ${day.slice(0, 4)}` : ''}`
}
// "dall'8", "all'11": davanti a 8 e 11 si elide; "dal 1°" si legge "dal primo".
const elide = (day: string) => [8, 11].includes(Number(day.slice(8)))

/** "Dal 22 novembre al 21 dicembre 2026", "Dall'8 al 14 dicembre 2026", "Dal 1° gennaio 2026 al 3 febbraio 2027". */
export function frasePeriodo(from: string, to: string): string {
  const sameYear = from.slice(0, 4) === to.slice(0, 4)
  const a = elide(from) ? "Dall'" : 'Dal '
  const b = elide(to) ? "all'" : 'al '
  return `${a}${giorno(from, !sameYear)} ${b}${giorno(to, true)}`
}

export interface ClasseReport {
  id: string
  name: string
  memberIds: string[]
}

export interface RigaClasse {
  id: string
  name: string
  iscritti: number
  superato: number
  senzaProve: number
}

export interface RigaStudenteReport {
  id: string
  code: string
  firstName: string | null
  lastName: string | null
  esito: Esito
  errors: number
  lastAt: string | null
  prove: number
}

export interface ErroreReport {
  key: string
  label: string
  occurrences: number
  students: number
}

export interface Report {
  /** Prove finite nel periodo, del gruppo scelto. */
  attempts: AttemptOverview[]
  provato: number
  superato: number
  interrotte: number
  classi: RigaClasse[]
  studenti: RigaStudenteReport[]
  errori: ErroreReport[]
}

/**
 * Tutto il report da prove del periodo (`attempts`), classi e codici degli studenti.
 * Per ogni classe contano solo le prove fatte in quella classe dai suoi iscritti, come nella pagina
 * della classe (RF-30, RF-31). Nel totale di tutte le classi chi è in più classi conta una volta sola.
 * Le partite guidate non contano: sono allenamento, senza esito (RF-50).
 */
export function buildReport(
  attempts: AttemptOverview[],
  errors: AttemptError[],
  classes: ClasseReport[],
  classId: string,
  people: Map<string, Persona>,
): Report {
  const cls = classes.find((c) => c.id === classId)
  const members = cls ? new Set(cls.memberIds) : null
  const done = daSolo(attempts).filter((a) => a.ended_at && a.participant_id && (!members || (a.class_id === classId && members.has(a.participant_id))))
  const byStudent = new Map<string, AttemptOverview[]>()
  for (const a of done) byStudent.set(a.participant_id!, [...(byStudent.get(a.participant_id!) ?? []), a])
  const passed = (id: string) => (byStudent.get(id) ?? []).some((a) => outcomeOf(a) === 'superato')

  const classi = classes
    .map((c) => {
      const sue = done.filter((a) => a.class_id === c.id)
      const provato = new Set(sue.map((a) => a.participant_id))
      const superato = new Set(sue.filter((a) => outcomeOf(a) === 'superato').map((a) => a.participant_id))
      return {
        id: c.id,
        name: c.name,
        iscritti: c.memberIds.length,
        superato: c.memberIds.filter((id) => superato.has(id)).length,
        senzaProve: c.memberIds.filter((id) => !provato.has(id)).length,
      }
    })
    .filter((r) => r.iscritti > r.senzaProve)
    .sort((a, b) => a.name.localeCompare(b.name, 'it'))

  const studenti = (cls ? cls.memberIds : [])
    .map((id) => {
      const list = [...(byStudent.get(id) ?? [])].sort((a, b) => b.started_at.localeCompare(a.started_at))
      const last = list[0]
      const p = people.get(id)
      return {
        id,
        code: p?.code || last?.participant_code || '',
        firstName: p?.firstName ?? null,
        lastName: p?.lastName ?? null,
        esito: last ? esitoDi(last) : ('no' as const),
        errors: last?.errors_total ?? 0,
        lastAt: last?.started_at ?? null,
        prove: list.length,
      }
    })
    .sort(confrontaPersone)

  const ids = new Set(done.map((a) => a.attempt_id))
  const studentOf = new Map(done.map((a) => [a.attempt_id, a.participant_id!]))
  const counts = new Map<string, { label: string; occurrences: number; students: Set<string> }>()
  for (const e of errors) {
    if (!e.attempt_id || !ids.has(e.attempt_id) || !e.code) continue
    const key = `${e.kind}:${e.code}`
    const c = counts.get(key) ?? { label: e.label ?? e.code, occurrences: 0, students: new Set<string>() }
    c.occurrences++
    c.students.add(studentOf.get(e.attempt_id)!)
    counts.set(key, c)
  }
  const errori = [...counts.entries()]
    .map(([key, c]) => ({ key, label: c.label, occurrences: c.occurrences, students: c.students.size }))
    .sort((a, b) => b.occurrences - a.occurrences || a.label.localeCompare(b.label, 'it'))
    .slice(0, 10)

  return {
    attempts: done,
    provato: byStudent.size,
    superato: [...byStudent.keys()].filter(passed).length,
    interrotte: done.filter((a) => outcomeOf(a) === 'interrotto').length,
    classi,
    studenti,
    errori,
  }
}

/** "Dal … al …, 12 studenti hanno provato e 9 hanno superato lo scenario. In tutto 20 prove, di cui 2 interrotte." */
export function fraseRiassunto(r: Pick<Report, 'provato' | 'superato' | 'interrotte' | 'attempts'>, periodo: string): {
  start: string
  provato: string
  superato: string
  end: string
} {
  const n = r.attempts.length
  return {
    start: `${periodo}, `,
    provato: `${r.provato} ${r.provato === 1 ? 'studente ha provato' : 'studenti hanno provato'}`,
    superato: `${r.superato} ${r.superato === 1 ? 'ha' : 'hanno'} superato lo scenario`,
    end: `. In tutto ${n} ${n === 1 ? 'prova' : 'prove'}${r.interrotte ? `, di cui ${r.interrotte} ${r.interrotte === 1 ? 'interrotta' : 'interrotte'}` : ''}.`,
  }
}
