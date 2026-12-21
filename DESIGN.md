---
name: QuestZero
description: Dashboard chiara e ordinata per chi forma alla sicurezza, con il blu solo dove si agisce
colors:
  blu-elettrico: "#2b50ff"
  blu-elettrico-premuto: "#2545e0"
  notte: "#0b1026"
  grigio-testo: "#616677"
  fondo-pagina: "#f5f6f8"
  fondo-spento: "#e9ebf0"
  scelta: "#eceef3"
  carta: "#ffffff"
  linea: "rgb(11 16 38 / 0.12)"
  esito-positivo: "#0a6b3b"
  esito-negativo: "#b3261e"
  grigio-su-notte: "#9297a4"
  errore-su-notte: "#ff8a80"
typography:
  display:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "clamp(2.75rem, 5.2vw, 4.75rem)"
    fontWeight: 700
    lineHeight: 1
    letterSpacing: "-0.035em"
  headline:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "2rem"
    fontWeight: 600
    lineHeight: 1.15
    letterSpacing: "-0.025em"
  title:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 600
    lineHeight: 1.15
    letterSpacing: "-0.015em"
  lead:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 400
    lineHeight: 1.6
  body:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.6
  small:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.6
  label:
    fontFamily: "Reddit Sans Variable, system-ui, sans-serif"
    fontSize: "0.8125rem"
    fontWeight: 500
    lineHeight: 1.6
  code:
    fontFamily: "JetBrains Mono Variable, ui-monospace, Consolas, monospace"
    fontSize: "clamp(3rem, 7vw, 5.5rem)"
    fontWeight: 500
    lineHeight: 1
    letterSpacing: "0.02em"
rounded:
  sm: "4px"
  md: "4px"
  lg: "6px"
spacing:
  s-1: "4px"
  s-2: "8px"
  s-3: "12px"
  s-4: "16px"
  s-5: "24px"
  s-6: "32px"
  s-7: "48px"
  s-8: "64px"
  s-9: "96px"
components:
  button-primary:
    backgroundColor: "{colors.blu-elettrico}"
    textColor: "{colors.carta}"
    rounded: "{rounded.sm}"
    padding: "0 24px"
    height: "44px"
  button-primary-hover:
    backgroundColor: "{colors.blu-elettrico-premuto}"
  button-secondary:
    backgroundColor: "{colors.carta}"
    textColor: "{colors.notte}"
    rounded: "{rounded.sm}"
    padding: "0 24px"
    height: "44px"
  button-danger:
    backgroundColor: "{colors.carta}"
    textColor: "{colors.esito-negativo}"
    rounded: "{rounded.sm}"
    padding: "0 24px"
    height: "44px"
  input:
    backgroundColor: "{colors.carta}"
    textColor: "{colors.notte}"
    rounded: "{rounded.sm}"
    padding: "0 16px"
    height: "48px"
  card:
    backgroundColor: "{colors.carta}"
    textColor: "{colors.notte}"
    rounded: "{rounded.lg}"
    padding: "32px"
  nav-item:
    textColor: "{colors.grigio-testo}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "44px"
  nav-item-active:
    backgroundColor: "{colors.scelta}"
    textColor: "{colors.notte}"
  outcome-passed:
    textColor: "{colors.esito-positivo}"
    height: "24px"
  outcome-failed:
    textColor: "{colors.esito-negativo}"
    height: "24px"
  live-panel:
    backgroundColor: "{colors.notte}"
    textColor: "{colors.carta}"
    rounded: "{rounded.lg}"
    padding: "32px"
---

# Design System: QuestZero

## Overview

**Creative North Star: "Il registro dell'istruttore"**

La dashboard è il registro di chi conduce l'aula: ordinato, chiaro, sempre pronto da consultare. I dati stanno su carte bianche con un filo di bordo, sopra un fondo grigio neutro, con un solo carattere e un solo colore forte. Chi la usa guarda soprattutto le persone, non lo schermo, quindi ogni pagina deve dire subito a che punto si è e cosa fare adesso.

