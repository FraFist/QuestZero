# Oggetti che compaiono negli scenari

Per la modellazione 3D e per il montaggio in Unity. Le sigle (BI1, PE2…) sono quelle della pianta Rev07: `docs/magazzino/rev07/`. **Priorità 1** serve alla ciabatta, **2** a cartone e scaffalatura, **3** al giro di controllo, a solvente e quadro.

## Oggetti da usare

| Oggetto | Pezzi separati che si muovono | Dove | Passo o scelta | Priorità |
|---|---|---|---|---|
| Estintore a polvere, 6 kg, rosso, con manometro | Spina, leva, tubo con ugello | PE1–PE10 | `raggiungere-estintore`, `preparare-mezzo`, opzione `polvere` | 1 |
| Estintore a CO2, rosso, ogiva grigia, cono diffusore con impugnatura, **senza manometro** | Spina, leva, cono | PE1, PE3, PE5, PE6, PE9, PE10 | come sopra, opzione `co2` | 1 |
| Estintore a schiuma, rosso, con manometro ed etichetta «non utilizzare su apparecchiature elettriche sotto tensione» | Spina, leva, tubo con ugello | PE2, PE4, PE8 | come sopra, opzione `schiuma` | 1 |
| Pulsante di allarme a rottura vetro, a 1–1,6 m da terra | Vetrino o tasto | AL1–AL7 | `dare-allarme` | 1 |
| Quadro generale | Sportello, interruttore generale | QG | `togliere-tensione` | 1 |
| Quadro di zona, normale e bruciato | Sportello, interruttore | QZ1, QZ2, QR, QM | `togliere-tensione` (solo ciabatta); innesco del quadro elettrico (QZ1, QZ2, QM) | 1 |
| Telefono aziendale con tastiera a numeri, tasto verde e tasto rosso | Tasti; dopo la risposta lo schermo mostra la domanda dell'operatore e fino a quattro risposte | Alla cintura; si tiene in una mano o si mette in vivavoce e si riaggancia alla cintura | `chiamare-soccorsi` | 1 |
| Porta tagliafuoco a due ante | Due ante, maniglioni, un elettromagnete a parete per anta, pulsante a muro, cuneo (solo se è `portaBloccata`). Adesivo: «Porta tagliafuoco a chiusura automatica. Non bloccare» | PT1 | `chiudere-porte`, `segnalare-porta-tagliafuoco` | 1 |
| Serranda tagliafuoco | Telo avvolgibile che scende, pulsante a muro, scatoloni sotto (solo se è `portaBloccata`). Stesso adesivo, sul montante | PT2 | `chiudere-porte`, `segnalare-porta-tagliafuoco` | 2 |
| Uscita di emergenza | Anta con maniglione a spinta | U1–U7 | `raggiungere-uscita` | 1 |
| Naspo in cassetta rossa | Sportello, valvola, bobina che gira, tubo, lancia | N1, N2 | `preparare-mezzo`, opzione `naspo` | 2 |
| Montacarichi | Porte, pulsante | MC | errore `montacarichi-usato` | 2 |

## Cosa brucia

| Oggetto | Varianti visive | Dove | Incendio | Priorità |
|---|---|---|---|---|
| Banco di lavoro con merce o computer | Normale | BI1–BI3, OP, BE, BR | ciabatta | 1 |
| Ciabatta multipresa con spine e cavi | Normale, sovraccarica, bruciata | Sotto BI1–BI3, OP, BE, BR; al muro CR | ciabatta; `segnalare-multipresa` | 1 |
| Scatoloni di cartone, almeno 3 forme | Integri, anneriti | Accanto ai banchi | ciabatta | 1 |
| Cumulo di cartone, pellicola e rifiuti | Integro, annerito | RF1–RF4 | cartone; `segnalare-rifiuti` | 2 |
| Scaffale alto con merce su pallet | Integro, annerito | SA1–SA6 | scaffalatura | 2 |
| Pallet con taniche di solvente | Tanica integra, tanica rovesciata | MT1–MT3 | solvente | 3 |
| Pozza di liquido a terra | Piccola, larga | MT1–MT3 | solvente | 3 |

## Persone e punti di arrivo

