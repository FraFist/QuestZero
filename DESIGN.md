---
name: QuestZero
description: Dashboard chiara e ordinata per chi forma alla sicurezza, con il blu solo dove si agisce
colors:
  blu-elettrico: "#2b50ff"
  blu-elettrico-premuto: "#2545e0"
  notte: "#0b1026"
  grigio-testo: "#616677"
  fondo-pagina: "#eef1f7"
  fondo-spento: "#e3e7f0"
  carta: "#ffffff"
  testata-tabella: "#f7f8fc"
  linea: "rgb(11 16 38 / 0.09)"
  cielo: "#e1e7ff"
  cielo-inchiostro: "#2541d9"
  menta: "#d9f3e6"
  menta-inchiostro: "#0a6b3b"
  pesca: "#ffe6d3"
  pesca-inchiostro: "#94420c"
  lavanda: "#e8e4fc"
  lavanda-inchiostro: "#4a3bb0"
  sole: "#fff0c2"
  sole-inchiostro: "#6f5200"
  esito-positivo: "#0a6b3b"
  esito-positivo-fondo: "#e2f5ea"
  esito-negativo: "#b3261e"
  esito-negativo-fondo: "#fbe9e7"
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
  sm: "6px"
  md: "8px"
  lg: "10px"
  pill: "999px"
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
    backgroundColor: "{colors.cielo}"
    textColor: "{colors.cielo-inchiostro}"
  outcome-passed:
    backgroundColor: "{colors.esito-positivo-fondo}"
    textColor: "{colors.esito-positivo}"
    rounded: "{rounded.pill}"
    padding: "0 8px"
    height: "24px"
  outcome-failed:
    backgroundColor: "{colors.esito-negativo-fondo}"
    textColor: "{colors.esito-negativo}"
    rounded: "{rounded.pill}"
    padding: "0 8px"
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

La dashboard è il registro di chi conduce l'aula: ordinato, chiaro, sempre pronto da consultare. I dati stanno su carte bianche sopra un fondo grigio-azzurro tenue, con un solo carattere e un solo colore forte. Chi la usa guarda soprattutto le persone, non lo schermo, quindi ogni pagina deve dire subito a che punto si è e cosa fare adesso.

Il blu del marchio segna le azioni e il punto in cui ci si trova. I colori pastello accompagnano icone, avatar e date per far distinguere le cose a colpo d'occhio, senza portare da soli un'informazione. Quando la sessione è dal vivo, il registro lascia il posto a un pannello scuro con numeri enormi: è l'unico cambio di scena dentro l'applicazione.

I valori vengono da `dashboard/src/index.css` (la base) e da `dashboard/src/tema.css` (caricato dopo: dove i due differiscono, vale il tema).

**Key Characteristics:**
- Carte bianche senza bordo, su fondo tenue, con ombra appena visibile.
- Un solo carattere, Reddit Sans; JetBrains Mono solo per i codici.
- Un solo pulsante pieno per gruppo di azioni.
- Angoli contenuti, da 6 a 10px.
- Pannello scuro solo per la sessione dal vivo e per la vista in aula.

## Colors

Una base neutra leggermente azzurrata, un blu acceso per agire e cinque pastelli che danno un tono alle cose.

