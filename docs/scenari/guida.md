# Modalità guidata

La stessa simulazione, con un istruttore che la spiega **una fase alla volta**. È per chi non ha mai seguito un corso: insegna la procedura, non i comandi. Dinamica scelta da Francesco il 30/12/2026 al posto dei cartelli passo per passo; **senza voce**, senza pratica iniziale. I testi stanno in `unity/Assets/QuestZero/Scenari/incendio-magazzino.guida.json`; seguono la dispensa del corso, ma nessun docente li ha rivisti. Tempi, distanze fuori dalla dispensa, tabellone e planimetria sono scelte di gioco: i cartelli non le presentano come regole.

La partita normale non cambia in nulla: niente schede, niente cartelli, niente gesti fermati. Il catalogo è lo stesso, quindi non serve una versione nuova dello scenario.

## Come procede
| Fase | Passi | Nella scaffalatura |
|---|---|---|
| Giro di controllo | i quattro pericoli | uguale |
| Allarme e soccorsi | allarme, telefonata | uguale |
| Spegnere o uscire | corrente, mezzo, spegnimento, controllo | non c'è: si passa subito all'uscita |
| Uscire con il collega | collega, porta tagliafuoco, uscita | uguale |
| Punto di raccolta | appello, planimetria | uguale |

1. **Prima**: il gioco si ferma (`Guida.Scheda`). Una scheda dice che cosa succede, che cosa fare e perché. Il fuoco e il tempo del motore aspettano, chi gioca non cammina. «Inizia» la chiude.
2. **Durante**: si gioca da soli, in qualsiasi ordine. Resta in vista solo il promemoria (`Guida.Promemoria`): fase, passi fatti e da fare, detti per l'incendio in corso (`promemoria`: «Prendi l'estintore a polvere», «Togli la corrente dal quadro»). Nessun cartello, nessuna freccia.
3. **Dopo**: finito l'ultimo passo, dopo `pausa` secondi una scheda dice com'è andata: passi fatti senza aiuti, con un suggerimento, seguendo le frecce o dalla guida; gli sbagli da ricordare; una frase da portarsi via. Se supera 11 righe continua in una seconda scheda. Poi la fase successiva. Il commento dell'ultima fase è nella scheda finale.
4. **Scheda finale**: passi e aiuti. Niente «superato», punti o livello. Pulsanti «Prova da solo» (in evidenza) e «Ripeti con la guida».

Ogni partita, guidata o no, è un tentativo a sé nella stessa sessione. «Prova da solo» non chiede un codice nuovo; vale la regola che il punto dell'incendio non si ripete.

## L'incendio si scopre da soli
Finito il giro la guida commenta e lascia andare: «Fai ancora un giro del magazzino». Dopo 30 secondi scoppia l'incendio, ma **la guida non dice nulla** e quella riga resta uguale (`Guida.Cerca`). La fase 2 comincia solo quando chi gioca lo ha visto (`Guida.Scoperto`): lo riferisce la scena quando guarda per un momento le fiamme o il fumo che sale, senza niente in mezzo ed entro 25 metri, quando arriva a 4 metri o quando entra nel fumo. Vale anche se dà subito l'allarme o telefona.

Se non lo trova, l'aiuto cresce con gli stessi tempi (`scoperta`): prima «Senti odore di fumo: cerca da dove viene», senza zona; poi la zona e le frecce. Un ultimo tocco del pulsante apre la fase 2 senza completare nessun passo: non si resta mai bloccati.

## L'aiuto
Arriva da solo se per un po' non si va avanti (`tempi`, in secondi), oppure subito con il pulsante sul polso (tasto F sul PC). Riparte da zero a ogni passo. Il conto si ferma mentre si va verso l'oggetto, si spruzza, si è al telefono o la nuvola di polvere copre la vista.

| Quando | Pulsante | Che cosa si vede |
|---|---|---|
| Subito | «Aiuto» | Solo il promemoria |
| `suggerimento` | «Mostrami dove» | Un cartello: che cosa fare, perché, dove (`luoghi`) |
| `strada` | «Fallo per me» | In più frecce a terra, contorno dell'oggetto, cerchio dove mettersi, due mani che ripetono il gesto; `semplice` al posto di `perche` |

I testi non nominano mai frecce e cerchio, che possono mancare se la strada passa dal fuoco: dicono che cosa fare, e la riga «Dove» dice sempre la zona. Per il pulsante di allarme e per l'uscita la zona è quella del più vicino e la scrive la scena (`luoghi`, AL1–AL7 e U1–U7).

«Fallo per me» non parte mai da solo. Completa il passo intero e resta segnato come aiuto. Telefono: dice le frasi mancanti e chiude. Fuoco: si spegne. Collega: comincia a seguire. Uscita: dissolvenza e si riparte fuori, collega compreso.

