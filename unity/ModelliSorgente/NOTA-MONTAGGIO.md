# Come montare i modelli 3D

Modelli in `unity/Assets/QuestZero/Modelli/<Nome>/`: `<Nome>.fbx`, a volte `<Nome>_lontano.fbx` (un pezzo solo, per il livello di dettaglio lontano; Porta_Tagliafuoco e Tabellone_Appello non ce l'hanno, perché cambiano stato: se nel progetto c'è ancora il vecchio file, va cancellato), e tre texture. Misure, perni e punti di aggancio sono nella scheda `.json` in `/mnt/project-files/rush-vr/modelli/finiti/<Nome>/`, con le foto. I `.meta` li crea solo chi lavora in Unity.

## Valido per tutti
- Metri, Y in alto, **fronte verso -Z**, parti con rotazione zero e scala uno.
- Da parete: l'origine è sul muro, al centro dell'oggetto. Da terra: l'origine è a terra, al centro.
- Materiale URP/Lit. `_Colore` in Base Map (sRGB). `_Maschera` in Metallic Map e in Occlusion Map, **sRGB spento** (rosso metallo, verde occlusione, alfa lucidità, Smoothness 1). `_Normali` di tipo Normal map.
- I pezzi con materiale `QZ_…` non hanno texture. `QZ_Vetro`: trasparente, alfa 0,16, liscio. `QZ_Spia_Verde`, `QZ_Spia_Rossa`, `QZ_Luce_Bianca`: con emissione. **Per spegnerli serve lo stesso materiale senza emissione e più scuro**, da scambiare sul pezzo.
- I modelli arrivano "accesi": lo stato iniziale lo decide la scena (vedi sotto).

## Scenario ciabatta

| Modello | Dove | Pezzi che si muovono (rotazioni locali Unity) | Stato all'inizio |
|---|---|---|---|
| Estintore_Polvere, _CO2, _Schiuma | PE1–PE7; appoggiato a `PostoEstintore` della colonnina dove non c'è muro | `Spina` esce verso -Z. `Leva` circa -14° su Z. `Ago` da 0 (carico) a +110° (scarico) su Z; la CO2 non ha manometro | Spina e sigillo inseriti |
| Pulsante_Allarme | AL1–AL7, centro a 1,40 m | `Vetrino` rientra di 3 mm verso +Z | **`Spia` spenta**, si accende con l'allarme |
| Quadro_Generale | QG, centro a 1,40 m | `Sportello` da 0 a +112° su Y. `InterruttoreGenerale` (leva): -66° su X per togliere tensione | `Spia` accesa |
| Quadro_Zona | QZ1, QZ2, QR, QM, centro a 1,40 m | `Sportello` come sopra. `InterruttoreGenerale` (manopola): 90° su Z | `Spia` accesa |
| Ciabatta_A, B, C, D | Una diversa per punto: BI1 A, BI2 B, BI3 C, OP D, BE B, BR C, CR D | `Interruttore` (solo A e B): si spegne quando si toglie tensione | Accesa |
| Ciabatta_A_Sovraccarica | Pericolo `multipresa` del giro | **Nel giro si stacca `Adattatore`**, verso l'alto, con le tre spine in cascata: è il pericolo. Anche `Spina` è un pezzo a parte | Accesa |
| Ciabatta_…_Bruciata | Prende il posto di quella intera dopo l'incendio | Nessuno | `Interruttore` spento |
| Scatoloni_A, B, C, D | Accanto ai banchi, alternati come le ciabatte | Nessuno | Interi |
| Scatoloni_…_Bruciati | Prendono il posto di quelli interi | Nessuno | |
| Banco_Imballaggi | BI1–BI3 e OP | La ciabatta va su `PostoCiabatta` | |
| Banco_Etichette, Banco_Ricevimento | BE, BR (1,60 x 0,80 m; BR girato di 90°, contro il muro est) | Come sopra | |
| Telefono_Aziendale | In mano, punto `Presa` | Si compone il numero: `Tasto_0`…`Tasto_9`, `Tasto_Asterisco`, `Tasto_Cancelletto`, `Tasto_Chiama` (verde), `Tasto_Chiudi` (rosso). Le cifre le scrive la scena nel punto `Numero`, bianche, alte 8 mm | Nessun numero |
| Porta_Tagliafuoco | PT1, vano 1,60 x 2,10 m | `Anta_Destra` da 0 a +90° su Y, `Anta_Sinistra` da 0 a -90°. `Maniglione_…` scende di circa 15 mm | **Aperta a 90° sui magneti.** `Cuneo` acceso solo dove è il pericolo `portaBloccata` |
| Elettromagnete_Porta | Due, a terra ai lati di PT1. Con l'anta aperta a 90°, `Contatto` tocca `Ancora_Destra` o `Ancora_Sinistra`: rispetto all'origine della porta, x ±0,81 m, z 0,69 m, girati verso l'anta | `Spia` verde quando tiene | Acceso |
| Pulsante_Chiusura_Porta | Al muro accanto a PT1, centro a 1,20 m | `Tasto` rientra di 4 mm verso +Z e sgancia tutte e due le ante | |
| Uscita_Emergenza | U1–U7, larga 1,70 m: scala X 1,06 per U1 e U2 (1,80 m), 0,94 per U5–U7 (1,60 m) | Come sopra | |
| Cartelli | Un solo file: si usa il singolo oggetto `Cartello_…`, origine sul muro. Estintore, naspo e allarme sopra ogni postazione, con il centro tra 2,0 e 2,3 m | Nessuno | |

