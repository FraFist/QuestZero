# Eventi VR → backend e mappatura xAPI

Questo è il contratto tra client VR (Unity) e backend. È la fonte di verità: se un lato ha bisogno di cambiarlo, prima si aggiorna questo file (alzando `schemaVersion` se la modifica non è retrocompatibile), poi il codice.

Requisiti coperti: RF-4, RF-11, RF-12, RF-13, RF-14, RF-15, RF-16, RF-18, RNF-5, RNF-9, RNF-11, RNF-12, RNF-13, RNF-14, RNF-18, RNF-19 (vedi `docs/requisiti.md`).

Stato: **bozza 0.12**, da confermare con lo sviluppatore Unity. I punti aperti sono in fondo.
- 0.12 (29/12/2026, approvata da Francesco): **partita guidata** (regole in `docs/scenari/guida.md`). `pair` restituisce `guided`; `scenario.started` ha `guided`; nuovo evento [`help.given`](#helpgiven-rf-50); un tentativo guidato completato ha `outcome` `null` e in xAPI risulta solo completato. I tentativi non guidati mandano gli stessi dati di prima e `schemaVersion` resta 1. Il visore offre la guida solo se `pair` contiene `guided`: con un backend più vecchio tutto funziona come prima.
- 0.11 (29/12/2026): **una scelta è un'azione osservata, non una domanda** (richiesta di Francesco: niente quiz durante la partita). `choice.made` resta uguale; cambia solo quando arriva, vedi [`choice.made`](#choicemade-rf-2-rf-6-rf-12). La versione 1.3.0 dello scenario toglie quattro scelte, un passo e un errore, vedi [Codici tolti](#codici-tolti-nella-130). Nessun campo cambia, `schemaVersion` resta 1, backend e dashboard non vanno modificati.
- 0.10 (29/12/2026): **errori critici** e passi di ogni situazione. Un errore critico (es. schiuma su un impianto sotto tensione, montacarichi) rende il tentativo non superato da solo. Nel catalogo: `errors[].critical`, `zones[].critical`, `passCriteria.maxCriticalErrors`, `situations[].objectives`, `situations[].choices` e opzioni con etichetta. Negli eventi: `critical` in `error.committed` e `safety_distance.violated`, `criticalErrors` negli indicatori di fine. Tutti campi facoltativi: un client vecchio continua a funzionare, `schemaVersion` resta 1. I codici del catalogo segnaposto cambiano, vedi [Codici sostituiti](#codici-sostituiti-nella-120).
- 0.2: il catalogo dello scenario sta nella tabella `scenarios` e la dashboard lo legge da lì (niente copie nella dashboard). Gli eventi non cambiano, `schemaVersion` resta 1.
- 0.3: abbinamento visore ↔ sessione con codice di 6 cifre e token di sessione; `privacy.accepted` solo se il partecipante non ha già accettato (una volta per partecipante); tolto `aborted_by_trainer` (fuori MVP); le violazioni di zona contano negli errori più frequenti (RF-18); indirizzi reali delle Edge Functions. `schemaVersion` resta 1: nessun client è ancora stato scritto con la versione precedente.
- 0.4: limite generale ai codici sbagliati (`429`) al posto di "5 tentativi di fila" (con il solo codice il backend non sa a quale sessione si riferisce un tentativo sbagliato); nuovo abbinamento per un visore riavviato; scadenza massima del token a 7 giorni.
- 0.5: risposta di `events` con `accepted` e `rejected` (un evento sbagliato non blocca gli altri), codici di errore dell'intera richiesta (`400`, `401`, `403`, `413`), massimo 100 eventi per richiesta.
- 0.6: IRI verificati sul profilo xAPI-SG ufficiale; `error.committed` diventa `failed` su un'attività per codice di errore (il profilo non prevede `interacted` per gli errori); scelta documentata per `initialized`.
- 0.7: chiusura della sessione dal formatore o dopo 30 minuti di inattività (RF-23); partecipante registrabile con il solo codice, email facoltativa; LRS online scelto (LRS.io di Veracity). Gli eventi non cambiano.
- 0.9 (18/12/2026): **situazione** scelta dal formatore e **variante** scelta dal visore (RF-37; studio degli scenari del 18/12). Il catalogo può elencare le `situations` dello scenario (es. ciabatta sovraccarica, quadro elettrico); il formatore, creando la sessione, ne sceglie una oppure "Casuale", che il backend estrae subito. `pair` restituisce in più `situationId`, `lastSeq` e `lastAttemptNumber`; `scenario.started` ha i campi facoltativi `situationId` e `variantId`. Tutti campi aggiunti: un client vecchio continua a funzionare, `schemaVersion` resta 1. Gli errori critici proposti nello stesso studio arrivano nella 0.10. Sempre nella 0.9: il corso della classe può limitare le situazioni proponibili: un modulo VR del corso elenca le sue `situations` e "Casuale" estrae solo tra quelle (RF-39) e il formatore può creare una sessione per un **ospite** senza account (RF-38): per il visore non cambia nulla, ma gli eventi dell'ospite non diventano statement xAPI.
- 0.8 (16/12/2026): solo la mappatura xAPI, **gli eventi del visore non cambiano** (`schemaVersion` resta 1, nessun impatto su Unity). A fine scenario completato si aggiunge uno statement `passed` o `failed` sullo scenario, il verbo che i gestionali (LMS) leggono per l'esito; `result.score.scaled` (obiettivi completati sul totale, da 0 a 1); `homePage` dell'attore configurabile, per far coincidere il codice partecipante con l'utente del gestionale dell'azienda. Motivo: ricerca del 16/12 sull'integrazione con i gestionali aziendali. xAPI resta uno dei formati di uscita, accanto a CSV e PDF (RF-29, RF-30).

## Principi
1. **Solo eventi discreti** (RF-12, RNF-13): nessun evento per frame, nessuna posizione, rotazione o direzione dello sguardo. Mai coordinate nei payload.
2. **Gli indicatori e l'esito li calcola il client** (RF-13, RF-14) e li manda nell'evento di fine. Il backend li salva, non li ricalcola; può solo verificarne la coerenza con gli eventi (RNF-1).
3. **L'esito non dipende da punti e livello** (RF-8): `outcome` deriva solo da `indicators` e dai criteri dello scenario.
4. **Nessuna logica di scenario nel backend** (RNF-14): il backend tratta `scenarioId`, `objectiveId`, `choiceId`, `errorCode` come stringhe opache. Etichette e descrizioni stanno nel catalogo dello scenario (vedi sotto).
5. **Nessun evento perso, nessun duplicato** (RNF-9): ogni evento ha un `eventId` generato dal client; il backend ignora gli `eventId` già ricevuti.

## Concetti
- **Partecipante**: registrato dal formatore (RF-20) con un codice partecipante (es. `P-0042`); l'email è facoltativa e serve solo per invitarlo a consultare i propri risultati nella dashboard. L'email resta nel sistema di autenticazione (RNF-19): visore, eventi e xAPI conoscono solo il codice, e il visore nemmeno quello.
- **Sessione**: creata dal formatore dalla dashboard scegliendo un partecipante (RF-11). Una sessione = un partecipante davanti al visore. Il visore si collega alla sessione con un codice di abbinamento (vedi [Avvio sul visore](#avvio-sul-visore)).
- **Chiusura della sessione** (RF-23): la chiude il formatore dalla dashboard, oppure il backend da solo dopo **30 minuti di inattività**, cioè senza eventi ricevuti dal visore e senza abbinamenti (conta l'ora di arrivo al server, non quella del visore). Una sessione chiusa non si riapre e non accetta nuovi abbinamenti; il token del visore resta valido ancora 24 ore per svuotare la coda.
- **Situazione** (RF-37): quale emergenza succede nel magazzino, cioè cosa prende fuoco (es. `ciabatta-imballaggi`: una ciabatta sovraccarica sotto il banco imballaggi). Le situazioni sono elencate nel catalogo dello scenario (`situations`): il magazzino resta **uno scenario solo**, così classi, materiale di studio e riepiloghi non cambiano. Il formatore, quando crea la sessione, sceglie una situazione oppure "Casuale": in quel caso il backend ne estrae una subito, la salva nella sessione e il formatore vede quale è uscita. Tutti i tentativi della sessione usano la stessa situazione. Il backend non interpreta le situazioni: le conserva come stringhe opache (RNF-14).
- **Ospite** (RF-38): persona senza account che prova il visore, per esempio in una demo. La sessione non ha uno studente: gli eventi si salvano e il formatore li vede, ma non producono statement xAPI (manca il codice partecipante, che è l'actor), non entrano in classi né riepiloghi e l'accettazione dell'informativa non si salva. Per il visore è una sessione come le altre; `privacyRequired` è sempre `true` se c'è un'informativa in vigore.
- **Variante** (RF-37): dentro una situazione, i dettagli che cambiano a ogni tentativo (quale dei banchi ha la ciabatta difettosa, quali estintori ci sono, se c'è il collega). La sceglie il **visore** all'inizio di ogni tentativo e la comunica in `scenario.started` (`variantId`), così chi ripete non sa in anticipo dove sarà il fuoco.
- **Tentativo**: una esecuzione dello scenario dall'inizio alla fine. Una sessione può avere più tentativi (RF-3); lo storico dei tentativi è RF-4.
- **Catalogo dello scenario**: file di configurazione che elenca obiettivi, punti di decisione, codici di errore con le etichette leggibili e i criteri di superamento (RNF-15). Lo usano il client per lo scenario e la dashboard per le etichette. La dashboard lo legge dal backend, mai da una copia nel proprio codice (vedi [Catalogo dello scenario](#catalogo-dello-scenario-esempio)).

## Busta comune
Ogni evento ha questa forma:

```json
{
  "schemaVersion": 1,
  "eventId": "8b0f0a4e-3c1d-4f2a-9a57-2d6f1c9e7b10",
  "sessionId": "c2a1e7d4-5b6f-4e8a-9c0d-1f2e3a4b5c6d",
  "attemptId": "f1e2d3c4-b5a6-4978-8a9b-0c1d2e3f4a5b",
  "seq": 12,
  "type": "choice.made",
  "timestamp": "2026-12-10T10:15:32.481Z",
  "scenarioId": "incendio-magazzino",
  "scenarioVersion": "1.0.0",
  "payload": { }
}
```

| Campo | Tipo | Note |
|---|---|---|
| `schemaVersion` | int | Versione di questo contratto. |
| `eventId` | UUID v4 | Generato dal client. Chiave di deduplicazione. |
| `sessionId` | UUID | Ricevuto dal backend con l'abbinamento (vedi [Avvio sul visore](#avvio-sul-visore)). |
| `attemptId` | UUID o `null` | Generato dal client a `scenario.started`; `null` per gli eventi fuori da un tentativo (es. `privacy.accepted`). Diventa la `registration` xAPI. |
| `seq` | int | Progressivo per sessione, parte da 1, senza buchi. Serve al backend per ordinare e accorgersi di eventi mancanti. |
| `type` | string | Uno dei tipi elencati sotto. |
| `timestamp` | ISO 8601 UTC, ms | Momento in cui l'evento accade sul visore, non quello di invio. |
| `scenarioId`, `scenarioVersion` | string | Dal catalogo dello scenario. |
| `payload` | object | Dipende da `type`. |

## Tipi di evento

### `privacy.accepted` (RNF-18)
Il partecipante ha accettato l'informativa nel visore. L'accettazione vale una volta per partecipante: il visore mostra l'informativa e invia questo evento **solo** se l'abbinamento risponde `privacyRequired: true` (partecipante che non ha ancora accettato la versione corrente, né nel visore né nella dashboard). In quel caso va inviato prima di qualunque `scenario.started` e `privacyNoticeVersion` è quella ricevuta con l'abbinamento.
```json
{ "privacyNoticeVersion": "2026-12-01" }
```

### `scenario.started` (RF-12)
Inizia un tentativo, dopo la familiarizzazione con i comandi (RF-10).
```json
{ "attemptNumber": 1, "clientVersion": "0.3.0", "situationId": "ciabatta-imballaggi", "variantId": "banco-2-senza-collega" }
```
- `attemptNumber`: progressivo dei tentativi della sessione, parte da 1. Se il visore si abbina di nuovo alla stessa sessione continua da `lastAttemptNumber + 1` (vedi [Avvio sul visore](#avvio-sul-visore)).
- `situationId` (facoltativo, dalla 0.9): la situazione giocata, cioè quella ricevuta con l'abbinamento. Si omette se lo scenario non ha situazioni.
- `variantId` (facoltativo, dalla 0.9): la variante estratta dal visore per questo tentativo. Stesso formato degli ID (minuscole, cifre, trattini); conviene che si legga da sola (es. `banco-2-senza-collega`), perché la dashboard la mostra così com'è. Si omette se la situazione non ha varianti.
- `guided` (facoltativo, dalla 0.12, RF-48): `true` se il tentativo è guidato. Se manca vale `false`. Vale per il singolo tentativo: nella stessa sessione possono esserci tentativi guidati e no.
- Il backend salva `situationId` e `variantId` nel tentativo senza controllarli sul catalogo.

### `objective.completed` (RF-5, RF-6)
Completato un obiettivo intermedio.
```json
{ "objectiveId": "raggiungere-estintore", "objectivesCompleted": 2, "objectivesTotal": 5, "pointsAwarded": 10, "pointsTotal": 30 }
```

### `choice.made` (RF-2, RF-6, RF-12)
Il partecipante ha deciso qualcosa, e il visore lo ricava da ciò che fa. Dalla 0.11 non corrisponde a una domanda a video: `tipo-estintore` e `direzione-getto` partono quando si spruzza, con il mezzo e la mira usati davvero. L'unica scelta fra frasi è `informazioni-chiamata`: un evento per ogni dato detto ai soccorsi al telefono, preso dallo schema di chiamata del corso. `correct` e i punti si vedono solo nella scheda finale e nella dashboard, mai durante la partita.
```json
{ "choiceId": "tipo-estintore", "optionId": "co2", "correct": true, "pointsAwarded": 15, "pointsTotal": 45 }
```
Se la scelta è sbagliata (`correct: false`, `pointsAwarded: 0`) il client invia **anche** un `error.committed` con `relatedChoiceId`. Eccezione (dalla 0.10): se la stessa scelta ha già prodotto quel codice di errore, il client può non ripeterlo. Una telefonata chiusa senza tutti i dati produce un solo `error.committed` (`chiamata-incompleta`), senza un `choice.made` sbagliato.

### `error.committed` (RF-12, RF-13, RF-18)
Un errore di sicurezza. `errorCode` deve essere stabile tra versioni dello scenario, perché la dashboard ci calcola gli errori più frequenti (RF-18).
```json
{ "errorCode": "estinguente-conduttivo-su-tensione", "relatedChoiceId": "tipo-estintore", "critical": true, "errorsTotal": 1 }
```
- `relatedChoiceId` è facoltativo (alcuni errori non nascono da una scelta, es. montacarichi usato).
- `critical` (facoltativo, dalla 0.10): `true` se il catalogo segna l'errore come critico. Se manca vale `false`. `errorsTotal` conta tutti gli errori, critici compresi.

### `safety_distance.violated` (RF-12)
Il partecipante è entrato in una zona di pericolo definita nello scenario. Si manda solo l'ingresso nella zona, non la posizione.
```json
{ "zoneId": "zona-fumo-denso", "errorsTotal": 2 }
```
`critical` (facoltativo, dalla 0.10) ha lo stesso significato che in `error.committed`.

Conta come errore: il client incrementa `errorsTotal` e **non** manda un `error.committed` separato. Negli errori più frequenti (RF-18) il backend conta insieme gli `errorCode` di `error.committed` e gli `zoneId` di questo evento; `zoneId`, come `errorCode`, deve restare stabile tra versioni dello scenario.

### `scenario.ended` (RF-13, RF-14, RNF-16)
Fine del tentativo, in qualunque modo sia finito.
```json
{
  "reason": "completed",
  "indicators": { "errors": 2, "criticalErrors": 0, "completionTimeMs": 412300, "sequenceRespected": true },
  "outcome": "passed",
  "pointsTotal": 85,
  "level": 3,
  "objectivesCompleted": 5,
  "objectivesTotal": 5
}
```
| Campo | Valori |
|---|---|
| `reason` | `completed` (scenario finito), `aborted_by_participant` (comando di interruzione, RNF-16). L'interruzione dalla dashboard del formatore è fuori dall'MVP. |
| `outcome` | `passed`, `failed`; `null` se `reason` non è `completed` oppure se il tentativo è guidato (dalla 0.12). In un tentativo non guidato e completato è obbligatorio |
| `indicators` | Calcolati dal client con i criteri del catalogo. Unica base per `outcome` (RF-8). |
| `indicators.criticalErrors` | Facoltativo, dalla 0.10: quanti errori critici, già compresi in `errors`. Se manca vale 0. |
| `helps` | Facoltativo, dalla 0.12, solo nei tentativi guidati: totale degli aiuti ricevuti. |

Il tentativo non guidato è `passed` solo se valgono tutte: `errors` ≤ `maxErrors`, `criticalErrors` ≤ `maxCriticalErrors`, `completionTimeMs` ≤ `maxCompletionTimeMs` e, se `sequenceRequired` è `true`, `sequenceRespected` è `true`.

`objectivesTotal` può cambiare durante il tentativo (dalla 0.10): se si esce senza spegnere, o il fuoco diventa troppo esteso, i passi per spegnere non servono più. Conta i passi del percorso in corso più quelli già completati. Anche una **variante** può avere meno passi di quelli elencati in `situations[].objectives`: per esempio, se il fuoco è lontano da ogni porta tagliafuoco, `chiudere-porte` non c'è. Chi mostra i passi non deve segnare come mancato un passo non ricevuto se `objectivesCompleted` è uguale a `objectivesTotal`. Vale l'ultimo ricevuto.

### Eventi per la dashboard in tempo reale (RF-16)
Non serve un evento di "battito": la dashboard ricava scenario in corso, tempo trascorso, errori e punti dagli eventi sopra (`pointsTotal` ed `errorsTotal` sono cumulativi apposta, così un evento perso a video non falsa i totali).

### `help.given` (RF-50)
Dalla 0.12, solo nei tentativi guidati: il partecipante ha ricevuto un aiuto oltre al cartello iniziale del passo.
```json
{ "objectiveId": "togliere-tensione", "kind": "stopped", "errorCode": "estinguente-conduttivo-su-tensione", "helpsTotal": 3 }
```
| Campo | Valori |
|---|---|
| `objectiveId` | Il passo in corso quando arriva l'aiuto |
| `kind` | `simpler-text` (spiegazione più semplice), `gesture-shown` (gesto mostrato), `done-for-you` (passo fatto dalla guida), `explained` (sbaglio spiegato), `stopped` (gesto pericoloso fermato) |
| `errorCode` | Facoltativo, per `explained` e `stopped`: un `errorCode` o uno `zoneId` del catalogo, oppure `uscita-anticipata` (non è nel catalogo) |
| `helpsTotal` | Aiuti ricevuti finora nel tentativo, da 1. Cumulativo |

### Che cosa cambia in un tentativo guidato
- `error.committed`, `safety_distance.violated` e i `choice.made` con `correct: false` **non** si mandano: al loro posto c'è `help.given`.
- `objective.completed` e i `choice.made` giusti si mandano come sempre, con `pointsAwarded` e `pointsTotal` a 0.
- `scenario.ended` con `reason` `completed` ha `outcome` `null`; punti, `level`, `indicators.errors` e `indicators.criticalErrors` sono 0 e `sequenceRespected` è `true`.

## Avvio sul visore
Il visore non ha un account e non conosce email o password (RNF-19). Si collega a una sessione così (RNF-11, RNF-12):
1. Il formatore crea la sessione nella dashboard scegliendo il partecipante. La dashboard mostra un **codice di abbinamento di 6 cifre**, valido 10 minuti e utilizzabile una sola volta.
2. Il codice si inserisce nel visore con i controller (RNF-7), che lo invia a `POST https://<progetto>.supabase.co/functions/v1/pair`:
   ```json
   { "pairingCode": "482913", "clientVersion": "0.3.0" }
   ```
3. Il backend risponde:
   ```json
   {
     "sessionId": "c2a1e7d4-5b6f-4e8a-9c0d-1f2e3a4b5c6d",
     "sessionToken": "<token opaco>",
     "scenarioId": "incendio-magazzino",
     "situationId": "ciabatta-imballaggi",
     "guided": true,
     "privacyRequired": true,
     "privacyNoticeVersion": "2026-12-01",
     "lastSeq": 0,
     "lastAttemptNumber": 0
   }
   ```
   - `situationId` (dalla 0.9, RF-37): la situazione da caricare, scelta dal formatore o estratta dal backend per "Casuale". È `null` solo se lo scenario non ha situazioni. Se il visore non la conosce (app più vecchia del catalogo), mostra "Questa situazione non è su questo visore" e chiede un nuovo codice, come per uno scenario sconosciuto.
   - `guided` (dalla 0.12, RF-49): `true` se il formatore ha scelto di cominciare con la guida, altrimenti `false`. Vale per il primo tentativo; dalla scheda finale il partecipante può poi provare da solo o ripetere con la guida. **Se il campo manca, il visore non offre la guida.**
   - `lastSeq` e `lastAttemptNumber` (dalla 0.9): il `seq` più alto e il numero di tentativo più alto **già salvati dal backend** per questa sessione (0 se nessuno). Il visore riparte da `max(numero sul proprio disco, numero ricevuto) + 1`: così la numerazione non ricomincia da 1 quando la sessione continua su un altro visore o dopo aver cancellato i dati dell'app. Gli eventi ancora in coda sul visore il backend non li conosce: per questo vale il massimo dei due.
4. Il visore conserva `sessionToken` su disco, insieme alla coda degli eventi, e lo manda in ogni chiamata nell'intestazione `Authorization: Bearer <sessionToken>`.

Regole:
- Il token vale **solo** per la sessione per cui è stato emesso: con quel token si possono inviare eventi solo con quel `sessionId`.
- Il token resta valido fino a 24 ore dopo la chiusura della sessione, così una coda rimasta sul visore per una rete caduta si può ancora svuotare (RNF-9). In ogni caso scade 7 giorni dopo l'emissione, anche se la sessione non viene chiusa.
- Codice sbagliato, scaduto o già usato: risposta `404`, il visore chiede di nuovo il codice.
- Troppi tentativi: dopo 20 codici sbagliati in 10 minuti dalla stessa rete (di solito i visori della stessa aula), oppure 200 in tutto, l'abbinamento risponde `429` finché la finestra di 10 minuti non scende sotto la soglia. Le altre reti continuano ad abbinarsi. Il visore mostra "riprova tra qualche minuto". Con un milione di codici possibili e 10 minuti di validità, indovinarne uno è praticamente impossibile.
- Visore riavviato a sessione già iniziata: il formatore genera un nuovo codice per la stessa sessione e il visore si abbina di nuovo. Riceve un nuovo token; anche i token precedenti restano validi, così la coda salvata su disco si può ancora inviare. Numerazione di eventi e tentativi: vedi `lastSeq` e `lastAttemptNumber` sopra.
- Nessun dato del partecipante nella risposta: né email né codice partecipante.

## Trasporto
- Il client invia gli eventi via HTTPS (RNF-12) a `POST https://<progetto>.supabase.co/functions/v1/events`, con `Authorization: Bearer <sessionToken>` e un array di 1–100 eventi, in ordine di `seq`.
- Risposta `200`:
  ```json
  {
    "accepted": ["8b0f0a4e-…", "…"],
    "rejected": [ { "eventId": "…", "reason": "payload.pointsTotal deve essere un intero ≥ 0" } ]
  }
  ```
  - `accepted`: eventi salvati, compresi i duplicati già presenti (RNF-9).
  - `rejected`: eventi che non rispettano questo contratto. Non vanno reinviati: il client li scrive nel proprio log.
  - Il client toglie dalla coda **sia gli accettati sia i rifiutati**, solo dopo questa risposta. Un evento sbagliato non blocca gli altri dello stesso pacchetto.
- Errori sull'intera richiesta (nessun evento salvato):

  | Codice | Quando | Cosa fa il client |
  |---|---|---|
  | `400` | Il corpo non è un array JSON di 1–100 elementi | Errore di programma: log, non reinvia così |
  | `401` | Token mancante, sbagliato o scaduto | Chiede un nuovo codice di abbinamento al formatore; la coda resta su disco |
  | `403` | Almeno un evento ha un `sessionId` diverso da quello del token | Errore di programma: log |
  | `413` | Più di 100 eventi | Divide il pacchetto e reinvia |
  | `5xx` o rete assente | Problema temporaneo | Reinvia più tardi, nello stesso ordine |
- **Coda persistente sul visore** (RNF-9): ogni evento viene scritto su disco prima dell'invio; se la rete cade, il client continua lo scenario e reinvia in ordine di `seq` al ripristino. Il comando di interruzione (RNF-16) non aspetta la rete.
- Il backend inoltra gli eventi alla dashboard in tempo reale (entro 3 s, RNF-4).
- Abbinamento (`/functions/v1/pair`): `400` se `pairingCode` non è una stringa di 6 cifre, oltre ai codici della sezione [Avvio sul visore](#avvio-sul-visore).

## Mappatura in xAPI (RF-15, RNF-5)
Il **backend** traduce gli eventi in statement xAPI e li invia all'LRS di prova. L'invio è asincrono: se l'LRS non risponde, il backend riprova più tardi senza bloccare la sessione.

Vocabolario: profilo xAPI for Serious Games (xAPI-SG), `https://w3id.org/xapi/seriousgames`.

**Verifica degli IRI (24/11/2026)** sulla definizione ufficiale: file JSON-LD `public_html/seriousgames.jsonld` e README del repository `github.com/e-ucm/xapi-seriousgames` (l'indirizzo w3id rimanda a un visualizzatore senza contenuto leggibile).
- Confermati: `completed`, `progressed`, `selected` (con `question`), `accessed` (con `zone`); tipi `serious-game`, `quest`, `zone`, `question`; estensione `progress`; IRI del profilo senza versione per `category`.
- `initialized`: le fonti ufficiali si contraddicono (README `http://adlnet.gov/expapi/verbs/initialized`, JSON-LD `https://w3id.org/xapi/adb/verbs/initialized`). Usiamo la forma ADL del README, la più diffusa.
- Gli esempi del README usano alcuni IRI non ufficiali (`rage.e-ucm.es/...`, verbo `preferred`): **non** vanno copiati.
- Il profilo **non** ha un modo ufficiale per gli errori; `interacted` è previsto solo per oggetti e personaggi del gioco. Per gli errori usiamo il verbo ADL `failed` (vedi tabella).
- `terminated` e `failed` sono verbi del vocabolario ADL, fuori dal profilo; il sito ADL non era raggiungibile durante la verifica, quindi la loro definizione **non è stata riletta sulla fonte**.

### Campi comuni degli statement
- **actor**: mai nome o email (privacy). Si usa un account con il codice partecipante:
  ```json
  { "objectType": "Agent", "account": { "homePage": "https://questzero.it", "name": "<codice partecipante>" } }
  ```
  `homePage` si cambia con la variabile `XAPI_ACTOR_HOMEPAGE` delle Edge Functions (predefinito `https://questzero.it`). Serve quando il gestionale dell'azienda riconosce i propri utenti da un account: se il formatore usa come codice partecipante lo username del gestionale e `homePage` è l'indirizzo del gestionale, gli statement si collegano alla persona giusta senza passare email (RNF-19). Per ora vale per tutto il backend (un solo LRS); un LRS e un `homePage` per ogni azienda vengono dopo l'MVP.
- **context.registration**: `attemptId`, così l'LRS raggruppa gli statement di un tentativo.
- **context.contextActivities.category**: `[{ "id": "https://w3id.org/xapi/seriousgames" }]`, per dichiarare il profilo.
- **context.contextActivities.parent**: l'attività dello scenario (tranne che negli statement sullo scenario stesso).
- **timestamp**: il `timestamp` dell'evento, non l'ora di invio.
- **IRI delle attività**: `https://questzero.it/xapi/scenari/{scenarioId}` e sotto-percorsi (`/obiettivi/{objectiveId}`, `/scelte/{choiceId}`, `/zone/{zoneId}`, `/errori/{errorCode}`).
- **Estensioni proprie**: sotto `https://questzero.it/xapi/ext/` (es. `.../ext/error-code`, `.../ext/errors`, `.../ext/sequence-respected`, `.../ext/level`).
- **Mai** l'estensione `position` del profilo (RNF-13).

### Tabella di mappatura
| Evento | Verbo | Oggetto (tipo) | Result / estensioni |
|---|---|---|---|
| `privacy.accepted` | — | — | Non inviato all'LRS: resta nel backend. |
| `scenario.started` | initialized `http://adlnet.gov/expapi/verbs/initialized` | scenario (serious-game) | dalla 0.9, solo se presenti: `context.extensions` `https://questzero.it/xapi/ext/situation` = `situationId` e `https://questzero.it/xapi/ext/variant` = `variantId` |
| `objective.completed` | completed `http://adlnet.gov/expapi/verbs/completed` | obiettivo (quest) | `score.raw` = `pointsAwarded` |
| `objective.completed` | progressed `http://adlnet.gov/expapi/verbs/progressed` | scenario (serious-game) | ext. progress = `objectivesCompleted / objectivesTotal` |
| `choice.made` | selected `https://w3id.org/xapi/adb/verbs/selected` | punto di decisione (question) | `response` = `optionId`, `success` = `correct` |
| `error.committed` | failed `http://adlnet.gov/expapi/verbs/failed` (fuori dal profilo) | errore `/errori/{errorCode}` (tipo proprio `https://questzero.it/xapi/activity-types/errore-sicurezza`) | `success: false`, ext. `error-code` |
| `safety_distance.violated` | accessed `https://w3id.org/xapi/seriousgames/verbs/accessed` | zona (zone) | `success: false` |
| `scenario.ended` con `completed` | completed | scenario (serious-game) | vedi sotto |
| `scenario.ended` con `completed` | passed `http://adlnet.gov/expapi/verbs/passed` se `outcome` è `passed`, altrimenti failed `http://adlnet.gov/expapi/verbs/failed` (fuori dal profilo) | scenario (serious-game) | vedi sotto |
| `scenario.ended` con `completed`, tentativo guidato | solo completed | scenario (serious-game) | vedi [Tentativo guidato](#tentativo-guidato) |
| `help.given` | — | — | Non inviato all'LRS: resta nel backend. |
| `scenario.ended` interrotto | terminated `http://adlnet.gov/expapi/verbs/terminated` (fuori dal profilo) | scenario (serious-game) | `completion: false`, `duration` |

IRI dei tipi di attività:
- serious-game: `https://w3id.org/xapi/seriousgames/activity-types/serious-game`
- quest: `https://w3id.org/xapi/seriousgames/activity-types/quest`
- zone: `https://w3id.org/xapi/seriousgames/activity-types/zone`
- question: `http://adlnet.gov/expapi/activities/question`
- errore-sicurezza (proprio, il profilo non ne ha uno): `https://questzero.it/xapi/activity-types/errore-sicurezza`

### Statement di fine scenario
Un tentativo completato e non guidato produce **due** statement sullo scenario, con lo stesso `result`:
1. `completed`: il profilo xAPI-SG lo usa per la fine del gioco.
2. `passed` oppure `failed` (dalla 0.8): è il verbo che i gestionali e cmi5 leggono per sapere se il corso è superato. Molti LMS ignorano `completed` con `success`.

`result` comune:
- `result.success` = `outcome == "passed"` (deciso solo dagli indicatori, RF-8).
- `result.completion` = `true`.
- `result.duration` = `completionTimeMs` in ISO 8601 (es. `PT6M52.3S`).
- `result.score.scaled` = `objectivesCompleted / objectivesTotal`, arrotondato a 3 decimali (0–1): quanta parte della procedura è stata completata. Assente se `objectivesTotal` manca o è 0. Non decide `success` (RF-8): un tentativo può avere tutti gli obiettivi e non essere superato per errori o tempo.
- `result.score.raw` = `pointsTotal`: è solo informativo, non determina `success`.
- `result.extensions`: `errors`, `sequence-respected`, `level`, progress = 1.

Il tentativo interrotto produce solo `terminated` (nessun esito).

#### Tentativo guidato
Dalla 0.12. È un allenamento: all'LRS arrivano solo `initialized` e poi `completed` oppure `terminated`, mai `passed`, `failed` o gli statement dei singoli eventi.
- Tutti hanno `context.extensions` `https://questzero.it/xapi/ext/guided` = `true`.
- Il `result` di `completed` ha solo `completion: true`, `duration` e l'estensione `https://questzero.it/xapi/ext/helps` = `helps`. Senza `success`, `score` ed errori.

Esempio:
```json
{
  "actor": { "objectType": "Agent", "account": { "homePage": "https://questzero.it", "name": "P-0042" } },
  "verb": { "id": "http://adlnet.gov/expapi/verbs/completed", "display": { "it-IT": "ha completato" } },
  "object": {
    "id": "https://questzero.it/xapi/scenari/incendio-magazzino",
    "definition": {
      "type": "https://w3id.org/xapi/seriousgames/activity-types/serious-game",
      "name": { "it-IT": "Emergenza incendio in magazzino" }
    }
  },
  "result": {
    "success": true,
    "completion": true,
    "duration": "PT6M52.3S",
    "score": { "scaled": 1, "raw": 85 },
    "extensions": {
      "https://w3id.org/xapi/seriousgames/extensions/progress": 1,
      "https://questzero.it/xapi/ext/errors": 2,
      "https://questzero.it/xapi/ext/sequence-respected": true,
      "https://questzero.it/xapi/ext/level": 3
    }
  },
  "context": {
    "registration": "f1e2d3c4-b5a6-4978-8a9b-0c1d2e3f4a5b",
    "contextActivities": { "category": [ { "id": "https://w3id.org/xapi/seriousgames" } ] }
  },
  "timestamp": "2026-12-10T10:22:11.902Z"
}
```
Lo statement `passed` che segue ha lo stesso `actor`, `object`, `result`, `context` e `timestamp`, con verbo `{ "id": "http://adlnet.gov/expapi/verbs/passed", "display": { "it-IT": "ha superato" } }`.

## Catalogo dello scenario (esempio)
Dove vive (RNF-14):
- **Sorgente**: il file JSON nel progetto Unity, insieme allo scenario. Chi crea lo scenario scrive il catalogo.
- **Copia di riferimento per backend e dashboard**: tabella `scenarios` del database, una riga per ogni coppia `scenarioId` + `scenarioVersion`, con il catalogo intero in una colonna JSON.
- **Pubblicare uno scenario** = inserire il suo catalogo nella tabella `scenarios`. Non si modificano né il backend né la dashboard.
- La **dashboard** legge i cataloghi dalla tabella `scenarios`: menu degli scenari, etichette di obiettivi, scelte, errori e zone. Non contiene cataloghi né logica specifica di uno scenario.
- Il **backend** non interpreta il catalogo: lo conserva e lo rende disponibile. Gli eventi restano validi anche se un codice non è nel catalogo (la dashboard mostra il codice grezzo).
- Una versione pubblicata non si modifica: per cambiare etichette o criteri si pubblica una nuova `scenarioVersion`, così i tentativi passati restano leggibili con il catalogo con cui sono stati svolti.

I contenuti reali li fornisce l'esperto di sicurezza (D2): gli ID qui sotto sono solo segnaposto.

```json
{
  "scenarioId": "incendio-magazzino",
  "scenarioVersion": "1.3.0",
  "name": "Emergenza incendio in magazzino",
  "objectives": [
    { "id": "dare-allarme", "label": "Dare l'allarme" },
    { "id": "raggiungere-estintore", "label": "Raggiungere l'estintore" }
  ],
  "choices": [
    { "id": "tipo-estintore", "label": "Scelta dell'estintore o del naspo",
      "options": [ { "id": "polvere", "label": "Estintore a polvere" }, { "id": "schiuma", "label": "Estintore a schiuma" } ] }
  ],
  "errors": [
    { "code": "estinguente-conduttivo-su-tensione", "label": "Schiuma o acqua su un impianto sotto tensione", "critical": true },
    { "code": "getto-non-alla-base", "label": "Getto non diretto alla base delle fiamme", "critical": false }
  ],
  "zones": [ { "id": "zona-fumo-denso", "label": "Zona di fumo denso" } ],
  "situations": [
    { "id": "ciabatta-imballaggi", "label": "Ciabatta sovraccarica sotto il banco", "description": "Una ciabatta surriscaldata incendia uno scatolone nell'area imballaggi.",
      "objectives": ["dare-allarme", "raggiungere-estintore"], "choices": ["tipo-estintore"] },
    { "id": "quadro-elettrico", "label": "Quadro elettrico in fiamme" }
  ],
  "passCriteria": { "maxErrors": 2, "maxCriticalErrors": 0, "maxCompletionTimeMs": 900000, "sequenceRequired": true }
}
```
`passCriteria` è l'unico posto in cui stanno le soglie di superamento (RNF-15).

Campi facoltativi dalla 0.10:
- `errors[].critical` e `zones[].critical`: se mancano valgono `false`.
- `passCriteria.maxCriticalErrors`: errori critici ammessi. Se manca vale 0, che per un catalogo senza errori critici non cambia nulla.
- `choices[].options`: ogni opzione è una stringa (solo l'ID, come prima) oppure `{ "id", "label" }`. Negli eventi viaggia sempre e solo l'ID.
- `situations[].objectives` e `situations[].choices`: gli ID dei passi, nell'ordine atteso, e delle scelte di quella situazione. Se mancano valgono tutti quelli del catalogo.

### Codici sostituiti nella 1.2.0
I codici segnaposto delle versioni 1.0.x e 1.1.0 lasciano il posto a quelli definitivi. I tentativi già salvati restano leggibili con il catalogo della loro versione. Nel materiale di studio gli `errorCodes` vanno aggiornati nello stesso modo.

| Prima | Dalla 1.2.0 |
|---|---|
| errore `estintore-acqua-su-quadro-elettrico` | `estinguente-conduttivo-su-tensione` |
| opzione `acqua` di `tipo-estintore` | `naspo` |

### Codici tolti nella 1.3.0
Non arrivano più dal visore. I tentativi fatti con la 1.2.0 restano leggibili con il loro catalogo, e nel materiale di studio i vecchi `errorCodes` possono restare.

| Tolto | Che cosa lo sostituisce |
|---|---|
| passo `valutare-incendio`, scelta `intervenire-o-evacuare` | Si capisce dalle azioni: chi spruzza interviene, chi esce evacua |
| scelta `dialogo-collega`, errore `panico-trasmesso` | Il gesto di aiutare il collega (`assistere-collega`) |
| scelta `esito-appello` | I nomi segnati sul tabellone (`fare-appello`, errore `appello-sbagliato`) |
| scelta `aiuto-vigili-del-fuoco` | La planimetria consegnata (`informare-vigili-del-fuoco`, errore `vigili-non-informati`) |
| opzioni `valore-merce` e `colpevole` di `informazioni-chiamata` | Niente: non sono nel corso |

`situations` (facoltativo, dalla 0.9, RF-37) elenca le situazioni dello scenario: `id` (minuscole, cifre e trattini, tutti diversi), `label` mostrata al formatore nel menu "Situazione", `description` facoltativa. Se manca o è vuoto, il formatore non sceglie nulla e `situationId` è `null`. "Casuale" estrae dall'elenco della versione più recente del catalogo, limitato alle situazioni previste dal corso della classe, se un suo modulo VR le elenca (RF-39). Gli `id` devono restare stabili tra versioni, come gli `errorCode`. Una situazione nuova si aggiunge pubblicando una nuova versione del catalogo, senza toccare backend e dashboard (RNF-14).

## Punti aperti
- Nessuno sugli errori critici (0.10): l'elenco è deciso, con i motivi in `docs/scenari/copioni.md`, "Scelte fatte e perché". Decisi in 0.7: chiusura della sessione (vedi Concetti) e LRS di prova (in locale SQL LRS di Yet Analytics in Docker, online LRS.io di Veracity, piano gratuito).
