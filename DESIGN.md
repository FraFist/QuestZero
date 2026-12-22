---
name: QuestZero
description: Dashboard bianca e luminosa per chi forma alla sicurezza, a metà tra Notion e Google Classroom
colors:
  inchiostro: "#141416"
  grigio-testo: "#66666b"
  linea: "#e6e6e9"
  fondo: "#ffffff"
  campo: "#f1f1f2"
  campo-hover: "#e9e9eb"
  riquadro-grigio: "#f6f6f7"
  secondario: "#ededee"
  secondario-hover: "#dfdfe1"
  blu: "#2b50ff"
  blu-hover: "#2545e0"
  pericolo: "#b3201f"
  pericolo-hover: "#971a19"
  esito-superato: "#0a9a5f"
  esito-da-ripetere: "#d3302f"
  avatar: "#18224a"
  avviso: "#7b3fd0"
  incontro: "#0b7894"
  lezione: "#8a5220"
typography:
  famiglia: "Public Sans Variable, system-ui, sans-serif"
  titolo-pagina:
    fontSize: "2.75rem"
    fontWeight: 700
    lineHeight: 1.1
    letterSpacing: "-0.03em"
  titolo-sezione:
    fontSize: "1.375rem"
    fontWeight: 700
    letterSpacing: "-0.015em"
  titolo-carta:
    fontSize: "1.1875rem"
    fontWeight: 650
  testo:
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
rounded:
  piccolo: "7px"
  pulsante: "8px"
  copertina: "10px"
  riquadro: "12px"
  finestra: "14px"
---

# Design System: QuestZero