**Attenzione**
- I cavi della ciabatta finiscono tagliati: le estremità vanno nascoste dietro il banco o la merce.
- Nel **Quadro_Zona** la `Spia` ora è **figlia di `Sportello`** e sta sulla faccia esterna: prima era dentro, sul pannello. La scritta interna è «INTERRUTTORE DI ZONA». «Generale» resta solo sul QG.
- Le ciabatte intere hanno il pezzo `Spina`: la prima spina si stacca verso l'alto con il suo cavo. In quella sovraccarica c'è anche `Adattatore`, con i due cavi in cascata.
- Il fronte dei banchi è il lato di chi lavora.

## Sicurezza e conseguenze

| Modello | Dove | Pezzi | Stato all'inizio |
|---|---|---|---|
| Sirena_Allarme | Alta sul muro, 2,5–3 m, vicino ai pulsanti | `Lampeggiante`, punto `Suono` | Spenta. Con l'allarme, al massimo 1 lampo al secondo (RNF-17: mai più di 3) |
| Pannello_Allarme_Incendio | Sopra le uscite, verso l'interno | `Scritta`: si accende usando `_Colore` anche come emissione | Spento |
| Luce_Emergenza | Vicino alle uscite e lungo le corsie, 2,5 m o più | `Luce`, `Spia` | `Luce` spenta, `Spia` verde accesa. `Luce` si accende quando si toglie tensione |
| Uscita_Luminosa | Sopra le porte U1–U7; origine in alto, due facce | `Pannello` con emissione, come sopra | Accesa |
| Tabellone_Appello | PR, all'aperto | Una targhetta da toccare per persona: `Nome_Rossi`, `Nome_Bianchi`, `Nome_Ferrari`, `Nome_Conti` (il collega da aiutare), `Nome_Tu`. Ognuna ha un figlio `Presente_…` (spunta verde): un tocco la mostra, il secondo la toglie | Spunte spente |
| Planimetria | Appesa al tabellone, punto `PostoPlanimetria` | Si stacca e si consegna ai Vigili del Fuoco. Prese ai lati: `Presa_Destra`, `Presa_Sinistra` | Appesa |
| Telefono_Fisso | Al muro o sui banchi (girato di 90° su X) | `Cornetta` si stacca (`Presa`, `Orecchio`); `Tasto_0`…`Tasto_9`, `Tasto_Asterisco`, `Tasto_Cancelletto` rientrano di 3 mm verso +Z; `Gancio`; `Display`. Con la cornetta in mano si nasconde `Cavo_a_riposo` e si tende un cavo fra `AttaccoCavoBase` e `AttaccoCavoCornetta` | Cornetta agganciata |
| Presa_Parete | Vicino a ogni ciabatta, origine a 0,30 m da terra | `Spina` si tira verso -Z con il suo cavo; il punto `Cavo` sta a terra e va unito al punto `Cavo` della ciabatta | Spina inserita |
| Scatola_A, Scatola_B | Davanti a un estintore (`segnalare-estintore-coperto`) o in giro | Chiuse, si prendono ai lati e si spostano | |
| Serranda_PT2 | PT2, stesse misure e stessa origine di `PT2_avvolgibile` | `Lamella` va ripetuta 22 volte ogni 0,151 m, `Barra_Finale` sotto la prima. `Tasto` sul `Comando`: scende in circa 3 secondi, un secondo tocco la rialza | Aperta |
| Bacheca_Corso | Al muro vicino a PE2, centro a 1,50 m | `Scheda` è libera per il testo della scena | |
| Colonnina_Estintore, Colonnina_Pulsante | Dove non c'è un muro | Punti `PostoEstintore`, `PostoPulsante` | |

