// Report PDF di una sessione (RF-19): qui si decide COSA va nel report (funzione pura, testata
// in report.test.ts); reportPdf.ts decide COME si disegna. Codice e, se c'è, nome dello studente;
// mai l'email (RNF-19). Esito e indicatori sono quelli calcolati dal visore (RF-8, RF-13).
import { formatDateTimeFull as formatDateTime, formatDuration } from './format'
import { daSolo } from './guida'
import { OUTCOME_LABELS, outcomeOf, yesNo, type AttemptOverview, type ErrorItem } from './results'

export interface ReportSession {
  participantCode: string
  /** Nome e cognome dello studente, se li ha (punto 1). Nel file resta il solo codice. */
  participantName?: string | null
  scenarioName: string
  status: 'waiting' | 'active' | 'closed'
  createdAt: string
  startedAt: string | null
  closedAt: string | null
}

export interface ReportAttempt {
  title: string
  outcome: string
  /** Coppie etichetta/valore degli indicatori. */
  indicators: [string, string][]
  errors: { time: string; kind: string; text: string }[]
}

export interface Report {
  fileName: string
  title: string
  details: [string, string][]
  attempts: ReportAttempt[]
  footer: string
}

const STATUS = { waiting: 'In attesa del visore', active: 'In corso', closed: 'Chiusa' } as const

/** Data "2026-11-25" nel fuso di Roma, per il nome del file. */
function isoDay(iso: string): string {
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Rome' }).format(new Date(iso))
}

/** Solo le prove fatte senza guida; di quelle guidate si dice quante sono (RF-50). */
export function buildReport(
  session: ReportSession,
  tutti: AttemptOverview[],
  errors: Map<string, ErrorItem[]>,
  generatedAt: string,
): Report {
  const attempts = daSolo(tutti)
  const guidate = tutti.length - attempts.length
  const timeOnly = new Intl.DateTimeFormat('it-IT', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    timeZone: 'Europe/Rome',
  })
  const scenarioVersion = attempts[0]?.scenario_version
  const safeCode = session.participantCode.replace(/[^A-Za-z0-9_-]/g, '')

  return {
    fileName: `report-${safeCode || 'sessione'}-${isoDay(session.createdAt)}.pdf`,
    title: `Sessione di ${session.participantName ?? session.participantCode}`,
    details: [
      ['Studente', session.participantName ? `${session.participantName} (${session.participantCode})` : session.participantCode],
      ['Scenario', scenarioVersion ? `${session.scenarioName} (versione ${scenarioVersion})` : session.scenarioName],
      ['Stato', STATUS[session.status]],
      ['Creata', formatDateTime(session.createdAt)],
      ['Visore collegato', session.startedAt ? formatDateTime(session.startedAt) : '—'],
      ['Chiusa', session.closedAt ? formatDateTime(session.closedAt) : '—'],
      ['Tentativi', String(attempts.length)],
      ...(guidate ? [['Con la guida', `${guidate}, allenamento senza esito`] as [string, string]] : []),
    ],
    attempts: [...attempts]
      .sort((a, b) => a.attempt_number - b.attempt_number)
      .map((a) => {
        const outcome = OUTCOME_LABELS[outcomeOf(a)]
        return {
          title: `Tentativo ${a.attempt_number}`,
          outcome,
          indicators: [
            ['Esito', outcome],
            ...(a.situation_label ? [['Scenario giocato', a.situation_label] as [string, string]] : []),
            ['Punti', String(a.points_total)],
            ['Livello', a.level !== null ? String(a.level) : '—'],
            ['Errori', a.critical_errors ? `${a.errors_total}, di cui ${a.critical_errors} ${a.critical_errors === 1 ? 'critico' : 'critici'}` : String(a.errors_total)],
            ['Tempo', a.completion_time_ms !== null ? formatDuration(a.completion_time_ms) : '—'],
            ['Sequenza rispettata', yesNo(a.sequence_respected)],
            [
              'Obiettivi',
              a.objectives_total !== null ? `${a.objectives_completed} di ${a.objectives_total}` : String(a.objectives_completed),
            ],
            ['Iniziato', formatDateTime(a.started_at)],
          ],
          errors: (errors.get(a.attempt_id) ?? []).map((e) => ({
            time: timeOnly.format(new Date(e.at)),
            kind: `${e.kind === 'zona' ? 'Zona di pericolo' : 'Errore'}${e.critical ? ', critico' : ''}`,
            text: e.text,
          })),
        }
      }),
    footer: `Generato da QuestZero il ${formatDateTime(generatedAt)}. Esito e indicatori sono calcolati dal visore secondo i criteri dello scenario; punti e livello non decidono l'esito.`,
  }
}
