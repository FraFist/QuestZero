# Oggetti che compaiono negli scenari

Per la modellazione 3D e per il montaggio in Unity. Le sigle (BI1, PE2…) sono quelle della pianta Rev07: `docs/magazzino/rev07/`. **Priorità 1** serve alla ciabatta, **2** a cartone e scaffalatura, **3** al giro di controllo, a solvente e quadro.

## Oggetti da usare

| Oggetto | Pezzi separati che si muovono | Dove | Passo o scelta | Priorità |
|---|---|---|---|---|
| Estintore a polvere, 6 kg, rosso, con manometro | Spina, leva, tubo con ugello | PE1–PE7 | `raggiungere-estintore`, `preparare-mezzo`, opzione `polvere` | 1 |
| Estintore a CO2, rosso, ogiva grigia, cono diffusore con impugnatura, **senza manometro** | Spina, leva, cono | PE1–PE7 | come sopra, opzione `co2` | 1 |
| Estintore a schiuma, rosso, con manometro ed etichetta «non utilizzare su apparecchiature elettriche sotto tensione» | Spina, leva, tubo con ugello | PE2–PE5 | come sopra, opzione `schiuma` | 1 |
| Pulsante di allarme a rottura vetro, a 1–1,6 m da terra | Vetrino o tasto | AL1–AL7 | `dare-allarme` | 1 |
| Quadro generale | Sportello, interruttore generale | QG | `togliere-tensione` | 1 |
| Quadro di zona, normale e bruciato | Sportello, interruttore | QZ1, QZ2 | `togliere-tensione` (solo ciabatta, QZ1); innesco del quadro elettrico | 1 |
| Telefono aziendale | Nessuno | In mano o alla cintura | `chiamare-soccorsi` | 1 |
| Porta tagliafuoco | Anta, maniglione, cuneo che la blocca | PT1, PT2 | `chiudere-porte`, `segnalare-porta-tagliafuoco` | 1 |
| Uscita di emergenza | Anta con maniglione a spinta | U1–U7 | `raggiungere-uscita` | 1 |
| Naspo in cassetta rossa | Sportello, valvola, bobina che gira, tubo, lancia | N1, N2 | `preparare-mezzo`, opzione `naspo` | 2 |
| Montacarichi | Porte, pulsante | MC | errore `montacarichi-usato` | 2 |

## Cosa brucia

| Oggetto | Varianti visive | Dove | Incendio | Priorità |
|---|---|---|---|---|
| Banco imballaggi | Normale | BI1–BI3 | ciabatta | 1 |
| Ciabatta multipresa con spine e cavi | Normale, sovraccarica, bruciata | Sotto BI1–BI3 | ciabatta; `segnalare-multipresa` | 1 |
| Scatoloni di cartone, almeno 3 forme | Integri, anneriti | Accanto ai banchi | ciabatta | 1 |
| Cumulo di cartone, pellicola e rifiuti | Integro, annerito | RF1, RF2, RF3 | cartone; `segnalare-rifiuti` | 2 |
| Scaffale alto con merce su pallet | Integro, annerito | SA5, SA2 | scaffalatura | 2 |
| Pallet con taniche di solvente | Tanica integra, tanica rovesciata | MT1, MT2 | solvente | 3 |
| Pozza di liquido a terra | Piccola, larga | MT1, MT2 | solvente | 3 |

## Persone e punti di arrivo

| Oggetto | Note | Dove | Passo | Priorità |
|---|---|---|---|---|
| Collega in tuta e gilet ad alta visibilità | Fermo e disorientato, calmo che segue, nel panico | C1, C2, C3 | `assistere-collega`, `dialogo-collega` | 1 |
| Punto di raccolta con cartello verde | All'aperto | PR | `fare-appello` | 1 |
| Vigili del Fuoco e il loro mezzo | Arrivano presto, tardi o nel posto sbagliato; si fermano, esitano, entrano | PR | `informare-vigili-del-fuoco` | 2 |

## Cartelli e schede

