# Copioni degli incendi in magazzino

Come va ogni partita, dal giro di controllo ai Vigili del Fuoco. I testi e i numeri usati dal visore stanno in `unity/Assets/QuestZero/Scenari/`; se cambiano lì, va aggiornato anche questo file.

**Da dove viene ogni passo:** **D1–D4** = capitolo della dispensa (le slide dicono le stesse cose). **A** = Appendice A del documento di contesto. **N** = scelta nostra per il gioco, da far rivedere al docente.

Cosa si vede dopo ogni scelta, giusta o sbagliata, è in [conseguenze.md](conseguenze.md).

## Gli incendi in breve

| Incendio | Parte da | Si spegne con | Naspo | Come si esce |
|---|---|---|---|---|
| [Ciabatta](#1-ciabatta-sovraccarica) | Banco imballaggi | Polvere, dopo aver tolto tensione | Solo a tensione tolta | Dopo aver spento, o subito se il fuoco cresce |
| [Cartone](#2-cartone-vicino-a-unuscita) | Cumulo vicino a un'uscita | **Naspo**; vanno bene polvere e schiuma | **Sì, è la prova con il naspo** | Da un'altra uscita: la più vicina è piena di fumo |
| [Scaffalatura](#3-scaffalatura-già-in-fiamme) | Scaffale alto | Non si spegne | No | **Subito** |
| [Solvente](#4-solvente-versato) | Pozza nella zona merci | Schiuma; va bene la polvere, la CO2 è più debole | No: il getto pieno sparge il liquido | Dopo aver spento, o subito se la pozza si allarga |
| [Quadro elettrico](#5-quadro-elettrico) | Quadro di zona | CO2 o polvere | No | Dopo aver spento, o subito se il fuoco cresce |

L'incendio lo sceglie il formatore, oppure esce a caso.

## Perché ogni partita è diversa
Ciabatte, cumuli di cartone, scaffali, taniche e quadri sono **sempre tutti nel magazzino** e prima dell'incendio sembrano uguali. A ogni tentativo il visore ne sceglie uno e brucia quello. Il punto della partita precedente è escluso, anche se cambia chi gioca.

| Incendio | Punti diversi in cui può partire | Partite diverse |
|---|---|---|
| Ciabatta | 6: tre banchi imballaggi, banco operativo, etichette, ricevimento | 12 |
| Cartone | 3: vicino a U2, U3 e U4 | 9 |
| Scaffalatura | 6: tutti gli scaffali | 12 |
| Solvente | 3: due nella zona merci, uno vicino al portone | 9 |
| Quadro elettrico | 3: zona ovest, zona est, montacarichi | 9 |

Cambiano anche: dove si trova il collega (5 posti), quale estintore è più vicino, quale uscita si riempie di fumo, se c'è una porta tagliafuoco da chiudere e quale, e i quattro pericoli del giro. Gli stessi pericoli escono in incendi diversi, quindi il giro non fa capire cosa brucerà. Un pericolo segnalato non è mai il punto dell'incendio.

Alcuni oggetti possono essere solo pericoli del giro e non bruciano mai: il cumulo negli imballaggi, perché il naspo finirebbe accanto alle ciabatte in tensione, e la ciabatta della ricarica, perché è vicina alle batterie. Per lo stesso motivo non brucia il quadro della ricarica. Il cartone che può bruciare sta sempre lontano da ciabatte e quadri, più della portata del getto.

I punti sono in [mappa-inneschi.png](mappa-inneschi.png). Posti e combinazioni sono una scelta nostra (N).

![Punti in cui può partire l'incendio](mappa-inneschi.png)

## Prima parte: il giro di controllo
Uguale per tutti gli incendi. Chi gioca è l'addetto antincendio di turno e cerca quattro pericoli.

| Cosa trova | Perché è un pericolo | Fonte |
|---|---|---|
| Una ciabatta sovraccarica: una sola tra tutte quelle del magazzino | Si surriscalda | D1 |
| Rifiuti sulla via di esodo | Bruciano e bloccano l'uscita | D1 |
| Una porta tagliafuoco bloccata aperta con un cuneo | Non ferma più fumo e fuoco | D2 (la porta deve chiudersi da sola); cuneo: N |
| Un estintore nascosto dalla merce | Deve essere visibile e raggiungibile | D2 |

L'incendio parte 5 secondi dopo il quarto pericolo trovato, oppure dopo 2 minuti (N). Con meno di due pericoli segnalati si prende un errore non grave (N). Durante il giro si possono leggere le schede del corso.

I quattro pericoli cambiano posto a ogni partita e non sono mai nel punto in cui poi scoppia l'incendio.

## Passi comuni a tutti gli incendi

| Passo | Cosa fa chi gioca | Se sbaglia o lo salta | Fonte |
|---|---|---|---|
| Allarme | Preme il pulsante rosso più vicino: parte la sirena e viene avvisato il gestore dell'emergenza | Errore, e il tentativo **non è superato**: l'allarme viene prima di tutto | D3; non superato: N (per A è grave, non critico) |
| Soccorsi | Con il telefono chiama il 115 o il 112 e sceglie cosa dire: indirizzo e telefono, tipo di emergenza, persone, reparto, estensione, materiali | Chiamata incompleta o imprecisa: un errore solo per tutta la telefonata. Mai fatta: errore | D3 (il corso cita solo il 115); 112 e un errore solo: N |
| Decisione | Guarda il fuoco e sceglie se intervenire o evacuare | Voler intervenire su un fuoco troppo esteso: errore | D3 |
| Spegnimento | Prende il mezzo, toglie la spina o apre la valvola, tiene l'uscita alle spalle, mira alla base muovendosi a ventaglio | Getto sulle fiamme o sul fumo: errore. Fiamme tra sé e l'uscita libera più vicina per 2 secondi mentre spruzza: **errore critico** | D3, D4; critico: A; 2 secondi: N |
| Verifica | Resta a guardare 3 secondi (A) che non ci siano braci | Errore se va via subito | D4 |
| Collega | Lo calma e lo porta con sé | Metterlo nel panico: errore. Uscire senza di lui: **errore critico** | D3; critico: N |
| Porta tagliafuoco, se ce n'è una tra il fuoco e la via d'uscita | La chiude quando sono passati tutti e due | Errore se la lascia aperta | D3 |
| Uscita | Cammina basso fino a un'uscita libera | Montacarichi: **errore critico** | D4 + N per camminare basso (il corso lo dice per chi si avvicina al fuoco); critico: A |
| Punto di raccolta | Fa l'appello | Appello sbagliato: errore. Rientrare: **errore critico** | D3; appello e critico: A |
| Vigili del Fuoco | Descrive i luoghi | Non dire nulla o voler rientrare con loro: errore | D3 |

Prima l'allarme e poi i soccorsi è l'ordine del corso, ma il gioco lo consiglia soltanto: chiamare il 115 prima dell'allarme non è un errore (N). Dare l'allarme, o togliere la tensione, quando il getto è già cominciato invece è un errore (A).

Muoversi a ventaglio, partire dalle fiamme più vicine e stare bassi sono istruzioni che il gioco dà ma non valuta (N: l'Appendice A dava dei punti). Nella telefonata il corso cita anche le indicazioni per arrivare nei luoghi difficili da trovare: qui non ci sono (N). Gli altri passi si possono fare in ordine diverso, se non è pericoloso.

**Quando il fuoco diventa troppo esteso** estintori e naspo non lo spengono più e l'obiettivo diventa uscire. Per il corso un estintore può comunque rallentare un incendio più grave in attesa di mezzi più potenti (D4): nel gioco conta mettersi in salvo (D3). Non è un fallimento: chi evacua bene supera la prova (D3, A). Se il fuoco diventa troppo esteso durante la partita, cominciare un nuovo getto è un errore non critico (N); dal primo getto si hanno 15 secondi per smettere: usare ancora un estintore o il naspo dopo quei 15 secondi, anche a raffiche brevi, è un **errore critico** (A). Nella scaffalatura, già tutta in fiamme dall'inizio, l'errore critico scatta subito (N: l'Appendice A dice 15 secondi).

## 1. Ciabatta sovraccarica
**Dove parte:** sotto uno dei sei banchi con una ciabatta: tre negli imballaggi, banco operativo, banco etichette o ricevimento. **Cosa brucia:** cartone, vicino a una ciabatta sotto tensione.

1. Esce fumo dal banco: uno scatolone ha preso fuoco. Il collega è disorientato.
2. Allarme e chiamata ai soccorsi.
3. Decide di intervenire, perché il fuoco è piccolo.
4. **Toglie tensione** dal quadro generale o dal quadro di zona (D3; farlo prima di spegnere: A).
5. Sceglie il mezzo:

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Polvere | Giusto: spegne il cartone e si può usare sugli impianti elettrici | D1, D2 |
| Schiuma, a tensione tolta | Funziona, ma dà meno punti | A |
| Naspo, a tensione tolta | Funziona, ma dà meno punti | D1; punti: N |
| CO2 | Errore: le fiamme calano, le braci restano e il fuoco riparte. L'Appendice A la accettava con 5 punti: abbiamo seguito la dispensa | D2 |
| Schiuma o naspo **con la tensione** | **Errore critico**: rischio di scossa | D1, D2; critico: A |

6. Spegne e controlla le braci. Porta in salvo il collega, chiude la porta tagliafuoco se ce n'è una da chiudere, ed esce.

**Se perde tempo:** dopo circa un minuto e mezzo il fuoco passa agli scatoloni vicini, dopo circa quattro minuti è troppo esteso (N, più lento dell'Appendice A per lasciare il tempo di leggere). Usare la polvere senza aver tolto tensione è un errore, non critico: il corso la ammette.

## 2. Cartone vicino a un'uscita
**Dove parte:** da un cumulo di cartone e rifiuti accanto a un'uscita: U2, U3 o U4. **Cosa brucia:** solo cartone, nessun impianto elettrico vicino.

1. Il cumulo brucia e il fumo riempie l'uscita accanto.
2. Allarme, soccorsi, decisione di intervenire. Non c'è tensione da togliere.
3. **Prova con il naspo:** apre la valvola, srotola il tubo, apre la lancia e mira alla base (D2 per i componenti; i gesti in quest'ordine: N; mira: D4).

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Naspo | Il migliore: l'acqua raffredda anche le braci | D1 |
| Polvere | Va bene | D1 |
| Schiuma | Va bene, è meno efficace | D1 |
| CO2 | Errore: il fuoco riparte dalle braci | D2 |

4. Controlla le braci, raggiunge il collega ed **esce da un'altra parte**. Entrare nell'uscita piena di fumo conta come errore (N).

Qui il passo «chiudere la porta tagliafuoco» non c'è: le porte sono lontane e chiuderle obbligherebbe a tornare indietro invece di uscire (N). Il naspo non è l'idrante della scheda dell'ente: l'idrante ha una manichetta da stendere e si prova in presenza.

## 3. Scaffalatura già in fiamme
**Dove parte:** uno qualsiasi dei sei scaffali, già in fiamme fino in alto. Il fumo scende e blocca un'uscita.

1. Allarme e soccorsi.
2. **Decide di evacuare**: è la risposta giusta e dà il punteggio pieno (D2: l'estintore serve solo ai principi d'incendio; D3).
3. Cammina basso, calma il collega, e lo porta via.
4. Se il collega è negli imballaggi o nella ricarica, si chiudono la porta tagliafuoco alle spalle ed escono da lì. Altrimenti escono dal magazzino dalla parte opposta al fuoco.

Se sceglie «Provo a spegnerlo» prende un errore e può cambiare idea. Se usa davvero un estintore o il naspo è subito un **errore critico** (critico: A; subito: N).

## 4. Solvente versato
**Dove parte:** una tanica perde in uno dei tre punti di sosta delle merci e la pozza prende fuoco. **Cosa brucia:** un liquido infiammabile, classe B.

1. Allarme, soccorsi, decisione di intervenire. Non c'è tensione da togliere.
2. Sceglie il mezzo e resta ad almeno 3 metri (D4; con la CO2 deve avvicinarsi, perché arriva a circa 2 metri, D2).

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Schiuma | La migliore: copre il liquido e gli toglie l'aria | D1 |
| Polvere | Va bene | D1 |
| CO2 | Si può usare, ma è meno efficace | D1 |
| Naspo a getto pieno | **Errore critico**: sparge il liquido in fiamme | D1; critico: N |

3. Se il getto è troppo vicino, il liquido schizza e la pozza si allarga: errore (D4).
4. Controlla che non riparta, porta via il collega, chiude la porta tagliafuoco se ce n'è una da chiudere, ed esce.

Il corso ammette sui liquidi l'acqua frazionata o nebulizzata: nel gioco il naspo ha solo il getto pieno. Questo fuoco cresce più in fretta: diventa troppo esteso dopo circa tre minuti (N).

## 5. Quadro elettrico
**Dove parte:** da un quadro di zona, ovest o est, o da quello del montacarichi.

1. Allarme, soccorsi, decisione di intervenire.
2. **Toglie tensione dal quadro generale**, nel locale servizi. Il quadro che brucia non si tocca (N).
3. Sceglie il mezzo:

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| CO2 | Giusto: non conduce e non rovina il quadro | D1, D2 |
| Polvere | Va bene, ma può danneggiare il quadro | D1, D2 |
| Schiuma o naspo con la tensione | **Errore critico** | D1, D2; critico: A |
| Schiuma o naspo a tensione tolta | Errore: non sono adatti ai quadri | D1 |

4. Controlla che non riparta, porta via il collega ed esce.

Come per il cartone, non si torna indietro a chiudere una porta tagliafuoco lontana (N).

## A che distanza si spegne
Polvere, schiuma e naspo: da 3 a 6 metri. CO2: fino a 2 metri. Il corso indica 3–10 metri secondo il getto (D4) e circa 2 per la CO2 (D2); il limite di 6 è nostro. Più lontano il getto non arriva.

## Quando la prova è superata
Servono tutte queste condizioni (RF-8, RF-14):
- nessun errore critico;
- al massimo 2 errori non critici (N);
- allarme dato prima di spegnere o di uscire;
- tempo entro 15 minuti (N; erano 10, ma ora c'è anche il giro di controllo).

I punti e il livello sono solo per chi gioca e non cambiano l'esito. L'Appendice A chiedeva almeno 60 punti: non l'abbiamo seguita perché RF-8 lo vieta.

I 7 errori critici: schiuma o acqua su un impianto sotto tensione, getto pieno d'acqua sul solvente, nessuna via di fuga, fuoco troppo esteso affrontato, montacarichi, collega abbandonato, rientro prima del cessato allarme.

## Dove sta ogni argomento del corso

| Capitolo | Argomento | Dove si trova nella simulazione |
|---|---|---|
| 1 | Triangolo del fuoco e modi di spegnere | Scheda; scelta del mezzo |
| 1 | Classi di fuoco | Scheda; ogni incendio ne usa una (A, B, elettrico) |
| 1 | Gas, metalli, oli da cucina | Scheda |
| 1 | Inneschi, fasi dell'incendio | Scheda; ciabatta, solvente e crescita del fuoco |
| 1 | Fumo, monossido di carbonio, calore | Scheda; zona di fumo |
| 1 | Rischio e prevenzione | Scheda; giro di controllo |
| 1 | Gas leggeri e pesanti, potere calorifico | Schede |
| 1 | Altre formule, limiti di infiammabilità, conservazione dei gas, esplosioni, ustioni | Non sono nella simulazione: posto giusto, le lezioni del sito |
| 2 | Porte tagliafuoco, REI, compartimenti | Scheda; giro di controllo; chiusura della porta |
| 2 | Reazione al fuoco dei materiali | Scheda |
| 2 | Vie di esodo e uscite | Giro di controllo; evacuazione |
| 2 | Tipi di estintore ed etichetta | Scheda; scelta dell'estintore |
| 2 | Posizione degli estintori | Giro di controllo |
| 2 | Naspo | Scheda; incendio del cartone |
| 2 | Idranti | Scheda; prova in presenza |
| 2 | Sprinkler, rivelatori, evacuatori di fumo | Citati in una scheda; i dettagli stanno meglio nelle lezioni del sito |
| 2 | Allarme | Pulsante di allarme |
| 2 | Cartelli e luci di sicurezza | Scheda; cartelli nel magazzino |
| 3 | Piano di emergenza, visitatori e ditte esterne | Scheda |
| 3 | Gestore dell'emergenza | Scheda; avviso dopo il pulsante di allarme |
| 3 | Cosa fare quando si scopre un incendio | Seconda parte di ogni partita |
| 3 | Evacuazione | Terza parte di ogni partita |
| 3 | Chiamata ai soccorsi | Scelta delle informazioni |
| 3 | Vigili del Fuoco | Scelta finale |
| 4 | Regole d'uso dell'estintore | Uso dell'estintore; scheda |
| 4 | Due estintori insieme, vento | Scheda |
| 4 | Verifica finale | Controllo delle braci; scheda |
| 4 | Dispositivi di protezione, maschere e autorespiratori | Scheda |
| 4 | Stendimento della manichetta, ripartitore | Scheda; prova in presenza |
| 4 | Focolari di prova degli estintori | Non sono nella simulazione |
| Programma 8 h | Controlli e registro antincendio | Scheda |

Le voci fuori dalla simulazione sono formule o dettagli tecnici che nel magazzino non diventano un gesto. Non tutte sono già nelle lezioni del sito: vanno controllate una per una quando si aggiornano le lezioni.
