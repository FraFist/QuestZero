# Copioni degli incendi in magazzino

Come va ogni partita, dal giro di controllo ai Vigili del Fuoco. I testi e i numeri usati dal visore stanno in `unity/Assets/QuestZero/Scenari/`; se cambiano lì, va aggiornato anche questo file.

**Da dove viene ogni passo:** **D1–D4** = capitolo della dispensa (le slide dicono le stesse cose). **A** = Appendice A del documento di contesto. **V** = [dispensa dei Vigili del Fuoco per il corso di livello 3](https://www.vigilfuoco.it/sites/default/files/2023-07/Dispensa%20FOR3_3_4.pdf). **N** = scelta di gioco, non una regola. Le scelte e i motivi sono in [fondo](#scelte-fatte-e-perché).

Cosa si vede dopo ogni azione, giusta o sbagliata, è in [conseguenze.md](conseguenze.md). Come la scena riconosce ogni gesto, con distanze e tempi, è in [oggetti.md](oggetti.md#come-la-scena-riconosce-le-azioni).

## Si gioca solo con le azioni
Richiesta di Fra: niente quiz e niente messaggi di esito durante la partita.

- **Nessuna domanda.** Il visore capisce le decisioni da ciò che si fa: chi spruzza ha deciso di intervenire, chi esce ha deciso di evacuare. Prendere un estintore e poi rimetterlo giù non è un errore.
- **Nessun «giusto» o «sbagliato»**, nessun punto, spiegazione o prossimo passo. Un errore si vede dalle sue conseguenze nel magazzino.
- **Una sola eccezione:** al telefono si toccano le frasi da dire, perché è l'unico momento in cui il corso scrive che cosa dire (D3, «Schema di richiesta di soccorso (dati essenziali)»). I dati sono sei e vengono tutti da lì. L'operatore li chiede uno alla volta e si risponde con ciò che si è visto davvero. Non dice mai se una risposta è vera: si vede quando arrivano i soccorsi, e si legge solo alla fine.
- **Prima di cominciare** si legge una sola istruzione: chi si è e che si deve controllare il magazzino.
- **I risultati** stanno solo nella scheda finale: esito, passi fatti e mancati, errori con la spiegazione, tempo, punti e livello.
- **Le schede del corso** sono manifesti appesi nel magazzino: li legge chi si avvicina, non si apre nulla.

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

Cambiano anche: dove si trova il collega (5 posti), quale estintore è più vicino, quale uscita si riempie di fumo, se c'è una porta tagliafuoco da chiudere e quale, e i quattro pericoli del giro. Gli stessi pericoli escono in incendi diversi, quindi il giro non fa capire cosa brucerà. Un pericolo del giro non è mai il punto dell'incendio.

Alcuni oggetti possono essere solo pericoli del giro e non bruciano mai: il cumulo negli imballaggi, perché il naspo finirebbe accanto alle ciabatte in tensione, e la ciabatta della ricarica, perché è vicina alle batterie. Per lo stesso motivo non brucia il quadro della ricarica. Il cartone che può bruciare sta sempre lontano da ciabatte e quadri, più della portata del getto.

I punti sono in [mappa-inneschi.png](mappa-inneschi.png). Posti e combinazioni sono una scelta nostra (N).

![Punti in cui può partire l'incendio](mappa-inneschi.png)

## Prima parte: il giro di controllo
Uguale per tutti gli incendi. Chi gioca è l'addetto antincendio di turno, gira il magazzino e sistema con le mani quello che non va.

| Passo | Azione | Come la riconosce il visore | Se manca | Fonte |
|---|---|---|---|---|
| Ciabatta sovraccarica: una sola tra tutte | Stacca la spina | Spina lontana dalla presa | La ciabatta continua a fumare | D1 |
| Rifiuti sulla via di esodo | Li sposta di lato | Passaggio libero | Il passaggio resta ingombro | D1 |
| Porta tagliafuoco bloccata aperta | Toglie il cuneo sotto un'anta (PT1) o gli scatoloni sotto la serranda (PT2) | Cuneo lontano, o spazio libero sotto la serranda | La porta non si può chiudere | D2; cuneo e scatoloni: N |
| Estintore nascosto dalla merce | Sposta le scatole | Spazio libero davanti all'estintore | L'estintore resta coperto | D2 |

L'incendio parte 30 secondi dopo il quarto pericolo sistemato, mentre il turno continua, oppure dopo 2 minuti se ne manca qualcuno (N). Niente lo annuncia: lo si scopre dal fumo, dal rumore e dalle fiamme. Vale anche con la guida, che ne parla solo quando chi gioca l'ha visto. Con meno di due pericoli sistemati si prende un errore non grave, che si legge solo alla fine (N).

Le due porte tagliafuoco stanno aperte perché ci passano i carrelli, ma sono a chiusura automatica, come dice il corso (D2): due ante tenute da elettromagneti (PT1) e una serranda sospesa sopra il vano (PT2). Cuneo e scatoloni sono un pericolo perché impediscono di chiuderle. Toglierli non le chiude: le rende di nuovo libere.

Allarme, telefono, quadri e uscite toccati durante il giro non fanno partire nulla e dopo funzionano come sempre.

I quattro pericoli cambiano posto a ogni partita e non sono mai nel punto in cui poi scoppia l'incendio.

## Passi comuni
Non tutti gli incendi hanno tutti i passi: nella scaffalatura non si spegne nulla e in alcune partite non c'è una porta da chiudere. Quelli che mancano sono scritti in ogni incendio.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbaglia o lo salta | Fonte |
|---|---|---|---|---|
| Allarme | Preme il pulsante rosso più vicino, prima di tutto | Vetrino premuto | Nessuna sirena, gli altri non sanno nulla. Se comincia a spruzzare o esce senza averlo dato è un errore e la prova **non è superata** | D3; non superata: N (per A è grave, non critico) |
| Soccorsi | Prende il telefono, compone 115 o 112, risponde alle sei domande dell'operatore | Numero composto, risposte toccate, tasto rosso | Se riaggancia, o esce, prima di aver detto tutto, o dà un dato non vero, i soccorsi arrivano tardi e nel posto sbagliato: un errore. Se esce senza aver chiamato: errore, e fuori non c'è nessuno | D3 (il corso cita solo il 115); 112: N |
| Intervenire o uscire | Usa un mezzo sul fuoco, oppure va verso l'uscita | Getto cominciato, oppure uscita raggiunta | Getto cominciato su un fuoco ormai troppo esteso: non ha effetto ed è un errore | D3 |
| Prendere e preparare il mezzo | Lo stacca dal supporto e toglie la spina, oppure apre la valvola e srotola il tubo | Mezzo in mano; spina tolta o valvola aperta | Senza prepararlo non esce nulla. Non è un errore | D4 |
| Spegnere | Tiene l'uscita alle spalle e mira alla base | Mezzo usato, punto colpito, distanza, fiamme sul percorso verso l'uscita | Getto sulle fiamme o sul fumo: il fuoco non cala, errore. Fiamme tra sé e l'uscita libera più vicina per 2 secondi mentre spruzza: **errore critico**. Getto addosso a una persona: errore (N) | D3, D4; critico: A; 2 secondi: N |
| Verifica | Resta a guardare il punto spento | 3 secondi lì vicino (A) | Se va via subito, il fuoco si riaccende alle sue spalle: errore | D4 |
| Collega | Lo raggiunge, gli tocca una spalla e lo accompagna fuori | Mano sulla spalla, poi arrivo in salvo insieme | Resta dentro e chiede aiuto da dietro il vetro: **errore critico** | D3 («Prestare assistenza a chi è in difficoltà»); accompagnarlo, gesto e critico: N |
| Porta tagliafuoco, se ce n'è una tra il fuoco e la via d'uscita | Quando sono passati tutti e due, spinge le due ante (PT1) o preme il pulsante della serranda (PT2), senza aspettare che si chiuda da sola | Porta chiusa del tutto con tutti e due già passati | Il fumo riempie la zona accanto prima che scatti la chiusura automatica: errore | D2, D3; chiusura automatica solo dopo l'uscita: N |
| Uscita | Cammina fino a un'uscita libera, basso sotto il fumo | Arrivo all'aperto | Montacarichi: resta bloccato nel fumo per qualche secondo, **errore critico**. Uscita piena di fumo: errore | D4 + N per camminare basso; critico: A |
| Punto di raccolta | Segna sul tabellone i nomi dei colleghi presenti; il suo è già segnato | Tutti i colleghi presenti segnati | Segna chi non c'è, o non fa l'appello: errore. Rientrare: **errore critico** | D3, V (appello); critico: A; tabellone: N |
| Vigili del Fuoco | Stacca la planimetria e la dà al caposquadra | Planimetria nella mano del caposquadra | I Vigili del Fuoco non sanno da dove entrare: errore | D3 («mettere a disposizione la conoscenza dei luoghi»); planimetria: V; consegna: N |

Se fuori non si fa nulla per 3 minuti, la partita si chiude da sola con i due errori dell'appello e dei Vigili del Fuoco (N).

**Che cosa si dice al telefono.** Le voci della dispensa, una domanda ciascuna: indirizzo e numero di telefono; tipo di emergenza; persone coinvolte; reparto coinvolto; stadio dell'evento; materiali coinvolti. Dopo qualche squillo l'operatore risponde e chiede. Le risposte (3 o 4) stanno nella regia, con la condizione che le rende vere in quel momento (N):

- **vera**: l'operatore passa alla domanda dopo;
- **vaga** («Dal magazzino, venite subito!»): non è uno sbaglio, l'operatore insiste. Se non si sa rispondere si può andare a guardare: la linea resta aperta;
- **non vera**: l'operatore si fida e va avanti. Vale `chiamata-incompleta`, una volta sola, e i soccorsi arrivano tardi e nel posto sbagliato.

Il fuoco a metà fra piccolo e grande (intensità da 0,35 a 0,65) accetta tutte e due le risposte. Se il collega è già stato raggiunto la risposta vera è «Un collega è con me, stiamo uscendo». Al sito un dato falso arriva solo come `error.committed`, senza `choice.made`.

L'indirizzo è inventato. Dopo 12 secondi di silenzio l'operatore ripete la domanda. Il corso cita anche le indicazioni sul percorso, ma solo per i luoghi difficili da trovare: qui non servono.

Prima l'allarme e poi i soccorsi è l'ordine del corso, ma chiamare il 115 prima dell'allarme non è un errore (N). Dare l'allarme, o togliere la tensione, quando il getto è già cominciato invece è un errore (A). Gli altri passi si possono fare in ordine diverso, se non è pericoloso.

**Che cosa non si valuta**, perché il visore non lo riconosce con certezza o il corso non dà un gesto preciso (N): muoversi a ventaglio, partire dalle fiamme più vicine, stare bassi, non trasmettere il panico. Restano nelle schede appese e nelle lezioni del sito.

**Quando il fuoco diventa troppo esteso** estintori e naspo non lo spengono più e l'obiettivo diventa uscire: una voce dagli altoparlanti invita a lasciare l'edificio e si accendono le frecce verdi. Per il corso un estintore può comunque rallentare un incendio più grave in attesa di mezzi più potenti (D4): nel gioco conta mettersi in salvo (D3). Non è un fallimento: chi evacua bene supera la prova (D3, A). Se il fuoco diventa troppo esteso durante la partita, cominciare un nuovo getto è un errore non critico (N); dal primo getto si hanno 15 secondi per smettere: usare ancora un estintore o il naspo dopo quei 15 secondi, anche a raffiche brevi, è un **errore critico** (A). Nella scaffalatura, già tutta in fiamme dall'inizio, l'errore critico scatta subito (N: l'Appendice A dice 15 secondi).

## 1. Ciabatta sovraccarica
**Dove parte:** sotto uno dei sei banchi con una ciabatta: tre negli imballaggi, banco operativo, banco etichette o ricevimento. **Cosa brucia:** cartone, vicino a una ciabatta sotto tensione.

1. Esce fumo dal banco: uno scatolone ha preso fuoco. Il collega è disorientato.
2. Allarme e chiamata ai soccorsi.
3. Il fuoco è piccolo: si può intervenire.
4. **Toglie tensione** dal quadro generale o dal quadro di zona (D3; farlo prima di spegnere: A).
5. Prende un mezzo e lo usa:

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Polvere | Giusto: spegne il cartone e si può usare sugli impianti elettrici. La nuvola toglie visibilità per qualche secondo | D1, D2; nuvola: V |
| Schiuma, a tensione tolta | Funziona, ma dà meno punti | A |
| Naspo, a tensione tolta | Funziona, ma dà meno punti | D1; punti: N |
| CO2 | Errore: le fiamme calano, le braci restano e il fuoco riparte. L'Appendice A la accettava con 5 punti: abbiamo seguito la dispensa | D2 |
| Schiuma o naspo **con la tensione** | **Errore critico**: rischio di scossa | D1, D2; critico: A |

6. Controlla le braci. Porta in salvo il collega, chiude la porta tagliafuoco se ce n'è una da chiudere, ed esce.

Gli altri passi (allarme, soccorsi, prendere e preparare il mezzo, verifica, collega, uscita, appello, Vigili del Fuoco) sono quelli comuni.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbagliata |
|---|---|---|---|
| Togliere tensione | Abbassa la leva del quadro generale o di zona | Leva abbassata | La ciabatta fa ancora scintille; spruzzare così è un errore |
| Usare il mezzo giusto | Spruzza la polvere | Tipo di estintore in mano quando parte il getto | CO2: restano le braci e il fuoco riparte. Schiuma o acqua con la tensione: arco e scintille, errore critico |
| Mirare | Punta alla base dello scatolone | Punto colpito dal getto | Le fiamme non calano |
| Chiudere la porta tagliafuoco (non in tutte le varianti) | Spinge le ante o preme il pulsante della serranda dopo essere passati | Porta chiusa del tutto | Il fumo passa nella zona accanto |

**Se perde tempo:** dopo circa un minuto e mezzo il fuoco passa agli scatoloni vicini, dopo circa quattro minuti è troppo esteso (N, più lento dell'Appendice A per lasciare il tempo di leggere). Usare la polvere senza aver tolto tensione è un errore, non critico: il corso la ammette.

## 2. Cartone vicino a un'uscita
**Dove parte:** da un cumulo di cartone e rifiuti accanto a un'uscita: U2, U3 o U4. **Cosa brucia:** solo cartone, nessun impianto elettrico vicino.

1. Il cumulo brucia e il fumo riempie l'uscita accanto.
2. Allarme e soccorsi. Il fuoco è piccolo: si può intervenire. Non c'è tensione da togliere.
3. **Prova con il naspo:** apre la valvola, srotola il tubo, apre la lancia e mira alla base (D2 per i componenti; gesti: V; mira: D4).

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Naspo | Il migliore: l'acqua raffredda anche le braci | D1 |
| Polvere | Va bene | D1 |
| Schiuma | Va bene, è meno efficace | D1 |
| CO2 | Errore: il fuoco riparte dalle braci | D2 |

4. Controlla le braci, raggiunge il collega ed **esce da un'altra parte**. Entrare nell'uscita piena di fumo conta come errore (N).

Gli altri passi (allarme, soccorsi, prendere il mezzo, verifica, collega, appello, Vigili del Fuoco) sono quelli comuni. Togliere tensione e chiudere la porta tagliafuoco qui non ci sono.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbagliata |
|---|---|---|---|
| Preparare il naspo | Apre la valvola, srotola il tubo, apre la lancia | Valvola aperta e tubo srotolato | Non esce acqua |
| Usare il mezzo giusto | Spruzza con il naspo, la polvere o la schiuma | Mezzo in mano quando parte il getto | CO2: restano le braci e il fuoco riparte |
| Mirare | Punta alla base del cumulo | Punto colpito dal getto | Le fiamme non calano |
| Scegliere l'uscita | Va verso un'uscita senza fumo | Ingresso nella zona dell'uscita invasa | La vista si riduce e si sente tossire: errore |

Qui il passo «chiudere la porta tagliafuoco» non c'è: le porte sono lontane e chiuderle obbligherebbe a tornare indietro invece di uscire (N). Il naspo non è l'idrante della scheda dell'ente: l'idrante ha una manichetta da stendere e si prova in presenza.

## 3. Scaffalatura già in fiamme
**Dove parte:** uno qualsiasi dei sei scaffali, già in fiamme fino in alto. Il fumo scende e blocca un'uscita.

1. Allarme e soccorsi.
2. **Lascia stare gli estintori ed esce**: è la cosa giusta e dà il punteggio pieno (D2: l'estintore serve solo ai principi d'incendio; D3).
3. Raggiunge il collega, gli tocca una spalla e lo porta via camminando basso.
4. Se il collega è negli imballaggi o nella ricarica, si chiudono la porta tagliafuoco alle spalle ed escono da lì. Altrimenti escono dal magazzino dalla parte opposta al fuoco.

Gli altri passi (allarme, soccorsi, collega, appello, Vigili del Fuoco) sono quelli comuni. Togliere tensione, prendere e preparare il mezzo, spegnere e verificare qui non ci sono.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbagliata |
|---|---|---|---|
| Non affrontare il fuoco | Va via senza spruzzare | Nessun getto | Il getto sparisce tra le fiamme, il fumo scende: **errore critico** subito (critico: A; subito: N) |
| Uscire subito | Raggiunge un'uscita libera con il collega | Arrivo all'aperto | L'uscita vicina al fuoco è piena di fumo: entrarci è un errore |
| Chiudere la porta tagliafuoco (non in tutte le varianti) | Spinge le ante o preme il pulsante della serranda quando sono passati tutti e due | Porta chiusa del tutto | Il fumo li segue nella zona accanto |

Prendere un estintore senza usarlo non è un errore.

## 4. Solvente versato
**Dove parte:** una tanica perde in uno dei tre punti di sosta delle merci e la pozza prende fuoco. **Cosa brucia:** un liquido infiammabile, classe B.

1. Allarme e soccorsi. La pozza è piccola: si può intervenire. Non c'è tensione da togliere.
2. Prende un mezzo, lo usa e resta ad almeno 3 metri (D4; con la CO2 deve avvicinarsi, perché arriva a circa 2 metri, D2).

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| Schiuma | La migliore: copre il liquido e gli toglie l'aria | D1 |
| Polvere | Va bene | D1 |
| CO2 | Si può usare, ma è meno efficace | D1 |
| Naspo a getto pieno | **Errore critico**: sparge il liquido in fiamme | D1; critico: N |

3. Se il getto è troppo vicino, il liquido schizza e la pozza si allarga: errore (D4).
4. Controlla che non riparta, porta via il collega, chiude la porta tagliafuoco se ce n'è una da chiudere, ed esce.

Gli altri passi (allarme, soccorsi, prendere e preparare il mezzo, verifica, collega, uscita, appello, Vigili del Fuoco) sono quelli comuni. Togliere tensione qui non c'è.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbagliata |
|---|---|---|---|
| Usare il mezzo giusto | Spruzza schiuma, polvere o CO2 | Mezzo in mano quando parte il getto | Naspo: la pozza in fiamme si allarga, **errore critico** |
| Tenere la distanza | Resta ad almeno 3 metri; con la CO2 si avvicina | Distanza dal fuoco durante il getto | Gocce accese schizzano intorno: errore |
| Mirare | Punta alla base delle fiamme | Punto colpito dal getto | Le fiamme non calano |
| Chiudere la porta tagliafuoco (non in tutte le varianti) | Spinge le ante o preme il pulsante della serranda dopo essere passati | Porta chiusa del tutto | Il fumo passa nella zona accanto |

Il corso ammette sui liquidi l'acqua frazionata o nebulizzata: nel gioco il naspo ha solo il getto pieno. Questo fuoco cresce più in fretta: diventa troppo esteso dopo circa tre minuti (N).

## 5. Quadro elettrico
**Dove parte:** da un quadro di zona, ovest o est, o da quello del montacarichi.

1. Allarme e soccorsi. Brucia solo il quadro: si può intervenire.
2. **Toglie tensione dal quadro generale**, nel locale servizi. Il quadro che brucia non si tocca (N).
3. Prende un mezzo e lo usa:

| Mezzo | Cosa succede | Fonte |
|---|---|---|
| CO2 | Giusto: non conduce e non rovina il quadro | D1, D2 |
| Polvere | Va bene, ma può danneggiare il quadro | D1, D2 |
| Schiuma o naspo con la tensione | **Errore critico** | D1, D2; critico: A |
| Schiuma o naspo a tensione tolta | Errore: non sono adatti ai quadri | D1 |

4. Controlla che non riparta, porta via il collega ed esce.

Gli altri passi (allarme, soccorsi, prendere e preparare il mezzo, verifica, collega, uscita, appello, Vigili del Fuoco) sono quelli comuni. Chiudere la porta tagliafuoco qui non c'è.

| Passo | Azione | Come la riconosce il visore | Conseguenza se sbagliata |
|---|---|---|---|
| Togliere tensione | Abbassa la leva del quadro generale | Leva abbassata | Il quadro fa ancora scintille; spruzzare così è un errore |
| Usare il mezzo giusto | Spruzza CO2 o polvere | Mezzo in mano quando parte il getto | Schiuma o acqua con la tensione: arco e scintille, **errore critico**. A tensione tolta: il liquido cola e il quadro brucia ancora, errore |
| Mirare | Punta alla base; con la CO2 arriva a circa 2 metri | Punto colpito e distanza | Le fiamme non calano, o il getto non arriva |

Come per il cartone, non si torna indietro a chiudere una porta tagliafuoco lontana (N).

## A che distanza si spegne
Polvere, schiuma e naspo: da 3 a 6 metri. CO2: fino a 2 metri. Il corso indica 3–10 metri secondo il getto (D4) e circa 2 per la CO2 (D2); il limite di 6 è nostro. Più lontano il getto non arriva.

## Quali estintori ci sono
In ogni postazione ci sono al massimo due estintori, come in un magazzino vero: la polvere c'è ovunque, la CO2 è vicino ai quadri elettrici, la schiuma vicino alle taniche. Le postazioni sono dieci, otto al piano terra e due al soppalco. L'elenco è in [oggetti.md](oggetti.md#gli-estintori).

Per ogni incendio il mezzo migliore è in una postazione non coperta e lontana dalle fiamme. Quella più vicina in assoluto può non averlo, ma ha sempre almeno un estintore adatto: chi legge l'etichetta può scegliere bene. Il controllo in pianta lo prova per tutte le varianti in cui si spegne.

## Scelte fatte e perché
Nessun punto resta in attesa di un docente: qui c'è ogni decisione con il suo motivo. I contenuti vengono dalla dispensa e da fonti pubbliche, ma nessun docente li ha rivisti. Dove è scritto **scelta di gioco** non c'è una regola dietro: serve a far funzionare la partita e non va insegnata come norma.

| Punto | Scelta | Motivo |
|---|---|---|
| Polvere al chiuso | Resta, con una nuvola che toglie visibilità per qualche secondo | La dispensa la indica per cartone, liquidi e impianti elettrici (D1, D2). I Vigili del Fuoco al chiuso la sconsigliano perché riduce all'improvviso la visibilità (V, p. 84): lo si vede nella scena e si legge nella scheda finale. Non è un errore |
| Quali estintori e dove | Al massimo due tipi per postazione | Tipi adatti vicino ai rischi speciali e percorso di circa 15 m (D2). I posti esatti sono una scelta di gioco: in un magazzino vero li decide il datore di lavoro con la valutazione dei rischi |
| Distanza del getto | 3–6 m; CO2 fino a 2 m | 3–10 m e circa 2 m per la CO2 (D4, D2); con il naspo ci si ferma a 5–6 m (V, p. 105). Il limite di 6 m è una scelta di gioco |
| Gesti del naspo | Valvola, tubo, avvicinarsi, lancia | È la sequenza dei Vigili del Fuoco (V) |
| 112 oltre al 115 | Vanno bene tutti e due | La dispensa cita il 115; il 112 è il numero unico europeo di emergenza |
| Allarme non dato: prova non superata | Resta | Per la dispensa è la prima azione (D3). Il peso sull'esito è una scelta di gioco |
| Soccorsi chiamati prima dell'allarme | Non è un errore | Scelta di gioco: conta che siano fatte tutte e due le cose |
| Collega abbandonato: errore critico | Resta | Assistere chi è in difficoltà (D3). Accompagnare fino al punto di raccolta è scritto per chi ha esigenze specifiche (V, p. 101): qui lo estendiamo al collega disorientato, per scelta di gioco. Il gesto della mano sulla spalla è una scelta di gioco |
| Appello sul tabellone | Resta | Gli addetti verificano con l'appello che tutti siano arrivati (V, p. 101). Il tabellone è una scelta di gioco |
| Planimetria ai Vigili del Fuoco | Resta | Mettere a disposizione la conoscenza dei luoghi (D3); il piano di emergenza comprende le planimetrie (V, p. 100). Consegnarla a mano è una scelta di gioco |
| Rientro: errore critico | Resta | Non rientrare finché non tornano le condizioni di normalità (D3) |
| Montacarichi: errore critico | Resta | Non impiegare ascensori o altri mezzi meccanici (D4, V) |
| Acqua a getto pieno sul solvente: errore critico | Resta | Il getto non deve proiettare fuori il liquido che brucia (V); la dispensa ammette solo acqua frazionata (D1). Il peso è una scelta di gioco |
| Fuoco troppo esteso | Nuovo getto: errore; dopo 15 secondi, o subito nella scaffalatura, critico | L'estintore serve sui principi d'incendio (D2) e, se non si controlla il fuoco, si esce (D3). I secondi sono una scelta di gioco |
| Fiamme verso l'uscita per 2 secondi | Errore critico | Si spegne solo con la garanzia di una via di fuga (D3). I 2 secondi sono una scelta di gioco, per non punire un passaggio veloce |
| Quadro che brucia | Si toglie corrente solo dal quadro generale | Intercettare l'energia elettrica (D3). Non avvicinare le mani al quadro in fiamme è una scelta di gioco prudente |
| Porte tagliafuoco | Si chiudono a mano; l'automatismo arriva tardi. Se la porta è lontana il passo non c'è | Chiudere le porte (D3) e quelle tra i compartimenti (V). Il ritardo e i casi senza porta sono una scelta di gioco |
| Uscita piena di fumo: errore | Resta | Scelta di gioco, coerente con l'uso di vie di esodo sicure (D2) |
| Stare bassi nel fumo | Si consiglia, non si valuta | La dispensa lo dice per chi si avvicina al fuoco (D4). Il visore non lo riconosce con certezza |
| Ventaglio, fiamme più vicine, non trasmettere il panico | Si insegnano nelle schede, non si valutano | Il visore non li riconosce con certezza |
| Pericoli del giro | Cuneo, scatoloni, almeno due su quattro | Le porte devono potersi chiudere e gli estintori essere raggiungibili (D2). Oggetti e soglia sono una scelta di gioco |
| Crescita del fuoco | Circa 90 secondi e 4 minuti; 3 minuti il solvente | Scelta di gioco. Un fuoco vero può essere molto più veloce: non sono tempi da ricordare |
| Tempi della partita | Giro di 2 minuti, 15 minuti in tutto, chiusura dopo 3 minuti fermi fuori | Scelta di gioco |
| Prova superata | Al massimo 2 errori non critici, nessun critico | Scelta di gioco. Non vale come esame né sostituisce la prova pratica |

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
| 1 | Triangolo del fuoco e modi di spegnere | Scheda; mezzo usato sul fuoco |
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
| 2 | Tipi di estintore ed etichetta | Scheda; estintore preso e usato |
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
| 3 | Chiamata ai soccorsi | Telefonata con le sei informazioni del corso |
| 3 | Vigili del Fuoco | Planimetria consegnata al caposquadra |
| 3 | Non trasmettere il panico | Non si valuta: scheda e lezioni del sito |
| 4 | Regole d'uso dell'estintore | Uso dell'estintore; scheda |
| 4 | Due estintori insieme, vento | Scheda |
| 4 | Verifica finale | Controllo delle braci; scheda |
| 4 | Dispositivi di protezione, maschere e autorespiratori | Scheda |
| 4 | Stendimento della manichetta, ripartitore | Scheda; prova in presenza |
| 4 | Focolari di prova degli estintori | Non sono nella simulazione |
| Programma 8 h | Controlli e registro antincendio | Scheda |

Le voci fuori dalla simulazione sono formule o dettagli tecnici che nel magazzino non diventano un gesto. Non tutte sono già nelle lezioni del sito: vanno controllate una per una quando si aggiornano le lezioni.