## Naspo, cartone, scaffalatura, solvente, quadro

| Modello | Dove | Pezzi e note |
|---|---|---|
| Naspo | N1, N2, centro a 1,20 m | `Sportello` da 0 a +112° su Y, `Valvola`, `Bobina` che gira su Z, `Lancia`, `Ghiera`; il tubo parte da `UscitaTubo` |
| Cumulo_Cartone_Grande, _Piccolo (e _Bruciato) | RF1–RF4; il piccolo (1,3 x 0,9 m) dove lo spazio è poco | Punto `Fuoco` |
| Scaffale_Campata (e _Bruciata) | SA1–SA6 | Una campata ogni 2,70 m. `Montante_Extra` acceso solo sull'ultima della fila. I pallet vanno sui punti `Pallet_<livello><posto>` |
| Pallet_Colli_Grandi, _Colli_Misti, _Sacchi (due anche _Bruciato) | Sullo scaffale | Meglio alternarli e girarne qualcuno di 180° |
| Pallet_Taniche, _Rovesciate, _Bruciate | MT1–MT3 | `Tanica_Caduta` è un pezzo a parte |
| Pozza_Piccola, _Grande | Sotto la tanica caduta | Alta 3 mm |
| Quadro_Zona_Bruciato | QZ1, QZ2, QM | Stessi pezzi del quadro intero, `Spia` spenta |

## Mezzi, arredi e impianti per rendere vero il magazzino

Solo arredo: non entrano nella valutazione. Non devono coprire estintori, uscite, quadri, vie di esodo e punti d'innesco. "Lontano" = versione leggera da usare oltre 8 m circa.