| Oggetto | Note | Priorità |
|---|---|---|
| Cartello estintore e cartello naspo | Bianco su rosso, sopra ogni postazione | 1 |
| Cartello uscita e frecce di esodo | Bianco su verde | 1 |
| Cartello pulsante di allarme | Bianco su rosso | 1 |
| Cartello «non usare in caso di incendio» | Divieto rotondo, sul montacarichi | 2 |
| Cartello pericolo elettrico | Triangolo giallo, sui quadri | 2 |
| Bacheca del corso | Mostra le schede vicino a PE2 | 3 |
| Merce che copre un estintore | Scatole spostabili davanti a PE1, `segnalare-estintore-coperto` | 3 |

## Pezzi che mostrano le conseguenze

| Oggetto | A cosa serve | Priorità |
|---|---|---|
| Spia del quadro, accesa e spenta | Si vede se c'è ancora tensione | 1 |
| Spie d'allarme e sirena | Si vede se l'allarme è stato dato | 1 |
| Vetro nella porta tagliafuoco o vicino all'uscita | Si vede il fumo fermato o il collega rimasto dentro | 1 |
| Braci rosse e braci spente sugli scatoloni | CO2 sul cartone, verifica finale | 1 |
| Strati a terra: polvere, schiuma, acqua | Si vede cosa è stato usato | 2 |
| Cartello dell'appello con i posti delle persone | Un posto vuoto se manca il collega | 2 |
| Luci di sicurezza e frecce verdi accese | Dopo aver tolto tensione o deciso di evacuare | 2 |
| Focolai piccoli intorno alla pozza | Getto troppo vicino al solvente | 3 |

L'elenco completo degli effetti è in [conseguenze.md](conseguenze.md).

## Effetti (li prepara chi fa fuoco e fumo)
Fuoco piccolo, medio ed esteso; braci; fumo che scende dal soffitto e fumo che riempie un'uscita; getto diverso per polvere, CO2, schiuma e acqua; scintille del quadro; schizzi di solvente. Niente luci che lampeggiano più di 3 volte al secondo (RNF-17).

## Dove va ogni cosa, incendio per incendio
Le combinazioni sono in `varianti[].punti` di `incendio-magazzino.regia.json`: `innesco`, `collega`, `porta`, `estintori` (postazione più vicina), `naspo`, `uscitaInvasa` e i quattro pericoli del giro (`multipresa`, `rifiuti`, `portaBloccata`, `estintoreCoperto`). Il contenuto delle postazioni è in `postazioni`.

## Cosa segnala la scena al motore
- **Passi completati dalla scena:** i quattro `segnalare-…`, `dare-allarme`, `togliere-tensione`, `raggiungere-estintore` (preso un mezzo qualsiasi), `preparare-mezzo`, `verificare-spegnimento` (3 secondi vicino al punto spento), `assistere-collega` (vedi sotto), `chiudere-porte`, `raggiungere-uscita`.
- **Errori della scena:** `via-di-fuga-non-garantita` (fiamme tra chi eroga e tutte le uscite libere), `getto-su-persona`, `montacarichi-usato`, `rientro-prima-cessato-allarme`.
- **Zone:** `zona-fumo-denso`, `uscita-invasa-dal-fumo`.
- **Quando il collega è in salvo** (`assistere-collega`): conta dove si trova il collega nella variante, non il tipo di incendio.
  - Se parte dalla stessa parte del fuoco rispetto a PT1 (`banco-1` e `banco-2`, punto C1): quando, calmato, ha passato PT1 insieme a chi gioca, oppure quando arriva con lui a un'uscita sicura.
  - In tutte le altre varianti, compresa `banco-3` (punto C2, già oltre PT1): quando, calmato, arriva con chi gioca a un'uscita sicura.

  In ogni caso il passo va segnalato **prima** di `raggiungere-uscita`, altrimenti risulta abbandonato.
- **La porta tagliafuoco** non si può chiudere finché il collega è dalla parte del fuoco. In `banco-3` il collega è già dall'altra parte: PT1 si può chiudere appena chi gioca l'ha passata. In scaffalatura e solvente il fuoco è nel magazzino e il collega negli imballaggi: lì PT1 si chiude con tutti e due già al riparo, poi si esce da U5.
- **Naspo:** tubo di almeno 25 m. Nella variante `uscita-sud` da N1 al fuoco ci sono circa 27 m a piedi e il getto arriva a 6.
- Il fuoco si accende quando finisce il percorso `controllo`; prima, allarme, quadri e uscite non fanno partire nulla.