Questo documento descrive lo stile approvato da Francesco il 21/12/2026 con le anteprime in
`anteprime/definitive/`. Vale per la **parte del formatore** (Classi, Calendario, Sessioni,
Studenti, Report, Impostazioni) e per quella dello **studente** (home, classe, lezione, quiz
d'ingresso, calendario). Le pagine dell'**amministratore** e dell'**accesso** e il profilo dello
studente non sono ancora ridisegnati: tengono lo stile vecchio (`index.css` e `tema.css`, Reddit
Sans) finché non avranno le loro anteprime.

La pagina di **accesso** resta com'era il 16/12, su scelta di Francesco (22/12): tutta blu anche
sul telefono, con la Z grande al centro dietro il modulo.

Nel codice lo stile nuovo sta in `dashboard/src/formatore.css`, tutto dentro la classe radice
`.fo` con nomi che iniziano per `f-`: così non tocca le pagine con lo stile vecchio, e lo stile
vecchio non entra nelle pagine nuove.

## Overview

Bianco, luminoso, poche linee. Il riferimento è un mix di Notion (menu chiaro a sinistra, testo
nero, grigi caldi) e Google Classroom (ogni classe ha una copertina colorata con un disegno
grande). Il colore pieno compare solo nelle copertine; il resto dell'interfaccia è nero, grigio
e un solo blu per l'azione principale.

## Colors

- **Inchiostro `#141416`** per testo e titoli, mai nero puro. **Grigio `#66666b`** per il testo
  secondario. **Linea `#e6e6e9`** per separare righe e la barra del menu.
- **Blu `#2b50ff`** (premuto `#2545e0`): pulsante principale, link al passaggio del mouse,
  bordo del campo attivo, pallino delle sessioni aperte. Un solo blu, niente Blu Luce.
- **Grigi di superficie**: campi `#f1f1f2` (al passaggio `#e9e9eb`, attivo bianco con bordo blu),
  pulsante secondario `#ededee` (al passaggio `#dfdfe1`), riquadri laterali `#f6f6f7`.
- **Rosso `#b3201f`** solo per azioni che non si annullano (Elimina, Esci) e per gli errori.
- **Esiti**: pallino verde `#0a9a5f` superata, rosso `#d3302f` da ripetere, cerchio vuoto grigio
  per interrotta e mai iniziata. Il testo resta nero accanto al pallino.
- **Annunci della bacheca**: colori fissi, diversi da quelli delle classi: avviso viola
  `#7b3fd0`, incontro petrolio `#0b7894`, lezione marrone `#8a5220`.

### Annunci della bacheca

Tre tipi, ognuno con un colore pieno per il quadratino con l'icona (testo bianco) e per l'icona
nel modulo: Avviso `#7b3fd0` (altoparlante), Incontro `#0b7894` (calendario), Lezione `#8a5220`
(libro). Il modulo si apre da "Scrivi un annuncio alla classe"; i tipi sono pulsanti a scelta
singola, quello scelto ha lo sfondo grigio. L'annuncio è un riquadro con bordo sottile: in alto
tipo, autore e quando, poi il messaggio e, sotto, l'incontro (riquadro della data) o la lezione
(pulsante "Apri la lezione") su sfondo grigio chiaro.

### Tinte delle classi

Sei tinte, ognuna con una sfumatura per la copertina e tre toni per il disegno
(chiaro, medio, scuro):

| Nome | Sfumatura (115°) | Tinta piena | Chiaro | Medio | Scuro |
|---|---|---|---|---|---|
| Blu | `#101d6b → #2443e0 → #4a74ff` | `#2b50ff` | `#d6deff` | `#8fa5ff` | `#1a35b5` |
| Arancione | `#7a1f08 → #c2410f → #ff7a45` | `#c2410f` | `#ffe3d8` | `#ffb296` | `#b93c14` |
| Verde | `#04392a → #0a7a50 → #17b878` | `#0a7a50` | `#d2f5e4` | `#79d8ae` | `#07664a` |
| Giallo | `#ee9500 → #ffbe1f → #ffd95e` | `#ffbe1f` | `#fff6d9` | `#e39a00` | `#6d4600` |
| Rosa | `#6b0f3a → #c22763 → #f95f98` | `#b81f5b` | `#ffdfea` | `#ffa3c4` | `#a11d55` |
| Notte | `#070b1d → #18224a → #3a4a8c` | `#18224a` | `#dce1f7` | `#7381b5` | `#3b4878` |

Sul giallo il testo è scuro (`#141416`), sulle altre bianco. Nel Calendario gli incontri hanno
la tinta piena della classe. Dentro la pagina di una classe il pulsante principale prende la
tinta della classe; con una foto propria nel banner torna blu.

Disegni delle classi (SVG 120×100 con i tre toni): Casco, Furgone, Scatole, Cono, Muletto,
Fabbrica. Tinta e disegno sono salvati con la classe: alla creazione partono in automatico e il
formatore li cambia con il pennello, nel pop-up "Nuova classe" o sul banner della classe (pannello
con 6 tinte e 6 disegni; quelli scelti hanno il contorno scuro). Gli scenari hanno un disegno proprio; uno
scenario nuovo senza disegno usa quello generico.

Sotto tinte e disegni c'è "Immagine tua": il formatore carica una sua immagine (JPG, PNG o WebP,
fino a 10 MB), la sposta in alto o in basso con un cursore e la toglie. L'immagine prende il posto
del disegno, con un velo scuro a sinistra perché il nome resti leggibile; scegliere una tinta o un
disegno la toglie. Il cerchio del profilo mostra l'immagine del formatore (fino a 5 MB, tagliata
quadrata) o, senza immagine, le iniziali; si cambia in "Modifica il profilo".

## Typography

Un solo carattere, **Public Sans** (variabile, già nelle dipendenze), 16px, interlinea 1,5.

- Titolo della pagina: 2,75rem, peso 700, lettere strette (-0,03em); 2rem sul telefono.
- Titolo di sezione: 1,375rem, peso 700. Titolo di carta: 1,1875rem, peso 650.
- Etichette dei campi: 0,9375rem, peso 500. Testo secondario in grigio.
- Numeri in colonna con cifre a larghezza fissa (`tabular-nums`).

## Layout

- **Menu a sinistra**, largo 232px, bianco con una linea a destra, fisso in altezza: logo,
  poi Classi, Calendario, Sessioni (con il numero di sessioni aperte in un tondino blu),
  Studenti, Report. In fondo Impostazioni e il proprio nome con l'avatar.