| Modello | Dove | Pezzi che si muovono |
|---|---|---|
| Carrello_Elevatore | Stalli RC della ricarica, stessa posizione e ingombro di `Carrello_compatto` (0,84 x 1,75 m), forche verso +Z | `Forche` e `Montante_Interno` salgono su Y, `Timone` si inclina su X. Fermo va bene |
| Colonnina_Ricarica | Al posto di `Colonnina_ricarica` di ogni stallo, fronte verso il corridoio | `Spia` verde accesa |
| Transpallet | Uno vicino al portone, uno nelle spedizioni, fuori dalle strisce gialle | `Sterzo` gira su Y, `Timone` si inclina su X |
| Protezione_Testata | Una per ogni testa di scaffale verso la corsia dei carrelli, a 15 cm dal montante | |
| Pallet_Vuoti_Pila | Uno o due vicino al portone, contro il muro | |
| Pallet_Film_Nero, Pallet_Film_Chiaro, Pallet_Cassette | Sui ripiani (punti `Pallet_00`…`Pallet_21` di Scaffale_Campata) mescolati a Colli_Grandi, Colli_Misti e Sacchi; lasciare vuoto un posto su sei | |
| Contenitore_Rete | Zona imballaggi, contro il muro | |
| Lampada_LED | Origine sotto la trave, due file per corsia, una ogni 5 m circa | `Luce` usa QZ_Luce_Bianca |
| Tubo_Antincendio, Canalina_Cavi | Sotto il tetto, tratti da 3 m che si ripetono lungo X; il tubo scende ai naspi | |
| Rilevatore_Fumo | Soffitto, uno ogni 6 m circa | `Spia` rossa: accesa con l'allarme |
| Specchio_Convesso | Incrocio fra corsia carrelli e percorso pedonale, base a 2,6 m | Il vetro usa il nuovo materiale `QZ_Specchio` |
| Cartello_Corsia | Appeso in testa a ogni corsia | Accendere una sola `Lettera_A`…`Lettera_F` |
| Scala_Palchetto, Cestino_Pedale | Contro uno scaffale; vicino ai banchi | `Coperchio` |
| Portone_Merci | Al posto delle parti di `Portone()` (vano 4,50 x 3,80 m), fronte verso l'interno | `Lamella` ripetuta 25 volte ogni 152 mm (la prima a Y 0,152, sopra `Barra_Finale`), sale insieme a `Barra_Finale` di 3,84 m |

`QZ_Specchio`: metallo 1, lucidità 0,97, colore #E3E8EA, senza texture; funziona solo con una sonda di riflessione vicina.

## Oggetti che erano ancora squadrati (terza consegna)

Script: `uffici.py`. Solo arredo: non cambiano passi, punti d'innesco né valutazione. Un materiale per modello, nessuna versione lontana (pesano poco). Prima di mettere un modello, spegnere le forme semplici che sostituisce e lasciare i collisori che ci sono.

| Modello | Triangoli | Dove e come | Pezzi |
|---|---|---|---|
| Postazione_Computer | 544 | Tre scrivanie e tavolo di controllo. Origine sul PIANO, non a terra: metterla all'altezza del piano (1,00 o 1,10) | `Monitor`, `Schermo` (figlio di Monitor: spegnerlo quando manca la corrente), `Tastiera`, `Mouse`, `Cartellina` |
| Sedia_Ufficio | 888 | Origine a terra. Chi siede guarda -Z del modello: nella scena la scrivania è verso +Z, quindi girare di 180° su Y | `Seduta` gira su Y (bastano 10-20° per non averle tutte uguali) |
| Montacarichi_Cabina | 600 | Origine al centro del pavimento, al livello di calpestio. Il vano apre verso -X: girare di +90° su Y. Interno largo circa 1,49 | `Luce` usa QZ_Luce_Bianca; punto `Pulsantiera_Qui` |
| Montacarichi_Anta | 88 | Origine in basso al centro. Sei copie per ogni porta, tre per lato, ognuna spostata di poco in profondità (4 cm) per non toccarsi | Ogni copia scorre sul suo asse X |
| Montacarichi_Pulsantiera_Cabina | 464 | Sul punto `Pulsantiera_Qui`. Origine al centro del retro | `Tasto_Soppalco`, `Tasto_Terra`, `Tasto_Apri`; `Display` nero: il testo lo scrive la scena |
| Montacarichi_Pulsantiera_Piano | 196 | A muro accanto alla porta, una per piano. Origine al centro del retro | `Tasto_Chiama`, `Display` nero |
| Parapetto_Modulo | 104 | Da ripetere lungo X (1,15 m, vedi tabella sotto), solo sui tratti in piano (non sulla scala) | `Montante_Finale`: accenderlo solo sull'ultimo modulo di ogni tratto |
| Gradino_Metallo | 52 | Uno per gradino, bordo giallo (-Z) verso chi sale | |
| Armadio_Metallico | 404 | Origine a terra, fronte -Z | `Anta_Sinistra`, `Anta_Destra` girano su Y e si aprono verso il fronte |
| Armadio_Archivio | 336 | Largo 4,00 su X e profondo 1,33: nella scena è al contrario, girare di 90° su Y. Ante su tutti e due i lati lunghi | `Anta_…` scorrono su X |
| Scaffaletto_Minuteria | 600 | Origine a terra, fronte -Z, 12 cassette | |
| Lavaocchi | 764 | Origine a terra, fronte -Z | `Leva` gira su X |
| Stampante_Etichette, Bilancia_Banco | 188, 392 | FACOLTATIVE, origine sul piano. Banco_Etichette le ha già; Banco_Imballaggi e Banco_Ricevimento hanno solo il monitor | `Display` della bilancia |
| Carrello_Elevatore_Leggero | 2962 | FACOLTATIVO: stesso ingombro e stessi pezzi di Carrello_Elevatore, da usare se tre carrelli pesano troppo sul Quest | Come Carrello_Elevatore |