| Oggetto | Note | Dove | Passo | Priorità |
|---|---|---|---|---|
| Collega in tuta e gilet ad alta visibilità | Fermo e disorientato, si calma quando lo si tocca su una spalla, segue. Niente fumetti né frasi da scegliere | C1, C2, C3, C5, C6 | `assistere-collega` | 1 |
| Punto di raccolta con cartello verde | All'aperto | PR | `fare-appello` | 1 |
| Tabellone dell'appello | Elenco con i nomi di chi è di turno, collega compreso, e un pennarello attaccato. Ogni nome si tocca per segnarlo | PR | `fare-appello` | 1 |
| Colleghi già usciti | 2 o 3 persone con il nome sul gilet, lo stesso del tabellone. Il posto del collega resta vuoto se non è uscito | PR | `fare-appello` | 1 |
| Planimetria del magazzino | Foglio plastificato appeso accanto al tabellone, si stacca con la mano | PR | `informare-vigili-del-fuoco` | 1 |
| Vigili del Fuoco e il loro mezzo | Arrivano presto, tardi o nel posto sbagliato. Il caposquadra si avvicina e tende la mano per ricevere la planimetria | PR | `informare-vigili-del-fuoco` | 1 |

## Cartelli e schede

| Oggetto | Note | Priorità |
|---|---|---|
| Cartello estintore e cartello naspo | Bianco su rosso, sopra ogni postazione | 1 |
| Cartello uscita e frecce di esodo | Bianco su verde | 1 |
| Cartello pulsante di allarme | Bianco su rosso | 1 |
| Cartello «non usare in caso di incendio» | Divieto rotondo, sul montacarichi | 2 |
| Cartello pericolo elettrico | Triangolo giallo, sui quadri | 2 |
| Schede del corso | Manifesti stampati, sempre visibili: si leggono avvicinandosi, non si aprono finestre. Tre bacheche (vicino a PE2, negli imballaggi vicino a U5, vicino a U2) e i posti indicati in `schede[].dove` | 3 |
| Merce che copre un estintore | Scatole spostabili davanti a una postazione tra PE1 e PE5, `segnalare-estintore-coperto` | 3 |

## Pezzi che mostrano le conseguenze

| Oggetto | A cosa serve | Priorità |
|---|---|---|
| Spia del quadro, accesa e spenta | Si vede se c'è ancora tensione | 1 |
| Spie d'allarme e sirena | Si vede se l'allarme è stato dato | 1 |
| Vetro nella porta tagliafuoco o vicino all'uscita | Si vede il fumo fermato o il collega rimasto dentro | 1 |
| Braci rosse e braci spente sugli scatoloni | CO2 sul cartone, verifica finale | 1 |
| Strati a terra: polvere, schiuma, acqua | Si vede cosa è stato usato | 2 |
| Cartello dell'appello con i posti delle persone | Il nome senza segno se manca il collega | 2 |
| Luci di sicurezza e frecce verdi accese | Dopo aver tolto tensione o quando il fuoco diventa troppo esteso | 2 |
| Focolai piccoli intorno alla pozza | Getto troppo vicino al solvente | 3 |

L'elenco completo degli effetti è in [conseguenze.md](conseguenze.md).