I segni della guida sono **piatti e azzurri**, con un lampeggio lento, e non somigliano a nulla del magazzino: le frecce verdi a terra e i cartelli d'uscita sono dell'edificio e si comportano come nella partita normale. Il lampeggio deve restare sotto i 3 al secondo (RNF-17): uno al secondo, senza spegnersi del tutto.

| `evidenzia` | Oggetto |
|---|---|
| `multipresa`, `rifiuti`, `portaBloccata`, `estintoreCoperto`, `quadro`, `porta`, `collega` | Quello indicato in `punti` della variante |
| `quadro-generale` | QG |
| `mezzo` | L'estintore del tipo `mezzo` nella postazione `punti.estintori`, o il naspo in `punti.naspo`: è la più vicina che ce l'ha |
| `spina`, `valvola` | Del mezzo che si ha in mano, o del naspo scelto |
| `innesco` | Il punto che brucia, mentre lo si cerca: solo frecce, niente contorno |
| `base-fuoco` | Base dell'incendio, più un cerchio a terra dove mettersi: dentro `portata` del mezzo in mano, con l'uscita libera alle spalle. Con il solvente mai a meno di 3 metri, salvo la CO2 |
| `uscita` | L'uscita libera più vicina, come `FrecceEsodo` |
| `pulsante-allarme`, `telefono`, `punto-spento`, `tabellone`, `planimetria`, `caposquadra` | Il più vicino, se ce n'è più di uno |

Se si prende un mezzo diverso ma adatto, la guida lo accetta: cartello della sicura o della valvola secondo ciò che si ha in mano, non secondo l'incendio.

### Dal collega all'uscita
`assistere-collega` si completa solo quando il collega è in salvo, spesso all'uscita. Quindi `Motore.Prossimo` da solo non basta. Da quando il collega segue chi gioca:
1. se `chiudere-porte` manca ancora e tutti e due sono passati, cartello `chiudi-porta`;
2. altrimenti `accompagna`, con le frecce che passano da quella porta se c'è;
3. `esci` compare solo se il collega risulta già in salvo e si è ancora dentro.

I `casi` cambiano solo i campi che scrivono, gli altri restano quelli del cartello. Vince il primo caso valido.

## Il fuoco aspetta
- Nella guidata il fuoco non cresce: resta all'intensità iniziale finché non lo si colpisce. Con la CO2 sul cartone riparte dalle braci, ma non supera quella iniziale. Non diventa mai troppo esteso.
- La scaffalatura fa eccezione: è già tutta in fiamme e resta così.
- Il giro finisce con tutti e quattro i pericoli sistemati: non valgono i 120 secondi. Chi non ne trova uno ha sempre il pulsante di aiuto.
- Non valgono la chiusura dopo 180 secondi fermi fuori e il limite dei 15 minuti. L'interruzione con il pulsante menu resta sempre (RNF-16).
- Un estintore scarico si riempie da solo.

## Quando si sbaglia
Nella guidata non parte nessun errore: ogni sbaglio è un aiuto ricevuto. Il cartello di `fermati` o `spiegati` prende il posto di quello del passo per `spiegazione` secondi, poi torna quello del passo.

**Fermati: il gesto non ha effetto.**

| Chiave | Cosa succede |
|---|---|
| `estinguente-conduttivo-su-tensione`, `acqua-su-liquido-infiammabile` | Il getto non parte |
| `fuoco-generalizzato-affrontato` | Nella scaffalatura il getto non parte |
| `via-di-fuga-non-garantita` | Il getto si ferma quando la regola dei 2 secondi scatterebbe |
| `montacarichi-usato` | Il pulsante non risponde |
| `rientro-prima-cessato-allarme` | La porta d'uscita resta chiusa |
| `collega-abbandonato`, `uscita-anticipata` | La porta avvisa una volta. Dopo 3 secondi si apre lo stesso. `uscita-anticipata` non è un errore del catalogo |

### Non si resta mai bloccati
Chi esce anche se manca qualcosa passa oltre: la guida finisce i passi che da fuori non si possono più fare, li segna «fatti dalla guida» e la scena porta fuori il collega. Se il fuoco non è spento il percorso diventa quello dell'evacuazione, come nella partita normale: spegnere non risulta fatto, e il commento dice che uscire va bene. L'avviso vale 30 secondi: chi intanto fa altro viene avvisato di nuovo.

**Spiegati: succede e si vede la conseguenza**, come nella partita normale. Con `chiamata-incompleta` però la linea non cade: si continua la stessa telefonata. Se un dato non è vero non viene preso, la guida lo spiega e l'operatore lo richiede.