Parapetti della scena: i tratti non sono multipli di 1,15 m, quindi si scala ogni modulo solo in X. Il passo è la distanza fra i centri di due moduli vicini; il primo centro sta a mezzo passo dall'inizio del tratto.

| Tratto | Moduli | Scala X | Passo |
|---|---|---|---|
| 8,0 m | 7 | 0,994 | 1,143 m |
| 12,1 m | 11 | 0,957 | 1,100 m |
| 8,2 m | 7 | 1,019 | 1,171 m |
| 1,5 m | 1 | 1,304 | 1,500 m |

Anche Banco_Imballaggi e Banco_Ricevimento ora hanno `Schermo` separato (figlio di `Banco`): disattivarlo quando manca la corrente, sotto resta il monitor nero. Nome, origine e misure dei banchi non cambiano; vanno riprese anche le tre texture, perché sono state ricalcolate.

## Riempire il magazzino (30/12)
Le posizioni sono in `docs/scenari/arredi.json`, 87 righe con le stesse coordinate di `punti.json`: in Unity posizione `(x, y, -d)`, rotazione Y = `gradi`, scala 1. `versione: "lontano"` = usare la mesh `_lontano`; `acceso` = l'unica parte da lasciare attiva (in `Cartelli_Zona`). `blocco` è l'ingombro in pianta, `piano` 1 è il soppalco (pavimento a 4,08 m).

Un collisore a scatola basta a tutto ciò che ha `blocco`, tranne cartelli e bacheche; il resto (`y` alta) non ne ha bisogno. Tutto statico, niente ombre in tempo reale per tubi, canali, rilevatori e cartelli. In tutto circa 63 mila triangoli su tutta la mappa, nessuna trasparenza.

| Modello | Triangoli | Note |
|---|---|---|
| Spogliatoio, Lavabo_Servizi, Angolo_Pulizia | 884, 392, 732 | Locale servizi. Origine a terra sul filo del muro |
| Materiale_Imballo, Pallet_Cartoni_Piegati, Roll_Container | 1764, 372, 800 | Imballaggi |
| Avvolgitrice_Pallet | 592 | Origine al centro del piatto. `Piatto` gira su Y, `Carrello` sale su Y (0-1,1 m): fermi vanno benissimo. Sopra c'è un pallet a 8 cm da terra |
| Parete_Ufficio, Lavagna_Turni | 1328, 356 | Ufficio sul soppalco |
| Distributori, Tavolo_Pausa | 552, 1084 | Area pausa sul soppalco. Senza corrente disattivare `Luce_Snack` e `Luce_Caffe` |
| Bacheca_Sicurezza, Cartelli_Zona | 24, 24 a cartello | Origine sul muro, al centro del cartello |
| Paracolonna | 96 | Attorno a 13 pilastri, senza collisore (sporge 3 cm). Non sul pilastro di AL3, per non coprire il pulsante |
| Condotto_Aria, Aerotermo | 1452, 304 | Sotto il tetto e in alto sui muri |

Se il visore fatica, togliere in quest'ordine: rilevatori di fumo (8 mila triangoli), specchi, tubo rosso, canali dell'aria.

Controllo: `python docs/scenari/verifica_arredi.py unity/Assets/QuestZero/Scenari` (accanto a `punti.json` e `percorsi_varianti.py`). Se si sposta un oggetto, si aggiorna `blocco` e si rilancia.