## Effetti (li prepara chi fa fuoco e fumo)
Fuoco piccolo, medio ed esteso; braci; nuvola di polvere che si dirada ([regole](conseguenze.md#che-cosa-fa-ogni-mezzo-sul-fuoco)); fumo che scende dal soffitto e fumo che riempie un'uscita; getto diverso per polvere, CO2, schiuma e acqua; scintille del quadro; schizzi di solvente. Niente luci che lampeggiano più di 3 volte al secondo (RNF-17).

## Dove va ogni cosa
A ogni partita brucia un punto diverso. Per questo **tutti gli oggetti che possono bruciare sono sempre in scena** e prima dell'incendio sono uguali tra loro: nessuna ciabatta fuma o ha un aspetto diverso, tranne quella del giro di controllo. Accanto a ogni ciabatta ci sono sempre scatoloni. Una ciabatta normale, che non brucia, può stare anche negli uffici del soppalco.

![Mappa dei punti](mappa-inneschi.png)

Coordinate in metri dalla pianta Rev07: x verso est, d verso sud, piano terra. In Unity `(x, 0, -d)`. Le stesse in [punti.json](punti.json), con l'ingombro dei mobili nuovi.

| Sigla | Cosa | x | d |
|---|---|---|---|
| BI1 | Ciabatta sotto il banco imballaggi BI1 | 7,75 | 4,5 |
| BI2 | Ciabatta sotto il banco imballaggi BI2 | 13,05 | 4,5 |
| BI3 | Ciabatta sotto il banco imballaggi BI3 | 15,85 | 4,5 |
| OP | Ciabatta sotto il banco operativo, lato ovest | 7 | 10,9 |
| BE | Banco etichette in testa allo scaffale SA3, con stampante e scatoloni (**nuovo**) | 14,5 | 15,8 |
| BR | Banco ricevimento al muro est, con computer e scatoloni (**nuovo**) | 34,3 | 8,6 |
| CR | Ciabatta al muro ovest della ricarica: può essere il pericolo del giro, non brucia mai perché è vicina alle batterie (**nuovo**) | 17,8 | 5,4 |
| RF1 | Cartone e rifiuti vicino a U3 | 11,25 | 33,85 |
| RF2 | Cartone e rifiuti vicino a U2 | 33,55 | 15,75 |
| RF3 | Cartone e rifiuti vicino a U5, negli imballaggi: può essere il pericolo del giro, non brucia mai perché è accanto alle ciabatte dei banchi | 7,9 | 0,85 |
| RF4 | Cartone e rifiuti vicino a U4 (**nuovo**) | 27,05 | 34,15 |
| SA1 | Scaffale SA1 | 1,15 | 21,5 |
| SA2 | Scaffale SA2 | 7,95 | 23,5 |
| SA3 | Scaffale SA3 | 14,55 | 23,5 |
| SA4 | Scaffale SA4 | 19,55 | 23,5 |
| SA5 | Scaffale SA5 | 28,25 | 23,5 |
| SA6 | Scaffale SA6 | 33,65 | 21,5 |
| MT1 | Pallet di taniche in attesa, lato ovest | 19,5 | 10,05 |
| MT2 | Pallet di taniche in attesa, lato est | 27,9 | 10,05 |
| MT3 | Pallet di taniche vicino al portone merci (**nuovo**) | 19,4 | 32,2 |
| QZ1 | Quadro di zona ovest | 0,3 | 28 |
| QZ2 | Quadro di zona est | 34,5 | 30 |
| QR | Quadro della ricarica, accanto a PT2: non brucia mai perché è vicino alle batterie | 20,2 | 6,8 |
| QM | Quadro del montacarichi, al muro est (**nuovo**) | 34,6 | 3,4 |
| QG | Quadro generale, locale servizi: qui non brucia mai | 2 | 7,6 |
| C1 | Negli imballaggi | 15,6 | 7,3 |
| C2 | In fondo alla corsia fra SA2 e SA3 | 11,5 | 29 |
| C3 | Vicino a U4 | 29,6 | 32,6 |
| C5 | Nella ricarica carrelli (**nuovo**) | 24,2 | 5,4 |
| C6 | Nella corsia fra SA3 e SA4 (**nuovo**) | 17,2 | 20 |

**Da aggiungere alla scena:** postazioni PE8, PE9 e PE10, banchi BE e BR, ciabatta CR, cumulo RF4, pallet MT3, quadro QM, partenze C5 e C6. Pareti, scaffali, porte e uscite della pianta di Paola non cambiano.

### Gli estintori
Al massimo due tipi per postazione, scelti per ciò che c'è vicino, come chiede il corso (D2: estintori adatti vicino ai rischi speciali). Studio e fonti: `rush-vr/estintori/proposta-estintori.md` nella cartella condivisa. Disposizione nostra (N).

| Postazione | Estintori | Perché | x | d |
|---|---|---|---|---|
| PE1 | Polvere, CO2 | Quadro generale | 1,2 | 12,2 |
| PE2 | Polvere, schiuma | Taniche MT1; la più vicina agli imballaggi | 14 | 12,2 |
| PE3 | Polvere, CO2 | Quadro QZ1 | 1,3 | 33,6 |
| PE4 | Polvere, schiuma | Taniche MT2, cartone RF2 | 28 | 16 |
| PE5 | Polvere, CO2 | Quadro QZ2 | 33,6 | 33,6 |
| PE6, soppalco | Polvere, CO2 | Computer dell'ufficio | 7,9 | 6,6 |
| PE7, soppalco | Polvere | Nessun quadro vicino | 28,1 | 9 |
| PE8 (**nuova**), muro sud | Polvere, schiuma | Taniche MT3, cartone RF1 | 16 | 34,3 |
| PE9 (**nuova**), muro est vicino a U2 | Polvere, CO2 | Quadro del montacarichi, banco ricevimento | 34,3 | 11,57 |
| PE10 (**nuova**), muro ovest della ricarica | Polvere, CO2 | Ricarica carrelli | 18 | 2,2 |

PE8 e PE9 sono spostate di poco rispetto alla mappa dello studio: lì stavano a 3 metri dalle taniche e a meno di 2 dal banco ricevimento, e in quegli incendi si sarebbe dovuto prendere l'estintore accanto alle fiamme. Al piano terra c'è sempre una postazione entro 16 metri a piedi (il corso dice circa 15). Il punto più lontano è il fondo del passaggio dietro la scala est.

### Le varianti
Vengono da `varianti[].punti` di `incendio-magazzino.regia.json`. La scena mette il fuoco in `innesco`, il collega in `collega`, il fumo in `uscitaInvasa`. I quattro pericoli del giro sono `multipresa` (la sola ciabatta sovraccarica), `rifiuti` (il cumulo che ostacola il passaggio), `portaBloccata` (la porta con il cuneo) ed `estintoreCoperto` (la postazione con scatole davanti). Gli altri cumuli restano al loro posto, fuori dal passaggio. Il contenuto delle postazioni è in `postazioni`. `estintori` è la postazione più vicina che ha il mezzo migliore per quell'incendio: per il solvente, per esempio, quella con la schiuma. Vanno bene anche le altre: la polvere c'è ovunque.

| Variante | Fuoco | Collega | Porta da chiudere | Uscita piena di fumo | Estintori adatti più vicini | Naspo |
|---|---|---|---|---|---|---|
| `banco-1` | BI1 | C1 | PT1 | nessuna | PE2 | - |
| `banco-1-ricarica` | BI1 | C5 | PT1 | U5 | PE2 | - |
| `banco-2` | BI2 | C1 | PT1 | nessuna | PE2 | - |
| `banco-2-corsia` | BI2 | C2 | PT1 | U5 | PE2 | - |
| `banco-3` | BI3 | C2 | PT1 | nessuna | PE2 | - |
| `banco-3-ricarica` | BI3 | C5 | PT1 | nessuna | PE2 | - |
| `banco-operativo-corsia` | OP | C6 | nessuna | nessuna | PE1 | - |
| `banco-operativo-ricarica` | OP | C5 | nessuna | nessuna | PE1 | - |
| `etichette-corsia` | BE | C2 | nessuna | nessuna | PE2 | - |
| `etichette-imballaggi` | BE | C1 | PT1 | nessuna | PE2 | - |
| `ricevimento-uscita` | BR | C3 | nessuna | U2 | PE9 | - |
| `ricevimento-corsia` | BR | C6 | nessuna | U2 | PE9 | - |
| `uscita-sud` | RF1 | C2 | nessuna | U3 | PE8 | N1 |
| `uscita-sud-corsia` | RF1 | C6 | nessuna | U3 | PE8 | N1 |
| `uscita-est` | RF2 | C3 | nessuna | U2 | PE4 | N2 |
| `uscita-est-corsia` | RF2 | C6 | nessuna | U2 | PE4 | N2 |
| `uscita-sud-imballaggi` | RF1 | C1 | nessuna | U3 | PE8 | N1 |
| `uscita-est-ricarica` | RF2 | C5 | nessuna | U2 | PE4 | N2 |
| `uscita-sud-est-ovest` | RF4 | C2 | nessuna | U4 | PE5 | N2 |
| `uscita-sud-est-corsia` | RF4 | C6 | nessuna | U4 | PE5 | N2 |
| `uscita-sud-est-ricarica` | RF4 | C5 | nessuna | U4 | PE5 | N2 |
| `corsia-est` | SA5 | C1 | PT1 | U4 | - | - |
| `corsia-est-collega-ovest` | SA5 | C2 | nessuna | U4 | - | - |
| `corsia-ovest` | SA2 | C1 | PT1 | U3 | - | - |
| `corsia-ovest-collega-est` | SA2 | C3 | nessuna | U3 | - | - |
| `scaffale-1` | SA1 | C5 | PT2 | U1 | - | - |
| `scaffale-1-collega-est` | SA1 | C3 | nessuna | U1 | - | - |
| `scaffale-3` | SA3 | C1 | PT1 | U3 | - | - |
| `scaffale-3-collega-est` | SA3 | C3 | nessuna | U3 | - | - |
| `scaffale-4` | SA4 | C5 | PT2 | U4 | - | - |
| `scaffale-4-imballaggi` | SA4 | C1 | PT1 | U4 | - | - |
| `scaffale-6` | SA6 | C5 | PT2 | U2 | - | - |
| `scaffale-6-collega-ovest` | SA6 | C2 | nessuna | U2 | - | - |
| `merci-ovest` | MT1 | C1 | PT1 | nessuna | PE2 | - |
| `merci-ovest-corsia` | MT1 | C2 | nessuna | nessuna | PE2 | - |
| `merci-ovest-est` | MT1 | C3 | nessuna | nessuna | PE2 | - |
| `merci-est` | MT2 | C1 | PT1 | nessuna | PE4 | - |
| `merci-est-corsia` | MT2 | C6 | nessuna | U2 | PE4 | - |
| `merci-est-uscita` | MT2 | C3 | nessuna | U2 | PE4 | - |
| `portone` | MT3 | C1 | PT1 | nessuna | PE8 | - |
| `portone-ricarica` | MT3 | C5 | PT2 | nessuna | PE8 | - |
| `portone-corsia` | MT3 | C6 | nessuna | nessuna | PE8 | - |
| `quadro-ovest` | QZ1 | C2 | nessuna | nessuna | PE3 | - |
| `quadro-ovest-corsia` | QZ1 | C6 | nessuna | nessuna | PE3 | - |
| `quadro-est` | QZ2 | C3 | nessuna | nessuna | PE5 | - |
| `quadro-est-corsia` | QZ2 | C6 | nessuna | U4 | PE5 | - |
| `quadro-ovest-imballaggi` | QZ1 | C1 | nessuna | nessuna | PE3 | - |
| `quadro-est-ricarica` | QZ2 | C5 | nessuna | nessuna | PE5 | - |
| `quadro-montacarichi-corsia` | QM | C6 | nessuna | nessuna | PE9 | - |
| `quadro-montacarichi` | QM | C5 | nessuna | nessuna | PE9 | - |
| `quadro-montacarichi-uscita` | QM | C3 | nessuna | nessuna | PE9 | - |

## Come la scena riconosce le azioni
Nessun pannello con domande e nessun avviso di esito, punti o prossimo passo durante la partita. Prima di cominciare si può mostrare solo `avvioControllo`, con l'uso dei controller. Distanze e tempi sono scelte nostre (N).

| Azione | Quando è fatta | Chiamata al motore |
|---|---|---|
| Staccare la ciabatta | La spina presa con la mano è a più di 10 cm dalla presa | passo `segnalare-multipresa` |
| Spostare i rifiuti | Tutti i pezzi del cumulo in `rifiuti` sono fuori dal passaggio segnato a terra | passo `segnalare-rifiuti` |
| Sbloccare la porta tagliafuoco | PT1: il cuneo è a più di 30 cm dalle ante. PT2: nessuno scatolone sotto la serranda | passo `segnalare-porta-tagliafuoco` |
| Liberare l'estintore | Nessuna scatola a meno di 1 m davanti alla postazione in `estintoreCoperto` | passo `segnalare-estintore-coperto` |
| Dare l'allarme | Il vetrino è premuto a fondo | passo `dare-allarme` |
| Telefonare | Composto 115 o 112 e tasto verde. Con un altro numero si sente «numero inesistente» e si ricompone: non è un errore | nessuna |
| Rispondere | L'operatore chiede un dato alla volta (`Motore.Domanda`) e si tocca una risposta (`Motore.Risposte`, `Motore.Rispondi`). Dopo 12 secondi di silenzio ripete la domanda | scelta `informazioni-chiamata`, opzione del dato: giusta se la risposta è vera, solo l'errore `chiamata-incompleta` se non lo è, nessun evento se è vaga |
| Riagganciare | Tasto rosso, quando si vuole. Con tutti e sei i dati l'operatore saluta e la chiamata si chiude da sola. Se chi gioca esce con la linea ancora aperta, la linea cade | `Conferma("informazioni-chiamata")` quando si riaggancia o la chiamata si chiude. All'uscita con la linea aperta non serve nulla: ci pensa il motore (sei dati veri nessun errore, da uno a cinque o uno non vero `chiamata-incompleta`, nessuno `soccorsi-non-chiamati`) |
| Togliere la corrente | La leva dell'interruttore è abbassata | passo `togliere-tensione` |
| Prendere il mezzo | Estintore staccato dal supporto, o lancia del naspo in mano | passo `raggiungere-estintore`. Nessun errore se poi si rimette giù |
| Preparare il mezzo | Spina tolta, oppure valvola aperta e tubo srotolato | passo `preparare-mezzo` |
| Spruzzare | Leva premuta con il mezzo pronto. Da qui il motore capisce che si è deciso di intervenire e con quale mezzo | `Eroga`, che registra `tipo-estintore` e `direzione-getto` |
| Controllare le braci | 3 secondi entro 4 m dal punto spento, guardandolo | passo `verificare-spegnimento` |
| Aiutare il collega | Mano a meno di 15 cm da spalla o braccio per mezzo secondo: si calma e segue. Se chi gioca si allontana più di 8 m, lo aspetta | passo `assistere-collega` solo quando è in salvo, vedi sotto |
| Chiudere la porta | Porta in `punti.porta` chiusa del tutto (tutte e due le ante accostate, serranda a terra), con chi gioca e il collega già passati | passo `chiudere-porte`, vedi sotto |
| Uscire | Chi gioca è fuori da un'uscita libera. Da qui il motore capisce che si è deciso di evacuare | passo `raggiungere-uscita` |
| Fare l'appello | Si tocca il nome di ogni collega presente. La riga «Tu» è già segnata e non si tocca. Un secondo tocco toglie il segno. Completo quando tutti i colleghi presenti sono segnati | passo `fare-appello` |
| Segnare un assente | Il nome del collega rimasto dentro resta segnato per 2 secondi | errore `appello-sbagliato` |
| Dare la planimetria | Il foglio è a meno di 30 cm dalla mano tesa del caposquadra | passo `informare-vigili-del-fuoco`, che chiude la partita |

I Vigili del Fuoco arrivano quando l'appello è completo, o comunque entro 30 secondi dall'uscita (di più dopo `soccorsi-non-chiamati` o `chiamata-incompleta`). **Se fuori non si fa nulla per 3 minuti** la partita si chiude da sola con gli errori `appello-sbagliato` e `vigili-non-informati`: lo fa il motore. Nei primi 3 minuti la scena non segna mai questi passi al posto di chi gioca.

`messaggio` nella regia è una voce dagli altoparlanti, non un testo.

## Cosa segnala la scena al motore
- **Passi completati dalla scena:** tutti quelli della tabella qui sopra. `chiamare-soccorsi` lo completa il motore alla fine della telefonata, `spegnere-incendio` quando il fuoco è spento.
- **Errori della scena:** `via-di-fuga-non-garantita` (mentre si spruzza, le fiamme stanno per 2 secondi sul percorso a piedi verso l'uscita libera più vicina, esclusa `uscitaInvasa`), `getto-su-persona`, `appello-sbagliato` (segnato un assente), `montacarichi-usato`, `rientro-prima-cessato-allarme`.
- **Zone:** `zona-fumo-denso`, `uscita-invasa-dal-fumo`.
- **Quando il collega è in salvo** (`assistere-collega`): si guarda `punti` della variante.
  - Se c'è `porta` e il collega parte dalla stessa parte del fuoco rispetto a quella porta (oggi solo `banco-1` e `banco-2`): quando, calmato, passa la porta con chi gioca, oppure quando arriva con lui a un'uscita sicura.
  - In tutte le altre varianti: quando, calmato, arriva con chi gioca a un'uscita sicura.

  In ogni caso il passo va segnalato **prima** di `raggiungere-uscita`, altrimenti risulta abbandonato.
- **Le porte tagliafuoco** all'inizio sono aperte tutte e due, perché ci passano carrelli e merci, tenute da un sistema a chiusura automatica (D2). Accanto a ognuna c'è un pulsante a muro.
  - **PT1** ha due ante, ognuna tenuta da un elettromagnete a parete. Si chiudono spingendole una per volta, o tutte e due insieme con il pulsante, poi finiscono di chiudersi da sole. È chiusa quando sono accostate tutte e due. Si riaprono con il maniglione e, spinte fino in fondo, restano di nuovo sui magneti.
  - **PT2** è una serranda avvolgibile, sospesa sopra il vano. Si chiude con il pulsante e scende in circa 3 secondi; un secondo tocco la rialza. Se sotto c'è una persona si ferma e risale. È chiusa quando tocca terra.
  - **Chiusura automatica:** nella realtà scatta con il fumo. Qui, se chi gioca esce senza averla chiusa, scatta dopo l'uscita, quando il fumo è già passato: è arrivata tardi e l'errore resta. Durante la partita non scatta mai da sola e nemmeno con l'allarme, così chiuderla in tempo resta compito di chi gioca, come chiede il corso (D3). È una semplificazione nostra (N).
  - **Che cosa la blocca** nel giro (`punti.portaBloccata`): un cuneo sotto un'anta di PT1, scatoloni sotto la serranda di PT2. Finché ci sono, la porta non si chiude. Tolti, il passo del giro è fatto e la porta resta aperta come l'altra. Non è mai la porta da chiudere durante l'incendio.
  - **Da chiudere** è solo quella in `punti.porta`. Se manca, il passo non c'è (la variante ha `"senza": ["chiudere-porte"]`).
  - **Si può chiudere in qualsiasi momento**, anche con il collega ancora dalla parte del fuoco: il collega la riapre per passare e la lascia aperta. Il passo vale quando la porta è chiusa e chi gioca e il collega sono tutti e due fuori dalla parte del fuoco: si controlla ogni volta che la porta si chiude o uno dei due passa, e ancora una volta all'uscita, dopo `assistere-collega` e **prima** di `raggiungere-uscita`.
  - **Chiusa durante il giro**, resta chiusa quando scoppia l'incendio. Chi deve passare la riapre e poi la richiude; se non serve passarci, vale già chiusa con la regola qui sopra.
  - **Se il collega resta dentro**, all'uscita una porta chiusa vale lo stesso: l'errore è `collega-abbandonato`, non anche `porte-non-chiuse`.
  - Quando il fuoco è nel magazzino e il collega negli imballaggi (PT1) o nella ricarica (PT2), si chiude con tutti e due al riparo e si esce da lì.
- **Tensione:** nella ciabatta la toglie sia QG sia il quadro in `punti.quadro`; nel quadro elettrico solo QG.
- **Spina e valvola:** la scena non chiama `Eroga` prima di `preparare-mezzo`. Senza spina tolta l'estintore non spara, senza valvola aperta il naspo non dà acqua.
- **Naspo:** tubo di almeno 25 m. Nella variante `uscita-sud` da N1 al fuoco ci sono circa 27 m a piedi e il getto arriva a 6.
- **Durante il giro** il fuoco non c'è ancora: si accende quando finisce il percorso `controllo`. Toccare prima le altre cose non fa partire nulla e non impedisce di usarle dopo:
  - il pulsante di allarme torna su da solo, senza sirena; la leva dei quadri torna su da sola;
  - il telefono dà linea occupata. Si riaggancia e si può richiamare. Se il fuoco scoppia a telefono in mano, si ricompone il numero;
  - un estintore preso resta in mano: `raggiungere-estintore` e, se la spina è già tolta, `preparare-mezzo` si segnalano appena scoppia il fuoco;
  - le uscite si aprono, ma `raggiungere-uscita` vale solo passando da dentro a fuori dopo lo scoppio. Chi in quel momento è fuori può rientrare: `rientro-prima-cessato-allarme` vale solo dopo `raggiungere-uscita`.
