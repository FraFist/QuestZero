# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Formatore** (utente principale della dashboard). Può essere sia una persona interna all'azienda che forma i colleghi (per esempio il responsabile della sicurezza o il capo magazzino), sia un formatore esterno o un ente di formazione che va nelle aziende. La dashboard deve andare bene per entrambi. Organizza gli studenti in classi, conduce le sessioni nel visore e fa il debriefing.
- **Studente** (partecipante alla simulazione): fa lo scenario nel visore. Se il formatore gli ha dato l'accesso con l'email, nella dashboard si prepara prima del visore (quiz d'ingresso, lezioni), poi ripassa i propri errori e consulta i propri risultati (RF-21, RF-24, RF-25, RF-33, RF-34). Usa la sua area **soprattutto dal computer**, in azienda o a casa; dal telefono deve funzionare, ma viene dopo.
- **Amministratore**: crea gli account (RF-35), gestisce gli enti clienti e i corsi che ognuno offre (RF-36), sposta gli studenti tra formatori e vede tutto (RF-22).

## Product Purpose

QuestZero è una piattaforma di formazione sulla sicurezza sul lavoro con realtà virtuale e gamification. Lo studente affronta nel visore un'emergenza incendio in un magazzino logistico. La dashboard web permette al formatore di preparare la sessione, seguirla mentre succede e poi valutarla e documentarla. Seguire dal vivo (RF-16) conta quanto avere esiti, errori e report affidabili da conservare (RF-17, RF-18, RF-19, RF-30).

La formazione è ibrida: lo studio sulla dashboard, prima e dopo, sostiene la prova pratica nel visore, che resta in presenza. È un supporto allo studio, non un corso e-learning certificato.

Progetto universitario (Ingegneria del Software), MVP da consegnare entro fine dicembre 2026.

## Positioning

L'esito e gli indicatori (errori, tempo, sequenza rispettata) li calcola il visore secondo i criteri dello scenario; punti e livello sono solo gamification e non decidono mai l'esito (RF-8). Il formatore vede quindi la stessa valutazione che lo studente ha ricevuto nella simulazione, mentre accade, e la ritrova identica nel report. Gli errori fatti nel visore portano lo studente alle lezioni da ripassare (RF-25).

## Operating Context

- **Prima dell'aula:** il formatore crea la classe scegliendo il corso, iscrive gli studenti e fissa gli incontri (data, luogo, tipo). Lo studente fa il quiz d'ingresso e le lezioni; il formatore vede chi è preparato e gli argomenti deboli, senza classifiche (RF-33).
- **Durante la sessione:** il formatore è accanto allo studente che indossa il visore, con un portatile o un tablet, e guarda la dashboard a colpo d'occhio mentre segue la persona. Crea la sessione, legge il codice di 6 cifre allo studente, poi segue tempo, errori e punti. Al resto dell'aula si proietta quello che vede chi indossa il visore (RF-9), dal client VR.
- **Dopo la sessione:** debriefing sulla linea del tempo del tentativo (RF-27). Poi, alla scrivania, il formatore rivede risultati ed errori più frequenti e scarica il report PDF della sessione, il CSV o il riepilogo PDF di gruppo per il fascicolo dell'azienda (RF-19, RF-29, RF-30).
- Lingua dell'interfaccia: italiano.

## Capabilities and Constraints

- Ruoli: formatore, studente, amministratore; nessuna registrazione libera (RF-20). Ogni formatore vede solo i propri studenti e sessioni (RF-22).
- Classi: ognuna è di un formatore e segue un solo corso; uno studente può stare in più classi (RF-31).
- Corsi: antincendio di livello 1, 2 e 3, caricati come dati e non modificabili dalla dashboard (RF-32). Il percorso dello studente ha tre tappe: Prima, In aula, Dopo (RF-34).
- Enti: studenti, classi e sessioni stanno nell'ente del loro formatore, che crea classi solo con i corsi offerti dal suo ente (RF-36).
- Sessione: per uno studente, oppure per un ospite senza account che resta fuori da risultati, riepiloghi e xAPI (RF-38). Il visore si abbina con un codice di 6 cifre valido 10 minuti; la sessione si chiude dal formatore o dopo 30 minuti di inattività (RF-23). Un solo visore alla volta.
- Scelta dell'emergenza: il formatore ne sceglie una o "Casuale" (RF-37); nelle sessioni di classe compaiono solo quelle previste dal corso (RF-39).
- **Parole dell'interfaccia:** quella che requisiti e codice chiamano "situazione" (es. quadro elettrico in fiamme), nell'interfaccia si chiama **scenario**; il luogo simulato, che requisiti e codice chiamano "scenario" (il magazzino), nella nuova sessione si chiama **ambiente**. Nell'interfaccia si dice "studente", non "partecipante"; fa eccezione la scheda "Partecipanti" della classe, che comprende anche il formatore (RF-44).
- Vista dal vivo: gli eventi devono comparire entro 3 secondi (RNF-4) e la vista va raggiunta in al massimo 3 clic dalla pagina iniziale (RNF-8).
- Privacy: nelle pagine del formatore, nel PDF e nel file per Excel lo studente ha nome, cognome e codice; nel visore e in xAPI solo il codice. La sua email non esce mai dal sistema di login (RNF-19). Informativa da accettare al primo accesso (RNF-18).
- Un solo ambiente nell'MVP (il magazzino); altri si aggiungono senza toccare dashboard e backend: etichette di errori, obiettivi e zone arrivano dal catalogo, mai scritte nella dashboard (RNF-14).
- Uscite: PDF, CSV e xAPI verso un sistema esterno (RF-15).
- Fuori dall'MVP: certificati, presenze e ore di frequenza, modifica dei corsi dalla dashboard, esito della prova pratica reale, ripassi programmati, SCORM/cmi5, avvio da LMS, più visori insieme, interruzione dalla dashboard. Elenco completo in `docs/requisiti.md`.
- Allenamento da casa nel browser (RF-47): lo accende il formatore principale per classe; non è una prova e non cambia l'esito. Interruttore e collegamento ci sono, manca la versione browser dello scenario (Unity).
- Una classe può avere più formatori (RF-46): il principale e i colleghi che aggiunge, con meno poteri.
- **Fase attuale (21/12/2026):** le pagine esistenti sono quelle dell'MVP e si rifiniscono una per una prima della consegna. Superata la decisione di novembre di lavorare solo sulle fondamenta.
- Stack esistente: React + Vite + TypeScript (dashboard), Supabase (backend), Unity/OpenXR (visore, sviluppato a parte).

## Brand Commitments

- Nome: sempre **QuestZero** (mai "Questzero", "Quest Zero", "QUESTZERO").
- Logo e simbolo (la Z come via di fuga) con il kit in `brand/logo/kit/` e le regole d'uso in `brand/logo/GUIDA-LOGO.md`: non va ridisegnato, ricolorato o riscritto con un altro carattere.
- I colori del marchio sono nella guida del logo; la guida dice esplicitamente che i mockup sono indicativi e che l'unico elemento definitivo è il logo.

## Evidence on Hand

- Nessun cliente, testimonianza o dato reale: non inventarne. L'azienda del fratello di Francesco è il riferimento per capire le necessità, non un cliente dichiarato.
- **Poliba è solo un ente di esempio** nei dati di prova: mai presentarlo come cliente o partner.
- I contenuti in `backend/supabase/seed.sql` sono da rivedere dall'esperto di sicurezza: etichette dello scenario segnaposto, lezioni e quiz scritti per lo sviluppo, alcune lezioni segnate `draft`. Non presentarli come materiale approvato.
- Dati di prova solo in locale: `backend/scripts/utenti-demo.mjs` e il visore finto `backend/scripts/visore-finto.mjs`.
- Requisiti e prove di verifica: `docs/requisiti.md`; contratto degli eventi: `docs/eventi-xapi.md`; stato: `docs/stato.md`.

## Product Principles

1. **Si legge con uno sguardo.** Durante la sessione il formatore guarda la persona, non lo schermo: tempo, errori e stato devono capirsi in un secondo.
2. **Quello che dice il visore è la verità.** Esito e indicatori si mostrano come li ha calcolati il visore, mai ricalcolati; ciò che si vede dal vivo è ciò che finisce nel report.
3. **Fuori dalla dashboard lo studente è un codice.** Il formatore vede nome e cognome; visore, eventi e dati inviati fuori hanno solo il codice partecipante.
4. **Lo scenario non è scritto nella dashboard.** Errori, obiettivi, zone, nomi, lezioni e corsi arrivano dai dati, così un contenuto nuovo non richiede di rifare le pagine.
5. **Studio e visore sono un percorso solo.** Prima, In aula, Dopo: ogni pagina dice allo studente e al formatore a che punto sono e cosa fare adesso.

## Accessibility & Inclusion

- Contrasti dei colori del marchio misurati in `brand/logo/GUIDA-LOGO.md` (WCAG): rispettarli.
- Tutte le funzioni usabili da tastiera; nessuna informazione affidata al solo colore (esiti con testo, non solo verde o rosso).