## Passaggio finale sull'estetica (30/12)
Posizioni in `docs/scenari/arredi_estetica.json`: 124 righe nello stesso formato di `arredi.json` (stesse regole, nomi diversi: la funzione che monta il primo elenco va bene anche per questo). Campi in più: `ordine` (importanza, 1-4), `sostituisce` (oggetto della scena da togliere), `tinta` (colore di base del materiale, in una copia per ogni auto). Collisore solo dove c'è `blocco`. In tutto circa 29 mila triangoli: 8 mila l'ordine 1, 8 mila l'ordine 2, 100 l'ordine 3, 12 mila l'ordine 4.

**Se manca tempo, montare in quest'ordine e fermarsi dove capita.**

### 1. Superfici (nessun triangolo in più) e uffici
Texture in `Modelli/Superfici`, da usare come le altre (Repeat, `_Maschera` con sRGB spento).

| Superficie | Dove | Metri per ripetizione |
|---|---|---|
| `Moquette_Ufficio` | Pavimento dell'ufficio: x 7,1-15,7, d 0,1-6,0, quota 4,08 | 2 × 2 |
| `Muro_Ufficio` | Le quattro facce interne dell'ufficio, da 4,08 a 6,78 | 4 × 2,7: si ripete solo in larghezza, in altezza una volta sola (la fascia blu sta in basso) |
| `Controsoffitto` | Soffitto dell'ufficio, quota 6,76 | 1,2 × 1,2 |
| `Pavimento_Vinile` | Tutto il resto del soppalco | 2 × 2 |
| `Piastrelle_Servizi` | Pareti dei servizi (x 0-4, d 0-9) da terra a 2,1 m, al posto dello zoccolo, 1 cm davanti al muro; sopra resta il muro | 1,2 × 1,2 |

Righe con `ordine` 1: `Sedia_Operativa` al posto delle tre sedie sottili; `Oggetti_Scrivania` (fogli, tazze, lampada, faldoni, cassettiera, cavi: `acceso` A, B o C) con l'origine sul piano della scrivania, il centro è libero per `Postazione_Computer`; `Vetrata_Veneziana` nella parete sud, sporge da tutte e due le facce; `Manifesti`; una pianta.

### 2. Muri e soffitti
`Finestra_Nastro_Interna` dove la facciata ha già le finestre: il pezzo `Cielo` va reso un po' luminoso (emissione 0,6-1 con la stessa texture `_Colore`), così i muri alti non sembrano ciechi. Poi quadretti prese con tubi, passerelle dei cavi sotto il soppalco, manifesti, piante, e `Cartello_Corsia` con le lettere A-F in testa alle scaffalature: due righe per cartello, il pannello e la lettera.
In `arredi.json` sono cambiate cinque righe, da rimontare: `PU3` (cartello Area pausa) scende di 12 cm, e gli aerotermi `AE1`-`AE4` si spostano di 40-70 cm di lato, così i loro tubi non attraversano le finestre.

### 3. Segni a terra e d'uso
`Decalcomanie`: fogli di 2 triangoli con un solo materiale, **Alpha Clipping 0,5**, ombre spente; nelle mipmap accendere «Preserve Coverage». `acceso` sceglie il segno. Frecce, STOP, 5 km/h, tratteggio davanti ai quadri; poi rattoppi, impronte, strisciate, scrostature, colature. I numeri `Baia_1`-`Baia_6` restano nel foglio ma non si montano: le scaffalature si riconoscono dalle lettere A-F dei cartelli.

### 4. Esterno
Due insegne, tre auto (una sola mesh, colori diversi), panchina, bancali contro la facciata, siepe dietro la recinzione. Percorsi verdi, punto di raccolta, corsia dei soccorsi e piazzola di manovra restano liberi. `Siepe_Modulo` usa una texture che si ripete: Wrap Mode Repeat.

`verifica_arredi.py` ora controlla i due elenchi insieme, esterno compreso.