**Non possibili** (`nonPossibili`): con queste regole non capitano, quindi non hanno un cartello.

## Contratto e database
Gli eventi della partita guidata sono nella versione 0.12 di `docs/eventi-xapi.md`, approvata da Francesco il 29/12/2026: è quella la fonte di verità.

Per il database (da fare):
- `sessions.guided` (`not null default false`), scelto dal formatore; `attempts.guided` e `attempts.helps_total`, copiati dagli eventi come `critical_errors`;
- `events.type` ammette `help.given`;
- `attempts_outcome_only_when_completed`: esito presente se e solo se il tentativo è completato **e non guidato**;
- `attempt_overview` espone le due colonne in fondo. Ciò che conta prove, superamenti, errori frequenti, report, CSV, PDF e traguardi considera solo i tentativi non guidati.

Prima vanno online database e server, poi il sito, infine l'app del visore. Ogni passo online richiede un ok di Francesco.

## Requisiti da aggiungere
In `docs/requisiti.md` nel ramo del sito, che ha la versione più recente.

| ID | Area | Requisito | Origine | Componente |
|---|---|---|---|---|
| RF-48 | Scenario | Offrire una modalità guidata dello stesso scenario: a ogni fase il gioco si ferma e dice che cosa succede, che cosa fare e perché; poi si gioca da soli e l'aiuto (suggerimento, frecce, passo fatto dalla guida) arriva se si tarda o lo si chiede; a fine fase un commento. Il fuoco non cresce, i gesti molto pericolosi vengono fermati e spiegati, e non si resta mai bloccati. Senza voce, quiz, punti o esito. A fine partita il partecipante può provare da solo con lo stesso codice. | RU-1, RU-9 | VR |
| RF-49 | Scenario | Consentire al formatore, quando crea la sessione, di scegliere se si comincia con la guida o da soli; per chi non ha mai fatto una prova la guida è già scelta. | RU-5 | BE, DB |
| RF-50 | Tracciamento | Registrare i tentativi guidati con gli aiuti ricevuti e mostrarli a formatore e partecipante, senza esito e fuori da percentuali di superamento, errori più frequenti, report, traguardi. Al sistema esterno arrivano come completati, mai come superati. | RU-5, RU-8 | VR, BE, DB |

| ID | Prova | Metodo | Requisiti | Criterio di superamento |
|---|---|---|---|---|
| P-25 | Modalità guidata nel visore | Test, dimostrazione | RF-48, RNF-16, RNF-17 | Ogni fase si apre e si chiude con la sua scheda; senza aiuti non compare nessun cartello; restando fermi arrivano suggerimento e frecce; con il solo pulsante di aiuto si arriva in fondo; chi vuole uscire prima viene avvisato e poi esce; schiuma con la corrente e montacarichi vengono fermati; «Prova da solo» parte senza un codice nuovo; nella partita normale non compare nessun cartello. |
| P-26 | Guida nei risultati | Test, dimostrazione | RF-49, RF-50, RF-8 | La guida è già scelta per chi non ha mai giocato; un tentativo guidato si vede dal vivo con gli aiuti, non ha esito e non cambia percentuali, errori frequenti e traguardi; una prova superata da soli sì; all'LRS non arriva nessun `passed` o `failed`. |

## Nel sito
- **Nuova sessione VR**, passo «3 · Come gioca»: carte **Con la guida** e **Da solo**. Già scelta la guida per chi non ha tentativi, «Da solo» per gli altri e per un ospite. Una scelta fatta a mano non cambia da sola.
- **Dal vivo**: etichetta «Con la guida», passo in corso, aiuti ricevuti. Niente errori e punti.
- **Scheda dello studente e sessione** (formatore): «Con la guida, completata» e i passi in cui è servito aiuto.
- **Classe** (studente): «Hai completato la guida. Ora prova da solo», con i passi da ripassare. La simulazione risulta da fare finché non c'è una prova da solo.
- Nomi degli aiuti: «Spiegazione più semplice», «Gesto mostrato», «Passo fatto dalla guida», «Sbaglio spiegato», «Gesto pericoloso fermato».

## Controllo
`python docs/scenari/valida_guida.py unity/Assets/QuestZero/Scenari` controlla che le fasi contengano tutti i passi, che ogni passo abbia i suoi cartelli, che ogni punto da raggiungere abbia un nome in `luoghi`, che i testi siano corti, senza esito e senza frecce, che il mezzo nominato sia il migliore della regia e si trovi davvero nella postazione vicina di ogni variante, e che ogni errore sia fermato, spiegato o dichiarato non possibile. Va rilanciato quando cambiano catalogo, regia o postazioni.
