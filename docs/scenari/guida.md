# Modalità guidata

La partita con i cartelli, per chi non ha mai seguito un corso. Piano approvato da Francesco il 29/12/2026, **senza voce**: [piano](https://claude.ai/artifact/KtTornPgahtnjZeaU2xsgM). I testi stanno in `unity/Assets/QuestZero/Scenari/incendio-magazzino.guida.json`; vanno rivisti dal docente come gli altri (D2).

Stato: testi e regole pronti. Le parti [Contratto](#proposta-per-il-contratto) e [Requisiti](#proposta-per-i-requisiti) sono **proposte**: `docs/eventi-xapi.md` e `docs/requisiti.md` non sono ancora cambiati.

La partita normale non cambia in nulla: niente cartelli, niente gesti fermati. Catalogo e regia restano uguali, quindi non serve una versione nuova dello scenario.

## Come procede
1. **Pratica** (`pratica`): tre cartelli per provare i comandi. Il tentativo non è ancora cominciato, `scenario.started` parte dopo. «Salta» sul polso la chiude.
2. **Passi**: si mostra il primo cartello non ancora fatto del passo `Motore.Prossimo`. Un passo può averne più di uno: la scena passa al successivo quando vede il gesto (es. chiamata risposta, planimetria in mano), il motore quando il passo è completo.
3. **Scheda finale**: passi fatti e dove è servito aiuto. Niente «superato», punti o livello. Pulsanti «Prova da solo» (in evidenza) e «Ripeti con la guida».

Ogni partita, guidata o no, è un tentativo a sé nella stessa sessione. «Prova da solo» non chiede un codice nuovo; vale la regola che il punto dell'incendio non si ripete.

## Che cosa si vede
- **Un cartello solo alla volta**, vicino all'oggetto `evidenzia`, girato verso chi gioca: `testo` grande, `perche` sotto. Non copre l'oggetto né il fuoco e non segue la testa.
- **Polso sinistro**: `testo`, acceso per tutto il passo.
- **Contorno luminoso** fisso sull'oggetto, senza lampeggi (RNF-17).
- **Frecce a terra** verso l'oggetto se è a più di 3 metri, con il percorso a piedi di `PercorsiFuga`, mai attraverso il fuoco o l'uscita invasa.
- **Nessuna voce guida.** Sirena, altoparlanti e operatore restano come nella partita normale.

| `evidenzia` | Oggetto |
|---|---|
| `multipresa`, `rifiuti`, `portaBloccata`, `estintoreCoperto`, `quadro`, `porta`, `collega` | Quello indicato in `punti` della variante |
| `quadro-generale` | QG |
| `mezzo` | L'estintore o il naspo del tipo `mezzo`, nella postazione più vicina a piedi che ce l'ha. Si legge da `postazioni` della regia: `punti.estintori` può non avere quel tipo |
| `spina`, `valvola` | Del mezzo che si ha in mano, o del naspo scelto |
| `base-fuoco` | Base dell'incendio, più un cerchio a terra dove mettersi: dentro `portata` del mezzo in mano, con l'uscita libera alle spalle. Con il solvente mai a meno di 3 metri, salvo la CO2 |
| `uscita` | L'uscita libera più vicina, come `FrecceEsodo` |
| `pulsante-allarme`, `telefono`, `punto-spento`, `tabellone`, `planimetria`, `caposquadra` | Il più vicino, se ce n'è più di uno |
| `cerchio-pratica`, `scatola-pratica` | Solo nella pratica |

Se si prende un mezzo diverso ma adatto, la guida lo accetta: cartello della sicura o della valvola secondo ciò che si ha in mano, non secondo l'incendio.

### Dal collega all'uscita
`assistere-collega` si completa solo quando il collega è in salvo, spesso all'uscita. Quindi `Motore.Prossimo` da solo non basta. Da quando il collega segue chi gioca:
1. se `chiudere-porte` manca ancora e tutti e due sono passati, cartello `chiudi-porta`;
2. altrimenti `accompagna`, con le frecce che passano da quella porta se c'è;
3. `esci` compare solo se il collega risulta già in salvo e si è ancora dentro.

## Aiuti che crescono
I tempi sono in `tempi` (secondi) e ripartono a ogni cartello. Il conto si ferma mentre si va nella direzione giusta, si tiene in mano l'oggetto giusto, si spruzza o si è al telefono.

| Quando | Cosa compare |
|---|---|
| Subito | Cartello, polso, contorno, frecce |
| `testoSemplice` | `semplice` al posto di `perche`, con il disegno del pulsante e `comando` |
| `gesto` | Due mani trasparenti ripetono il gesto sull'oggetto |
| `falloPerMe` | Pulsante «Fallo per me» sul polso |

«Fallo per me» completa il passo intero e resta segnato come aiuto. Telefono: dice le frasi mancanti e chiude. Fuoco: si spegne. Collega: comincia a seguire. Uscita: dissolvenza e si riparte fuori, collega compreso.

## Il fuoco aspetta
- Nella guidata il fuoco non cresce: resta all'intensità iniziale finché non lo si colpisce. Con la CO2 sul cartone riparte dalle braci, ma non supera quella iniziale. Non diventa mai troppo esteso.
- La scaffalatura fa eccezione: è già tutta in fiamme e resta così.
- Il giro finisce solo con tutti e quattro i pericoli sistemati: non valgono i 120 secondi.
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
| `collega-abbandonato` | La porta d'uscita non si apre finché il collega non è lì |
| `uscita-anticipata` | Come sopra, se manca un altro passo prima di uscire. Non è un errore del catalogo |

**Spiegati: succede e si vede la conseguenza**, come nella partita normale. Con `chiamata-incompleta` però la linea non cade: si continua la stessa telefonata.

**Non possibili** (`nonPossibili`): con queste regole non capitano, quindi non hanno un cartello.

## Proposta per il contratto
Versione 0.12 di `docs/eventi-xapi.md`. **Da applicare solo con l'ok di Francesco.** `schemaVersion` resta 1.

- **`pair`** restituisce in più `"guided": true` o `false`: come comincia la sessione. **Se il campo manca, il visore non offre la guida**: così un'app nuova con un server vecchio funziona come prima.
- **`scenario.started`**: `"guided": true` (facoltativo; se manca vale `false`).
- **`help.given`**, evento nuovo, solo nei tentativi guidati:
  ```json
  { "objectiveId": "togliere-tensione", "kind": "stopped", "errorCode": "estinguente-conduttivo-su-tensione", "helpsTotal": 3 }
  ```
  `kind`: `simpler-text`, `gesture-shown`, `done-for-you`, `explained`, `stopped`. `errorCode` (facoltativo) è un codice di errore o di zona del catalogo, oppure `uscita-anticipata`.
- **`error.committed`, `safety_distance.violated`** e i `choice.made` sbagliati non partono in un tentativo guidato: al loro posto `help.given`.
- **`objective.completed`** e **`choice.made`** giusti: come sempre, con punti a 0.
- **`scenario.ended`** guidato e completato: `"outcome": null`, `"helps": 3`, indicatori con `errors` e `criticalErrors` a 0 e `sequenceRespected` a `true`, punti e livello a 0. In un tentativo non guidato `outcome` resta obbligatorio.
- **xAPI**, tentativo guidato: solo `initialized`, poi `completed` (o `terminated`), con l'estensione `https://questzero.it/xapi/ext/guided` = `true` e, alla fine, `https://questzero.it/xapi/ext/helps`. Senza `success`, senza `score`, senza `passed` o `failed`.

Per il database:
- `sessions.guided` (`not null default false`), scelto dal formatore; `attempts.guided` e `attempts.helps_total`, copiati dagli eventi come `critical_errors`;
- `events.type` ammette `help.given`;
- `attempts_outcome_only_when_completed`: esito presente se e solo se il tentativo è completato **e non guidato**;
- `attempt_overview` espone le due colonne in fondo. Ciò che conta prove, superamenti, errori frequenti, report, CSV, PDF e traguardi considera solo i tentativi non guidati.

Prima vanno online database e server, poi il sito, infine l'app del visore. Ogni passo online richiede un ok di Francesco.

## Proposta per i requisiti
Da aggiungere a `docs/requisiti.md` nel ramo del sito, che ha la versione più recente.

| ID | Area | Requisito | Origine | Componente |
|---|---|---|---|---|
| RF-48 | Scenario | Offrire una modalità guidata dello stesso scenario: un cartello alla volta dice che cosa fare e perché, l'oggetto da usare è evidenziato, l'aiuto cresce se il partecipante si blocca, il fuoco non cresce e i gesti molto pericolosi vengono fermati e spiegati. Senza voce, quiz, punti o esito. A fine partita il partecipante può provare da solo con lo stesso codice. | RU-1, RU-9 | VR |
| RF-49 | Scenario | Consentire al formatore, quando crea la sessione, di scegliere se si comincia con la guida o da soli; per chi non ha mai fatto una prova la guida è già scelta. | RU-5 | BE, DB |
| RF-50 | Tracciamento | Registrare i tentativi guidati con gli aiuti ricevuti e mostrarli a formatore e partecipante, senza esito e fuori da percentuali di superamento, errori più frequenti, report, traguardi. Al sistema esterno arrivano come completati, mai come superati. | RU-5, RU-8 | VR, BE, DB |

| ID | Prova | Metodo | Requisiti | Criterio di superamento |
|---|---|---|---|---|
| P-25 | Modalità guidata nel visore | Test, dimostrazione | RF-48, RNF-16, RNF-17 | Ogni incendio si completa seguendo solo i cartelli; fermandosi compaiono i tre aiuti; schiuma con la corrente e montacarichi vengono fermati; «Prova da solo» parte senza un codice nuovo; nella partita normale non compare nessun cartello. |
| P-26 | Guida nei risultati | Test, dimostrazione | RF-49, RF-50, RF-8 | La guida è già scelta per chi non ha mai giocato; un tentativo guidato si vede dal vivo con gli aiuti, non ha esito e non cambia percentuali, errori frequenti e traguardi; una prova superata da soli sì; all'LRS non arriva nessun `passed` o `failed`. |

## Nel sito
- **Nuova sessione VR**, passo «3 · Come gioca»: carte **Con la guida** e **Da solo**. Già scelta la guida per chi non ha tentativi, «Da solo» per gli altri e per un ospite. Una scelta fatta a mano non cambia da sola.
- **Dal vivo**: etichetta «Con la guida», passo in corso, aiuti ricevuti. Niente errori e punti.
- **Scheda dello studente e sessione** (formatore): «Con la guida, completata» e i passi in cui è servito aiuto.
- **Classe** (studente): «Hai completato la guida. Ora prova da solo», con i passi da ripassare. La simulazione risulta da fare finché non c'è una prova da solo.
- Nomi degli aiuti: «Spiegazione più semplice», «Gesto mostrato», «Passo fatto dalla guida», «Sbaglio spiegato», «Gesto pericoloso fermato».

## Controllo
`python docs/scenari/valida_guida.py unity/Assets/QuestZero/Scenari` controlla che ogni passo abbia i suoi cartelli, che i testi siano corti e senza esito, che il mezzo consigliato sia il migliore della regia e presente nel magazzino, e che ogni errore sia fermato, spiegato o dichiarato non possibile. Va rilanciato quando cambiano catalogo, regia o postazioni.
