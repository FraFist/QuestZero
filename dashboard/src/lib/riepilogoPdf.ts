// Disegna il riepilogo di gruppo (riepilogo.ts) su un PDF A4 e lo scarica (RF-30).
// Si carica solo al clic (import dinamico), come il report della sessione.
import { jsPDF } from 'jspdf'
import autoTable from 'jspdf-autotable'
import { logoPng } from './reportPdf'
import { formatDate, formatDateTimeFull } from './format'
import type { GroupSummary } from './riepilogo'

type Doc = jsPDF & { lastAutoTable?: { finalY: number } }

const INK: [number, number, number] = [11, 16, 38]
const MUTED: [number, number, number] = [97, 102, 119]
const LINE: [number, number, number] = [214, 217, 225]
const MARGIN = 18

export interface GroupReportInfo {
  scenarioName: string
  /** Classe (RF-31), se il riepilogo è di una classe. */
  className?: string
  from: string
  to: string
  /** Chi lo genera: nome del formatore o "Amministratore". */
  author: string
  generatedAt: string
  /** Report di tutte le classi: quanti hanno superato in ogni classe (punto 18). */
  classRows?: { name: string; superato: number; iscritti: number; senzaProve: number }[]
  /** Frase del periodo già scritta ("Dal 22 novembre al 21 dicembre 2026"). */
  periodText?: string
}

export async function downloadGroupPdf(summary: GroupSummary, info: GroupReportInfo): Promise<void> {
  const doc: Doc = new jsPDF({ unit: 'mm', format: 'a4', compress: true })
  const pageWidth = doc.internal.pageSize.getWidth()
  const pageHeight = doc.internal.pageSize.getHeight()
  const contentWidth = pageWidth - MARGIN * 2
  const after = (fallback: number) => doc.lastAutoTable?.finalY ?? fallback

  const logo = await logoPng()
  if (logo) doc.addImage(logo.data, 'PNG', MARGIN, 14, 7 * logo.ratio, 7, 'logo', 'FAST')
  doc.setFont('helvetica', 'normal').setFontSize(9).setTextColor(...MUTED)
  doc.text('Riepilogo della formazione pratica', pageWidth - MARGIN, 19, { align: 'right' })
  doc.setDrawColor(...LINE).setLineWidth(0.3).line(MARGIN, 26, pageWidth - MARGIN, 26)

  doc.setFont('helvetica', 'bold').setFontSize(18).setTextColor(...INK)
  doc.text(info.className ?? info.scenarioName, MARGIN, 40)

  const plain = {
    theme: 'plain' as const,
    margin: { left: MARGIN, right: MARGIN, bottom: 24 },
    styles: { font: 'helvetica', fontSize: 10, textColor: INK, cellPadding: { top: 1.4, bottom: 1.4, left: 0, right: 4 } },
    columnStyles: { 0: { textColor: MUTED, cellWidth: 58 } },
  }
  autoTable(doc, {
    ...plain,
    startY: 46,
    body: [
      ...(info.className ? [['Scenario', info.scenarioName]] : []),
      ['Periodo', info.periodText ?? `dal ${formatDate(`${info.from}T12:00:00`)} al ${formatDate(`${info.to}T12:00:00`)}`],
      ['Formatore', info.author],
      ['Studenti', String(summary.students)],
      ['Studenti con scenario superato', `${summary.studentsPassed} di ${summary.students}`],
      ['Tentativi', `${summary.attempts} (${summary.attemptsPassed} superati, ${summary.attemptsAborted} interrotti)`],
    ],
  })

  const table = {
    theme: 'plain' as const,
    margin: { left: MARGIN, right: MARGIN, bottom: 24 },
    tableWidth: contentWidth,
    styles: { font: 'helvetica', fontSize: 9, textColor: INK, cellPadding: { top: 1.6, bottom: 1.6, left: 0, right: 3 } },
    headStyles: { textColor: MUTED, fontStyle: 'normal' as const, lineWidth: { bottom: 0.3 }, lineColor: LINE },
  }

  let top = after(46) + 12
  if (info.classRows?.length) {
    doc.setFont('helvetica', 'bold').setFontSize(12).setTextColor(...INK)
    doc.text('Classi', MARGIN, top)
    autoTable(doc, {
      ...table,
      startY: top + 3,
      head: [['Classe', 'Superato', 'Non hanno provato']],
      body: info.classRows.map((c) => [c.name, `${c.superato} su ${c.iscritti}`, String(c.senzaProve)]),
      columnStyles: { 1: { cellWidth: 32 }, 2: { cellWidth: 40 } },
    })
    top = after(top) + 12
    if (top > pageHeight - 50) {
      doc.addPage()
      top = 24
    }
  }
  doc.setFont('helvetica', 'bold').setFontSize(12).setTextColor(...INK)
  doc.text('Studenti', MARGIN, top)
  autoTable(doc, {
    ...table,
    startY: top + 3,
    head: [['Studente', 'Tentativi', 'Ultimo esito', 'Tempo migliore', 'Errori']],
    body: summary.rows.map((r) => [r.name ? `${r.name}\n${r.code}` : r.code, String(r.attempts), r.lastOutcome, r.bestTime, String(r.errors)]),
  })

  top = after(top) + 12
  if (top > pageHeight - 50) {
    doc.addPage()
    top = 24
  }
  doc.setFont('helvetica', 'bold').setFontSize(12).setTextColor(...INK)
  doc.text(summary.topErrors.length ? 'Errori più frequenti nel gruppo' : 'Errori: nessuno nel gruppo', MARGIN, top)
  if (summary.topErrors.length) {
    autoTable(doc, {
      ...table,
      startY: top + 3,
      head: [['Errore', 'Tipo', 'Volte', 'Studenti']],
      body: summary.topErrors.map((e) => [e.label, e.kind === 'zona' ? 'Zona di pericolo' : 'Errore', String(e.occurrences), String(e.students)]),
      columnStyles: { 1: { cellWidth: 34 }, 2: { cellWidth: 18 }, 3: { cellWidth: 20 } },
    })
  }

  const footer = `Generato da QuestZero il ${formatDateTimeFull(info.generatedAt)}. Prova pratica in realtà virtuale svolta in presenza; esito e indicatori calcolati dal visore secondo i criteri dello scenario. Gli studenti sono identificati solo dal codice.`
  const pages = doc.getNumberOfPages()
  for (let i = 1; i <= pages; i++) {
    doc.setPage(i)
    doc.setFont('helvetica', 'normal').setFontSize(8).setTextColor(...MUTED)
    doc.text(doc.splitTextToSize(footer, contentWidth - 30), MARGIN, pageHeight - 16)
    doc.text(`Pagina ${i} di ${pages}`, pageWidth - MARGIN, pageHeight - 16, { align: 'right' })
  }

  const slug = (info.className ?? 'riepilogo').toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')
  doc.save(`${slug || 'riepilogo'}-${info.from}-${info.to}.pdf`)
}