Il blu del marchio segna le azioni e il punto in cui ci si trova. Verde e rosso dicono solo com'è andata. Tutto il resto è neutro: niente pastelli, niente ombre sulle carte. La dashboard serve per corsi diversi, quindi colori, icone e testi non parlano solo di antincendio. Quando la sessione è dal vivo, il registro lascia il posto a un pannello scuro con numeri enormi: è l'unico cambio di scena dentro l'applicazione.

I valori vengono da `dashboard/src/index.css` (la base) e da `dashboard/src/tema.css` (caricato dopo: dove i due differiscono, vale il tema).

**Key Characteristics:**
- Carte bianche con bordo sottile, su fondo neutro, senza ombra.
- Elenchi a righe con ricerca: devono reggere decine di classi e centinaia di studenti.
- Un solo carattere, Reddit Sans; JetBrains Mono solo per i codici.
- Un solo pulsante pieno per gruppo di azioni.
- Angoli poco tondi, da 4 a 6px.
- Pannello scuro solo per la sessione dal vivo e per la vista in aula.

## Colors

Una base neutra, un blu acceso per agire, verde e rosso per gli esiti. Nessun altro colore.

### Primary
- **Blu Elettrico** (#2b50ff): il colore del marchio. Pulsante principale, link, contorno del focus, barre dei dati, scelta attiva. Riempie una pagina intera solo nell'accesso da computer.
- **Blu Elettrico premuto** (#2545e0): il pulsante principale al passaggio del puntatore.

### Neutral
- **Notte** (#0b1026): testo principale e fondo del pannello dal vivo. Sostituisce il nero ovunque.
- **Grigio testo** (#616677): testi di supporto, etichette, voci non attive.
- **Fondo pagina** (#f5f6f8): lo sfondo dietro le carte.
- **Fondo spento** (#e9ebf0): avvisi neutri, avatar, binario delle barre di avanzamento.
- **Scelta** (#eceef3): voce di menu, scheda o riga attiva, con testo Notte e un segno blu accanto (icona o pallino).
- **Carta** (#ffffff): carte, tabelle, campi, barra laterale.
- **Linea** (rgb(11 16 38 / 0.12)): bordo delle carte, separatori tra righe e sezioni.

### Stati
- **Esito positivo** (#0a6b3b) ed **esito negativo** (#b3261e), come testo e punto, mai come fondo: superato, non superato, errori, conferme.
- **Sul pannello Notte**: etichette in grigio (#9297a4), errori in rosso chiaro (#ff8a80).

### Named Rules
**The Un Solo Blu Rule.** Il Blu Elettrico pieno vuol dire «qui si agisce» oppure «sei qui». Non si usa come decorazione delle pagine interne.

**The Mai Solo Colore Rule.** Ogni stato ha anche la sua parola: «Superato», «Non superato», «In corso». Togliendo il colore, la pagina deve dire le stesse cose.

**The Niente Pastelli Rule.** Nessun fondo tenue colorato, neanche per icone, avatar, date o esiti. Se una cosa va distinta, si usa la parola, la posizione o lo spessore.

## Typography

**Display Font:** Reddit Sans (con system-ui)
**Body Font:** Reddit Sans (con system-ui)
**Label/Mono Font:** JetBrains Mono (con ui-monospace, Consolas), solo per il codice di abbinamento

**Character:** Un sans aperto e amichevole ma ordinato. La gerarchia nasce da grandezza e colore, più che dallo spessore.

### Hierarchy
- **Display** (700, clamp(2.75rem, 5.2vw, 4.75rem), 1): solo la frase della pagina di accesso.
- **Headline** (600, 2rem, 1.15): il titolo della pagina; sul telefono 1.625rem.
- **Title** (600, 1.25rem, 1.15): titoli di sezione e nomi delle classi.
- **Lead** (400, 1.125rem, 1.6): la riga sotto il titolo, in grigio testo.
- **Body** (400, 1rem, 1.6): testo corrente, campi, pulsanti (a 500). Massimo 62 caratteri per riga.
- **Small** (400, 0.875rem, 1.6): tabelle, testi di supporto, etichette dei campi (a 500).
- **Label** (500, 0.8125rem): intestazioni di tabella, esiti, note brevi.
- **Code** (JetBrains Mono 500, clamp(3rem, 7vw, 5.5rem), 1): le 6 cifre del visore.
- **Misure dal vivo** (500, clamp(2.5rem, 4.4vw, 3.75rem), 1): tempo, errori, punti. In aula crescono fino a clamp(3.5rem, 9vw, 9rem).

### Named Rules
**The Seicento Massimo Rule.** Tre spessori: 400 per leggere, 500 per etichette e pulsanti, 600 per titoli, cifre e voci attive. Il 700 vive solo nella frase della pagina di accesso.

**The Cifre in Colonna Rule.** Numeri in tabella, tempi e conteggi usano cifre a larghezza fissa e, in colonna, si allineano a destra.

## Layout

- **Cornice:** barra laterale bianca fissa di 264px e contenuto accanto, largo al massimo 1240px, con margini laterali da 20 a 56px.
- **Ritmo:** scala da 4 a 96px. 32px tra i blocchi della pagina, 24px dentro un blocco, 16px tra carte vicine, da 8 a 12px tra elementi dello stesso gruppo.
- **Griglie:** carte che si dispongono da sole (almeno 300px le classi dello studente). La pagina iniziale affianca le classi a una colonna di 300px per l'agenda.
- **Densità:** righe di tabella da 48px, controlli da 44 a 48px. Compatta ma facile da toccare anche su un tablet.
- **Barra delle scelte:** nei moduli lunghi, il riepilogo e il pulsante principale restano fissi in basso.
- **Sotto i 900px:** il menu diventa una barra di schede in basso, con icona ed etichetta; in alto restano logo, ente e uscita.
- **Sotto i 640px:** le tabelle principali diventano schede, una per riga; le cifre vanno due per riga; i filtri si impilano. Niente esce dallo schermo di lato.

## Elevation & Depth

La pagina è piatta: un filo di bordo separa la carta dal fondo. L'ombra vuol dire solo «questo sta sopra la pagina».

### Shadow Vocabulary
- **Sopra** (`box-shadow: 0 4px 16px rgb(11 16 38 / 0.1)`): solo la finestra di dialogo e la barra fissa delle scelte.

### Named Rules
**The Filo di Bordo Rule.** Carte, tabelle e riquadri hanno un bordo di 1px e nessuna ombra. Al passaggio del puntatore il bordo si scurisce; la carta non si muove. Mai una fascia colorata su un solo lato.

## Shapes

- **Angoli contenuti:** 4px per controlli e riquadri interni, 6px per carte, tabelle e finestre.
- **Cerchio:** solo avatar e punti di stato. Niente pillole.
- **Icone:** disegnate per la dashboard in `dashboard/src/components/Icona.tsx`, a tratto singolo di 1.75 su griglia 24, estremità arrotondate. Sempre senza riquadro colorato dietro. La fiamma compare solo negli scenari di incendio; uno scenario sconosciuto usa il visore.
- **La Z:** il simbolo del marchio, grande e trasparente (bianco all'8%), compare solo nella pagina di accesso. È sempre intero, dritto e di un solo colore, come vuole `brand/logo/GUIDA-LOGO.md`.

## Components

### Buttons
Netti e tranquilli: rispondono al tocco, non chiedono attenzione.
- **Shape:** angoli appena smussati (4px), alti 44px; 36px dentro le tabelle.
- **Primary:** Blu Elettrico pieno, testo bianco a 500, 24px ai lati, nessuna ombra.
- **Hover / Focus:** al passaggio sale di 1px in 150ms, alla pressione scende di 1px in 90ms. Focus da tastiera: contorno blu di 2px, staccato di 2px (bianco su fondo blu o Notte).
- **Secondary:** bianco con bordo sottile (Notte al 14%), testo Notte.
- **Danger:** come il secondario, con testo e bordo rossi. Non è mai un rosso pieno.
- **Disabled:** opacità 0.45.

### Chips
- **Esito:** la parola a 500 con un punto di 8px davanti, senza fondo. Punto pieno verde, rosso o blu («In corso»); punto vuoto grigio per ciò che aspetta o non ha esito.
- **Contesto:** testo in grigio, per esempio l'ambiente in Nuova sessione VR.

### Cards / Containers
- **Corner Style:** 6px.
- **Background:** bianco sul fondo pagina.
- **Border:** 1px, colore Linea. Nessuna ombra.
- **Internal Padding:** 32px (24px sul telefono e nei pannelli secondari).

### Tables
Il cuore del registro.
- **Intestazione:** etichette a 500 in grigio testo, scritte normalmente.
- **Righe:** 48px, separate da una linea sottile, senza righe alterne. L'ultima non ha linea.
- **Azioni:** a destra, con pulsanti da 36px.
- **Ricerca e conteggio:** sopra ogni elenco che può crescere (sessioni, studenti; le classi oltre le 8).

### Inputs / Fields
- **Style:** alto 48px, bianco, bordo sottile (Notte al 16%), angoli da 4px. L'etichetta è sempre visibile sopra il campo.
- **Focus:** bordo Blu Elettrico e alone di 3px al 20%.
- **Error:** bordo rosso e spiegazione in parole sotto il campo.

### Navigation
- **Barra laterale:** voci da 44px con icona e testo a 500 in grigio; quella attiva ha fondo Scelta, testo Notte a 600 e icona blu. In fondo, chi è collegato e l'uscita.
- **Schede interne:** gruppo compatto su carta bianca; quella attiva è trattata come nel menu.
- **Telefono:** barra fissa in basso, con l'icona attiva in blu.

### Classi
- **Formatore e amministratore:** una riga per classe, con nome e corso insieme, studenti e prossimo incontro.
- **Studente:** una carta bianca con nome, corso e cosa fare adesso, perché di solito ha una o due classi.
- **Pagina della classe:** nome e corso direttamente sulla pagina, senza testata colorata.

### Cifre in apertura
Una sola striscia tra due linee, con le cifre separate da un filo. Non carte, non icone.

### Pannello dal vivo
L'unico riquadro scuro delle pagine interne: fondo Notte, quattro misure con numeri enormi e una riga sottile sopra ognuna. Gli errori diventano rosso chiaro. La vista per l'aula è lo stesso linguaggio a tutto schermo. Accanto, ogni evento appena arrivato si illumina di blu e in 1,6s torna normale: è l'unico richiamo in movimento.

### Percorso a tappe
Prima, In aula, Dopo: tre carte numerate. La tappa di adesso ha il bordo blu; lo stato è scritto accanto al titolo.

### Pagina di accesso
Il momento del marchio. Sul computer è tutta Blu Elettrico, con la frase grande a sinistra, il modulo su una targa bianca a destra e la Z che si disegna sullo sfondo; entrando, la pagina blu sale come un sipario. Sul telefono è bianca, con logo blu e modulo direttamente sulla pagina.

## Do's and Don'ts

### Do:
- **Do** usare un solo pulsante Blu Elettrico pieno per gruppo di azioni; le altre sono secondarie.
- **Do** riusare i pezzi e le variabili già presenti prima di crearne di nuovi.
- **Do** mettere le informazioni su carte bianche da 6px con un filo di bordo.
- **Do** scrivere sempre lo stato a parole, oltre a colorarlo.
- **Do** tenere i controlli ad almeno 44px; 36px solo dentro le righe di tabella.
- **Do** usare il movimento come risposta: da 90 a 180ms, e quasi nullo per chi ha chiesto meno animazioni.
- **Do** progettare anche le pagine dello studente prima per il computer, poi controllarle sul telefono.

### Don't:
- **Don't** superare lo spessore 600 fuori dalla frase della pagina di accesso.
- **Don't** usare il nero puro: il testo è Notte (#0b1026).
- **Don't** usare il Blu Luce (#8fa2ff) o il Verde Uscita (#12c46b) nell'interfaccia chiara: come testo si leggono male.
- **Don't** mettere il Blu Elettrico sul fondo Notte: il contrasto è solo 3,3:1.
- **Don't** arrotondare le carte oltre i 6px.
- **Don't** usare fondi pastello, ombre sulle carte, sfumature o cerchi decorativi.
- **Don't** scrivere testi che valgono solo per l'antincendio: i nomi arrivano dal corso e dallo scenario.
- **Don't** usare riquadri tratteggiati.
- **Don't** aprire altri pannelli scuri oltre alla sessione dal vivo e alla vista per l'aula.
- **Don't** ridisegnare, ricolorare, ruotare o tagliare il logo e la Z.