- **Contenuto**: margini 56px sopra e 48px ai lati, larghezza massima 1020px al centro
  (1240px nel Calendario).
- **Telefono** (sotto 760px): il menu diventa una barra in basso con cinque voci, Classi,
  Calendario, Sessioni, Studenti, Profilo. Report e Impostazioni stanno dentro Profilo.
  Le finestre diventano fogli che salgono dal basso.
- Elenchi lunghi: righe con una linea sotto, raggruppate (per giorno, per lettera, per classe),
  20-25 alla volta con "Mostra altri". Filtri sopra l'elenco, con il conteggio a destra.

## Elevation & Depth

Niente ombre sulle carte e sulle righe. Un'ombra leggera (`0 10px 32px rgb(20 20 22 / .14)`)
solo per ciò che galleggia: il pop-up del profilo, la scheda di un incontro, i menu "⋯".
Le finestre al centro hanno lo sfondo scurito (`rgb(20 20 22 / .38)`) e nessuna ombra.

## Shapes

Angoli poco tondi: 7px voci del menu, 8px pulsanti e campi, 10px copertine, 12px riquadri,
14px finestre. Avatar e pallini tondi.

## Components

### Pulsanti
Alti 44px, angoli 8px, peso 600. Principale blu con testo bianco; secondario grigio `#ededee`;
pericolo rosso. Un solo pulsante principale per pagina, sempre nello stesso posto.
Le azioni minori sono link sottolineati in grigio o voci di un menu "⋯".

### Campi
Alti 44px, fondo grigio senza bordo; al clic fondo bianco e bordo blu; con un errore bordo rosso
e messaggio rosso sotto. Gli elenchi a tendina hanno la freccia disegnata a destra.

### Copertine
Sfumatura della tinta e disegno grande in basso a destra, che al passaggio del mouse si sposta
appena a sinistra (niente movimento con "riduci animazioni"). Le carte delle classi stanno in
una griglia di colonne da almeno 290px; sotto la copertina nome e una riga grigia.

### Finestre
- **Pop-up del profilo**: in basso a sinistra, largo 340px: avatar grande, nome, email, ruolo
  ed ente, "Esci" piccolo e rosso in basso a destra. Sul telefono contiene anche Report e
  Impostazioni.
- **Impostazioni**: finestra al centro larga 520px: profilo, email, password (con "Cambia"),
  ente assegnato dall'amministratore, "Esci" in basso a destra.
- **Conferme** per ciò che non si annulla: il testo dice cosa sparisce e cosa resta.
- **Avviso a scomparsa**: in basso al centro, fondo inchiostro, testo bianco, 3,5 secondi.

### Esiti
Pallino colorato più testo: "Superata", "Da ripetere", "Interrotta", "Mai iniziata", con il
numero di errori dopo la virgola. L'esito di una sessione è quello dell'ultimo tentativo.

## Do's and Don'ts

### Do:
- Testi brevi, in italiano semplice, neutri rispetto allo scenario: "Scenario", "studente",
  "sessione VR". Mai "situazione" né "partecipante" nell'interfaccia,
  tranne la scheda "Partecipanti" della classe.
- Nome e cognome dello studente accanto al codice in tutte le pagine del formatore; finché il
  nome manca si vede il codice.
- Pagine che reggono centinaia di classi e studenti: ricerca, filtri, gruppi e "Mostra altri".
- Pulsanti che salvano e rileggono dati veri; se una cosa non funziona ancora, il pulsante non
  c'è.

### Don't:
- Niente pastelli, niente ombre pesanti, niente angoli molto tondi.
- Niente grandi blocchi colorati pieni con un numero dentro: il colore pieno solo nelle
  copertine con il disegno.
- Niente riquadri tratteggiati, niente frasi di avviso in cima alla pagina.
- Niente barra nera "Solo anteprima": esiste solo nei file di `anteprime/`.