### Primary
- **Blu Elettrico** (#2b50ff): il colore del marchio. Pulsante principale, link, contorno del focus, barre dei dati, scelta attiva. Riempie una pagina intera solo nell'accesso da computer.
- **Blu Elettrico premuto** (#2545e0): il pulsante principale al passaggio del puntatore.

### Secondary
Ogni pastello va sempre in coppia: fondo chiaro e il suo inchiostro.
- **Cielo** (#e1e7ff, inchiostro #2541d9): la voce di menu o la scheda attiva, la riga scelta, le etichette di contesto.
- **Menta** (#d9f3e6, inchiostro #0a6b3b): icone, avatar, attività riuscite.
- **Pesca** (#ffe6d3, inchiostro #94420c): icone e avatar.
- **Lavanda** (#e8e4fc, inchiostro #4a3bb0): avatar della persona collegata, attività neutre.
- **Sole** (#fff0c2, inchiostro #6f5200): icone e note da leggere prima di proseguire.

### Neutral
- **Notte** (#0b1026): testo principale e fondo del pannello dal vivo. Sostituisce il nero ovunque.
- **Grigio testo** (#616677): testi di supporto, etichette, voci non attive.
- **Fondo pagina** (#eef1f7): lo sfondo dietro le carte.
- **Fondo spento** (#e3e7f0): avvisi neutri, binario delle barre di avanzamento.
- **Carta** (#ffffff): carte, tabelle, campi, barra laterale.
- **Linea** (rgb(11 16 38 / 0.09)): separatori tra righe e sezioni.

### Stati
- **Esito positivo** (#0a6b3b su #e2f5ea) ed **esito negativo** (#b3261e su #fbe9e7): superato, non superato, errori, conferme.
- **Sul pannello Notte**: etichette in grigio (#9297a4), errori in rosso chiaro (#ff8a80).

### Named Rules
**The Un Solo Blu Rule.** Il Blu Elettrico pieno vuol dire «qui si agisce» oppure «sei qui». Non si usa come decorazione delle pagine interne.

**The Mai Solo Colore Rule.** Ogni stato ha anche la sua parola: «Superato», «Non superato», «In corso». Togliendo il colore, la pagina deve dire le stesse cose.

**The Pastello in Coppia Rule.** Su un fondo pastello va solo il suo inchiostro, mai il grigio testo né un altro colore.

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

*Da allineare quando si rifinisce la pagina:* avatar, giorno nell'agenda e livello della classe sono ancora a 700; i titoli dei riquadri di Nuova sessione VR sono a 650, e la sua tabella ha l'intestazione in maiuscolo, diversa dalle altre.

## Layout

- **Cornice:** barra laterale bianca fissa di 264px e contenuto accanto, largo al massimo 1240px, con margini laterali da 20 a 56px.
- **Ritmo:** scala da 4 a 96px. 32px tra i blocchi della pagina, 24px dentro un blocco, 16px tra carte vicine, da 8 a 12px tra elementi dello stesso gruppo.
- **Griglie:** carte che si dispongono da sole (almeno 260px le classi, 210px le cifre). La pagina iniziale affianca le classi a una colonna di 340px per l'agenda.
- **Densità:** righe di tabella da 48px, controlli da 44 a 48px. Compatta ma facile da toccare anche su un tablet.
- **Barra delle scelte:** nei moduli lunghi, il riepilogo e il pulsante principale restano fissi in basso.
- **Sotto i 900px:** il menu diventa una barra di schede in basso, con icona ed etichetta; in alto restano logo, ente e uscita.
- **Sotto i 640px:** le tabelle principali diventano schede, una per riga; le cifre scorrono di lato; le classi diventano righe compatte.

## Elevation & Depth

La profondità è appena accennata: carta bianca, fondo tenue e un'ombra morbida di tinta Notte. L'ombra dice «questo è un foglio» e sostituisce il bordo; si alza solo quando qualcosa risponde al puntatore o sta davvero sopra la pagina.

### Shadow Vocabulary
- **Foglio** (`box-shadow: 0 1px 2px rgb(11 16 38 / 0.04), 0 4px 14px rgb(11 16 38 / 0.05)`): carte, tabelle, cifre e schede a riposo.
- **Sollevato** (`box-shadow: 0 2px 4px rgb(11 16 38 / 0.05), 0 14px 32px rgb(11 16 38 / 0.1)`): carta cliccabile al passaggio, finestra di dialogo, barra delle scelte.
- **Azione** (`box-shadow: 0 1px 2px rgb(43 80 255 / 0.25), 0 6px 16px rgb(43 80 255 / 0.22)`): solo il pulsante principale.

### Named Rules
**The Foglio Senza Bordo Rule.** Una carta ha l'ombra oppure un bordo, mai tutti e due. Il bordo resta a campi, pulsanti secondari e opzioni da scegliere. *Eccezione:* la barra delle scelte li ha entrambi, perché deve staccarsi da qualsiasi contenuto le scorra sotto.

## Shapes

- **Angoli contenuti:** 6px per i controlli (pulsanti, campi, voci di menu), 8px per i riquadri interni, 10px per carte, tabelle e finestre.
- **Pillola (999px):** solo per etichette brevi come gli esiti. **Cerchio:** avatar e punti di stato.
- **Icone:** disegnate per la dashboard in `dashboard/src/components/Icona.tsx`, a tratto singolo di 1.75 su griglia 24, estremità arrotondate.
- **La Z:** il simbolo del marchio, grande e trasparente (bianco all'8%), compare solo nella pagina di accesso. È sempre intero, dritto e di un solo colore, come vuole `brand/logo/GUIDA-LOGO.md`.

## Components

### Buttons
Netti e tranquilli: rispondono al tocco, non chiedono attenzione.
- **Shape:** angoli appena smussati (6px), alti 44px; 36px dentro le tabelle.
- **Primary:** Blu Elettrico pieno, testo bianco a 500, 24px ai lati, ombra Azione.
- **Hover / Focus:** al passaggio sale di 1px in 150ms, alla pressione scende di 1px in 90ms. Focus da tastiera: contorno blu di 2px, staccato di 2px (bianco su fondo blu o Notte).
- **Secondary:** bianco con bordo sottile (Notte al 14%), testo Notte.
- **Danger:** come il secondario, con testo e bordo rossi. Non è mai un rosso pieno.
- **Disabled:** opacità 0.45.

### Chips
- **Esito:** pillola alta 24px, testo a 500 e fondo chiaro dello stesso tono. «In corso» aggiunge un pallino fermo.
- **Contesto:** pillola Cielo per ciò che inquadra la pagina, per esempio l'ambiente scelto.

### Cards / Containers
- **Corner Style:** 10px.
- **Background:** bianco sul fondo pagina.
- **Shadow Strategy:** Foglio a riposo, Sollevato se è cliccabile e il puntatore ci passa sopra; in quel caso sale di 2px.
- **Border:** nessuno.
- **Internal Padding:** 32px (24px sul telefono e nei pannelli secondari).

### Tables
Il cuore del registro.
- **Intestazione:** fondo appena azzurrato (#f7f8fc), etichette a 500 in grigio testo, scritte normalmente.
- **Righe:** 48px, separate da una linea sottile, senza righe alterne. L'ultima non ha linea.
- **Azioni:** a destra, con pulsanti da 36px.

### Inputs / Fields
- **Style:** alto 48px, bianco, bordo sottile (Notte al 16%), angoli da 6px. L'etichetta è sempre visibile sopra il campo.
- **Focus:** bordo Blu Elettrico e alone di 3px al 20%.
- **Error:** bordo rosso e spiegazione in parole sotto il campo.

### Navigation
- **Barra laterale:** voci da 44px con icona e testo a 500 in grigio; quella attiva ha fondo Cielo, inchiostro Cielo e spessore 600. In fondo, chi è collegato e l'uscita.
- **Schede interne:** gruppo compatto su carta bianca; quella attiva è trattata come nel menu.
- **Telefono:** barra fissa in basso, con l'icona attiva su una pillola Cielo.

### Carta della classe
Testata a tinta piena con nome e livello, corpo bianco con studenti e prossimo incontro. **Provvisoria:** i sei colori della testata (assegnati in automatico in `dashboard/src/lib/classes.ts`) e i due cerchi chiari sono da ripensare con Francesco. Non vanno copiati in altri componenti.

### Pannello dal vivo
L'unico riquadro scuro delle pagine interne: fondo Notte, quattro misure con numeri enormi e una riga sottile sopra ognuna. Gli errori diventano rosso chiaro. La vista per l'aula è lo stesso linguaggio a tutto schermo. Accanto, ogni evento appena arrivato si illumina di blu e in 1,6s torna normale: è l'unico richiamo in movimento.

### Percorso a tappe
Prima, In aula, Dopo: tre carte numerate con una fascia di 4px in alto. Blu per la tappa di adesso, verde per quella fatta, grigia per quella che verrà.

### Pagina di accesso
Il momento del marchio. Sul computer è tutta Blu Elettrico, con la frase grande a sinistra, il modulo su una targa bianca a destra e la Z che si disegna sullo sfondo; entrando, la pagina blu sale come un sipario. Sul telefono è bianca, con logo blu e modulo direttamente sulla pagina.

## Do's and Don'ts

### Do:
- **Do** usare un solo pulsante Blu Elettrico pieno per gruppo di azioni; le altre sono secondarie.
- **Do** riusare i pezzi e le variabili già presenti prima di crearne di nuovi.
- **Do** mettere le informazioni su carte bianche da 10px con ombra Foglio.
- **Do** scrivere sempre lo stato a parole, oltre a colorarlo.
- **Do** tenere i controlli ad almeno 44px; 36px solo dentro le righe di tabella.
- **Do** usare il movimento come risposta: da 90 a 180ms, e quasi nullo per chi ha chiesto meno animazioni.
- **Do** progettare anche le pagine dello studente prima per il computer, poi controllarle sul telefono.

### Don't:
- **Don't** superare lo spessore 600 fuori dalla frase della pagina di accesso.
- **Don't** usare il nero puro: il testo è Notte (#0b1026).
- **Don't** usare il Blu Luce (#8fa2ff) o il Verde Uscita (#12c46b) nell'interfaccia chiara: come testo si leggono male.
- **Don't** mettere il Blu Elettrico sul fondo Notte: il contrasto è solo 3,3:1.
- **Don't** arrotondare le carte oltre i 10px.
- **Don't** usare riquadri tratteggiati.
- **Don't** aprire altri pannelli scuri oltre alla sessione dal vivo e alla vista per l'aula.
- **Don't** ridisegnare, ricolorare, ruotare o tagliare il logo e la Z.
- **Don't** estendere ad altri componenti i colori e i cerchi delle carte delle classi: sono da rivedere.
